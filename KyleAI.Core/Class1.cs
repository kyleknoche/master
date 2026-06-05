namespace KyleAI.Core;

/// <summary>
/// Represents prompt text sent to an AI provider.
/// </summary>
public sealed class AiPrompt
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AiPrompt"/> class.
    /// </summary>
    /// <param name="systemMessage">Optional system instructions.</param>
    /// <param name="userMessage">User prompt text.</param>
    /// <param name="outputExpectation">Optional note describing the expected output.</param>
    public AiPrompt(string systemMessage, string userMessage, string outputExpectation)
    {
        SystemMessage = systemMessage;
        UserMessage = userMessage;
        OutputExpectation = outputExpectation;
    }

    /// <summary>
    /// Gets optional system instructions.
    /// </summary>
    public string SystemMessage { get; }

    /// <summary>
    /// Gets user prompt text.
    /// </summary>
    public string UserMessage { get; }

    /// <summary>
    /// Gets optional output expectation text.
    /// </summary>
    public string OutputExpectation { get; }
}

/// <summary>
/// Represents one outbound AI provider request.
/// </summary>
public sealed class AiRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AiRequest"/> class.
    /// </summary>
    /// <param name="id">Stable request id.</param>
    /// <param name="prompt">Prompt payload.</param>
    /// <param name="providerName">Provider display name.</param>
    /// <param name="modelName">Model name.</param>
    /// <param name="createdAt">UTC creation timestamp.</param>
    public AiRequest(string id, AiPrompt prompt, string providerName, string modelName, DateTime createdAt)
    {
        Id = id;
        Prompt = prompt;
        ProviderName = providerName;
        ModelName = modelName;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// Gets the stable request id.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets prompt payload.
    /// </summary>
    public AiPrompt Prompt { get; }

    /// <summary>
    /// Gets provider display name.
    /// </summary>
    public string ProviderName { get; }

    /// <summary>
    /// Gets requested model name.
    /// </summary>
    public string ModelName { get; }

    /// <summary>
    /// Gets UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; }
}

/// <summary>
/// Represents one inbound AI provider response.
/// </summary>
public sealed class AiResponse
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AiResponse"/> class.
    /// </summary>
    /// <param name="requestId">Request id this response belongs to.</param>
    /// <param name="rawText">Response output text.</param>
    /// <param name="completedAt">UTC completion timestamp.</param>
    /// <param name="isSuccess">Whether the request completed successfully.</param>
    /// <param name="errorMessage">Optional error message.</param>
    public AiResponse(string requestId, string rawText, DateTime completedAt, bool isSuccess, string? errorMessage)
    {
        RequestId = requestId;
        RawText = rawText;
        CompletedAt = completedAt;
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Gets request id this response belongs to.
    /// </summary>
    public string RequestId { get; }

    /// <summary>
    /// Gets response output text.
    /// </summary>
    public string RawText { get; }

    /// <summary>
    /// Gets UTC completion timestamp.
    /// </summary>
    public DateTime CompletedAt { get; }

    /// <summary>
    /// Gets whether the request completed successfully.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    /// Gets optional error message.
    /// </summary>
    public string? ErrorMessage { get; }
}

/// <summary>
/// Represents one in-memory AI run log entry.
/// </summary>
public sealed class AiRunLogEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AiRunLogEntry"/> class.
    /// </summary>
    /// <param name="id">Stable run id.</param>
    /// <param name="request">Request associated with the run.</param>
    /// <param name="response">Optional response associated with the run.</param>
    /// <param name="startedAt">UTC start timestamp.</param>
    /// <param name="completedAt">Optional UTC completion timestamp.</param>
    /// <param name="status">Current run status.</param>
    public AiRunLogEntry(
        string id,
        AiRequest request,
        AiResponse? response,
        DateTime startedAt,
        DateTime? completedAt,
        string status)
    {
        Id = id;
        Request = request;
        Response = response;
        StartedAt = startedAt;
        CompletedAt = completedAt;
        Status = status;
    }

    /// <summary>
    /// Gets the stable run id.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets request associated with the run.
    /// </summary>
    public AiRequest Request { get; }

    /// <summary>
    /// Gets optional response associated with the run.
    /// </summary>
    public AiResponse? Response { get; }

    /// <summary>
    /// Gets UTC start timestamp.
    /// </summary>
    public DateTime StartedAt { get; }

    /// <summary>
    /// Gets optional UTC completion timestamp.
    /// </summary>
    public DateTime? CompletedAt { get; }

    /// <summary>
    /// Gets current run status.
    /// </summary>
    public string Status { get; }

    /// <summary>
    /// Creates a copy with response and final status values.
    /// </summary>
    /// <param name="response">Response to attach.</param>
    /// <param name="status">Final status.</param>
    /// <returns>Updated run log entry.</returns>
    public AiRunLogEntry Complete(AiResponse response, string status)
    {
        return new AiRunLogEntry(Id, Request, response, StartedAt, response.CompletedAt, status);
    }
}

/// <summary>
/// Represents AI provider configuration for the Prompt Lab.
/// </summary>
public sealed class AiProviderSettings
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AiProviderSettings"/> class.
    /// </summary>
    /// <param name="providerName">Provider display name.</param>
    /// <param name="modelName">Model name.</param>
    /// <param name="apiKeyEnvironmentVariableName">Environment variable that contains the API key.</param>
    /// <param name="endpoint">Provider endpoint.</param>
    public AiProviderSettings(
        string providerName,
        string modelName,
        string apiKeyEnvironmentVariableName,
        Uri endpoint)
    {
        ProviderName = providerName;
        ModelName = modelName;
        ApiKeyEnvironmentVariableName = apiKeyEnvironmentVariableName;
        Endpoint = endpoint;
    }

    /// <summary>
    /// Gets provider display name.
    /// </summary>
    public string ProviderName { get; }

    /// <summary>
    /// Gets model name.
    /// </summary>
    public string ModelName { get; }

    /// <summary>
    /// Gets the environment variable that contains the API key.
    /// </summary>
    public string ApiKeyEnvironmentVariableName { get; }

    /// <summary>
    /// Gets provider endpoint.
    /// </summary>
    public Uri Endpoint { get; }
}

/// <summary>
/// Sends AI requests to a configured provider.
/// </summary>
public interface IAiProviderClient
{
    /// <summary>
    /// Sends a request asynchronously and returns the provider response.
    /// </summary>
    /// <param name="request">AI request to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>AI provider response.</returns>
    Task<AiResponse> SendAsync(AiRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Phase 2 placeholder task model for planned AI operations.
/// </summary>
public sealed class AiTask
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AiTask"/> class.
    /// </summary>
    /// <param name="id">Task id.</param>
    /// <param name="name">Task name.</param>
    /// <param name="status">Task status text.</param>
    public AiTask(string id, string name, string status)
    {
        Id = id;
        Name = name;
        Status = status;
    }

    /// <summary>
    /// Gets task id.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets task name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets task status text.
    /// </summary>
    public string Status { get; }
}
