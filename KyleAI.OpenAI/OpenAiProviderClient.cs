using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KyleAI.Core;

namespace KyleAI.OpenAI;

/// <summary>
/// Thin OpenAI Responses API client for the Prompt Lab.
/// </summary>
public sealed class OpenAiProviderClient : IAiProviderClient
{
    private readonly HttpClient _httpClient;
    private readonly AiProviderSettings _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenAiProviderClient"/> class.
    /// </summary>
    /// <param name="httpClient">HTTP client used for provider calls.</param>
    /// <param name="settings">Provider settings.</param>
    public OpenAiProviderClient(HttpClient httpClient, AiProviderSettings settings)
    {
        _httpClient = httpClient;
        _settings = settings;
    }

    /// <inheritdoc />
    public async Task<AiResponse> SendAsync(AiRequest request, CancellationToken cancellationToken)
    {
        var apiKey = GetApiKey(_settings.ApiKeyEnvironmentVariableName);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return Failed(
                request.Id,
                $"Missing API key. Set the {_settings.ApiKeyEnvironmentVariableName} environment variable before sending.");
        }

        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, _settings.Endpoint);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            message.Content = JsonContent.Create(new
            {
                model = request.ModelName,
                instructions = string.IsNullOrWhiteSpace(request.Prompt.SystemMessage)
                    ? null
                    : request.Prompt.SystemMessage,
                input = BuildInputText(request.Prompt)
            });

            using var response = await _httpClient.SendAsync(message, cancellationToken).ConfigureAwait(false);
            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return Failed(request.Id, BuildProviderError(response.StatusCode, json));
            }

            var outputText = ExtractOutputText(json);
            if (string.IsNullOrWhiteSpace(outputText))
            {
                outputText = json;
            }

            return new AiResponse(request.Id, outputText, DateTime.UtcNow, true, null);
        }
        catch (OperationCanceledException)
        {
            return Failed(request.Id, "The AI request was cancelled.");
        }
        catch (HttpRequestException ex)
        {
            return Failed(request.Id, $"Network failure while calling provider: {ex.Message}");
        }
        catch (JsonException ex)
        {
            return Failed(request.Id, $"Provider response could not be parsed: {ex.Message}");
        }
    }

    /// <summary>
    /// Creates default settings for OpenAI.
    /// </summary>
    /// <param name="modelName">Model name.</param>
    /// <returns>OpenAI provider settings.</returns>
    public static AiProviderSettings CreateDefaultSettings(string modelName)
    {
        return new AiProviderSettings(
            "OpenAI",
            modelName,
            "OPENAI_API_KEY",
            new Uri("https://api.openai.com/v1/responses"));
    }

    private static AiResponse Failed(string requestId, string errorMessage)
    {
        return new AiResponse(requestId, errorMessage, DateTime.UtcNow, false, errorMessage);
    }

    private static string? GetApiKey(string environmentVariableName)
    {
        return Environment.GetEnvironmentVariable(environmentVariableName)
            ?? Environment.GetEnvironmentVariable(environmentVariableName, EnvironmentVariableTarget.User)
            ?? Environment.GetEnvironmentVariable(environmentVariableName, EnvironmentVariableTarget.Machine);
    }

    private static string BuildInputText(AiPrompt prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt.OutputExpectation))
        {
            return prompt.UserMessage;
        }

        return $"{prompt.UserMessage}{Environment.NewLine}{Environment.NewLine}Output expectation: {prompt.OutputExpectation}";
    }

    private static string BuildProviderError(System.Net.HttpStatusCode statusCode, string json)
    {
        var providerMessage = ExtractErrorMessage(json);
        if (string.IsNullOrWhiteSpace(providerMessage))
        {
            providerMessage = json;
        }

        return $"Provider returned {(int)statusCode} {statusCode}: {providerMessage}";
    }

    private static string? ExtractErrorMessage(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("error", out var error))
            {
                if (error.TryGetProperty("message", out var message))
                {
                    return message.GetString();
                }
            }

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ExtractOutputText(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.TryGetProperty("output_text", out var outputText))
        {
            return outputText.GetString() ?? string.Empty;
        }

        if (!document.RootElement.TryGetProperty("output", out var output) || output.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var chunks = new List<string>();
        foreach (var item in output.EnumerateArray())
        {
            if (!item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var contentItem in content.EnumerateArray())
            {
                if (contentItem.TryGetProperty("text", out var text))
                {
                    var textValue = text.GetString();
                    if (!string.IsNullOrWhiteSpace(textValue))
                    {
                        chunks.Add(textValue);
                    }
                }
            }
        }

        return string.Join(Environment.NewLine, chunks);
    }
}
