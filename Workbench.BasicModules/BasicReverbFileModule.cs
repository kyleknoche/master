using System.Text.Json;
using Workbench.Core.Plugins;

namespace Workbench.BasicModules;

/// <summary>Example automation-ready file module that applies a first-pass feedback-delay reverb.</summary>
public sealed class BasicReverbFileModule : IStudioFileModule
{
	/// <summary>Gets the plugin manifest exposed to the host.</summary>
	public MBSPluginManifest Manifest { get; } = new(
		"studio.basic.reverb-file",
		"Basic Reverb File Module",
		"Automation-ready example module that runs on a file and writes a reverb report.",
		"0.1.0",
		"audio.reverb.basic",
		"FileProcessor",
		"Audio Processor",
		100);

	/// <summary>Gets the supported reverb parameter definitions.</summary>
	public IReadOnlyList<StudioModuleParameter> Parameters { get; } =
	[
		new("mix", "Mix", StudioModuleParameterType.Percent, "25", "0", "100", "%", true, StudioAutomationMode.Envelope, [], "Wet/dry balance."),
		new("roomSize", "Room Size", StudioModuleParameterType.Percent, "40", "0", "100", "%", true, StudioAutomationMode.Envelope, [], "Virtual room size."),
		new("decaySeconds", "Decay", StudioModuleParameterType.Number, "1.8", "0.1", "12", "s", true, StudioAutomationMode.Envelope, [], "Reverb tail length."),
		new("preDelayMs", "Pre-delay", StudioModuleParameterType.TimeMilliseconds, "20", "0", "250", "ms", true, StudioAutomationMode.Envelope, [], "Delay before reverb begins."),
		new("quality", "Quality", StudioModuleParameterType.Choice, "Balanced", null, null, "", false, StudioAutomationMode.Static, ["Draft", "Balanced", "High"], "Processing quality mode.")
	];

	/// <summary>Processes a 16-bit PCM WAV input and writes audio and JSON report outputs.</summary>
	/// <param name="request">Input, output, and effective parameter values.</param>
	/// <param name="cancellationToken">Token used to cancel processing.</param>
	/// <returns>Module result containing outputs or a failure diagnostic.</returns>
	public StudioModuleResult Run(StudioModuleRequest request, CancellationToken cancellationToken = default)
	{
		if (!File.Exists(request.InputFilePath))
		{
			return new StudioModuleResult(false, $"Input file does not exist: {request.InputFilePath}", [], new Dictionary<string, string>(), []);
		}

		Directory.CreateDirectory(request.OutputFolder);
		var inputName = Path.GetFileNameWithoutExtension(request.InputFilePath);
		var inputExtension = Path.GetExtension(request.InputFilePath);
		var outputFile = Path.Combine(request.OutputFolder, $"{inputName}.basic-reverb{inputExtension}");
		var reportFile = Path.Combine(request.OutputFolder, $"{inputName}.basic-reverb.report.json");

		var effectiveParameters = Parameters.ToDictionary(
			parameter => parameter.Id,
			parameter => request.ParameterValues.TryGetValue(parameter.Id, out var value) ? value : parameter.DefaultValue,
			StringComparer.OrdinalIgnoreCase);

		if (!TryReadPcm16Wave(request.InputFilePath, out var wave, out var readError))
		{
			return new StudioModuleResult(false, readError, [], effectiveParameters, ["Only uncompressed 16-bit PCM WAV files are supported by this first real module."]);
		}

		var mix = ReadPercent(effectiveParameters, "mix") / 100.0;
		var roomSize = ReadPercent(effectiveParameters, "roomSize") / 100.0;
		var decaySeconds = ReadDouble(effectiveParameters, "decaySeconds", 1.8, 0.1, 12);
		var preDelayMs = ReadDouble(effectiveParameters, "preDelayMs", 20, 0, 250);
		var processedSamples = ApplyFeedbackDelayReverb(wave.Samples, wave.SampleRate, wave.Channels, mix, roomSize, decaySeconds, preDelayMs);
		WritePcm16Wave(outputFile, wave.SampleRate, wave.Channels, processedSamples);

		var report = new
		{
			moduleId = Manifest.Id,
			manifest = Manifest,
			inputFile = Path.GetFullPath(request.InputFilePath),
			outputFile = Path.GetFullPath(outputFile),
			format = new
			{
				wave.SampleRate,
				wave.Channels,
				bitsPerSample = 16,
				sampleCount = wave.Samples.Length
			},
			parameters = effectiveParameters,
			processing = new
			{
				algorithm = "feedback-delay-reverb",
				mix,
				roomSize,
				decaySeconds,
				preDelayMs
			},
			note = "Real first-pass DSP: 16-bit PCM WAV samples were processed with a simple feedback delay reverb."
		};

		File.WriteAllText(reportFile, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));

		return new StudioModuleResult(
			true,
			"Basic reverb processing completed.",
			[
				new StudioModuleOutput(Path.GetFullPath(outputFile), "ProcessedAudioFile", "16-bit PCM WAV processed with feedback delay reverb."),
				new StudioModuleOutput(Path.GetFullPath(reportFile), "AutomationReport", "JSON report containing effective parameter values.")
			],
			effectiveParameters,
			[]);
	}

	private static short[] ApplyFeedbackDelayReverb(short[] input, int sampleRate, int channels, double mix, double roomSize, double decaySeconds, double preDelayMs)
	{
		var delayFrames = Math.Max(1, (int)(sampleRate * (preDelayMs / 1000.0)));
		var delaySamples = Math.Max(channels, delayFrames * channels);
		var delay = new double[delaySamples];
		var output = new short[input.Length];
		var feedback = Math.Clamp(0.18 + (roomSize * 0.42) + (Math.Min(decaySeconds, 6) * 0.035), 0.18, 0.86);

		for (var index = 0; index < input.Length; index++)
		{
			var delayIndex = index % delay.Length;
			var dry = input[index] / 32768.0;
			var wet = delay[delayIndex];
			var processed = (dry * (1.0 - mix)) + (wet * mix);
			delay[delayIndex] = Math.Clamp(dry + (wet * feedback), -1.0, 1.0);
			output[index] = ToPcm16(processed);
		}

		return output;
	}

	private static short ToPcm16(double value)
	{
		var clamped = Math.Clamp(value, -1.0, 1.0);
		return (short)Math.Round(clamped * short.MaxValue);
	}

	private static double ReadPercent(IReadOnlyDictionary<string, string> values, string key)
	{
		return ReadDouble(values, key, 0, 0, 100);
	}

	private static double ReadDouble(IReadOnlyDictionary<string, string> values, string key, double fallback, double min, double max)
	{
		if (!values.TryGetValue(key, out var raw) || !double.TryParse(raw, out var value))
		{
			return fallback;
		}

		return Math.Clamp(value, min, max);
	}

	private static bool TryReadPcm16Wave(string path, out Pcm16Wave wave, out string error)
	{
		wave = default;
		error = string.Empty;

		using var stream = File.OpenRead(path);
		using var reader = new BinaryReader(stream);
		if (ReadFourCc(reader) != "RIFF")
		{
			error = "Input is not a RIFF file.";
			return false;
		}

		reader.ReadInt32();
		if (ReadFourCc(reader) != "WAVE")
		{
			error = "Input is not a WAVE file.";
			return false;
		}

		ushort audioFormat = 0;
		ushort channels = 0;
		int sampleRate = 0;
		ushort bitsPerSample = 0;
		byte[]? data = null;

		while (stream.Position + 8 <= stream.Length)
		{
			var chunkId = ReadFourCc(reader);
			var chunkSize = reader.ReadInt32();
			var chunkStart = stream.Position;

			if (chunkId == "fmt ")
			{
				audioFormat = reader.ReadUInt16();
				channels = reader.ReadUInt16();
				sampleRate = reader.ReadInt32();
				reader.ReadInt32();
				reader.ReadUInt16();
				bitsPerSample = reader.ReadUInt16();
			}
			else if (chunkId == "data")
			{
				data = reader.ReadBytes(chunkSize);
			}

			stream.Position = chunkStart + chunkSize + (chunkSize % 2);
		}

		if (audioFormat != 1 || bitsPerSample != 16 || channels == 0 || sampleRate <= 0 || data is null)
		{
			error = $"Unsupported WAV format. Required PCM 16-bit; found format={audioFormat}, bits={bitsPerSample}, channels={channels}, sampleRate={sampleRate}.";
			return false;
		}

		var samples = new short[data.Length / 2];
		Buffer.BlockCopy(data, 0, samples, 0, samples.Length * 2);
		wave = new Pcm16Wave(sampleRate, channels, samples);
		return true;
	}

	private static void WritePcm16Wave(string path, int sampleRate, int channels, short[] samples)
	{
		var dataByteLength = samples.Length * 2;
		using var stream = File.Create(path);
		using var writer = new BinaryWriter(stream);
		WriteFourCc(writer, "RIFF");
		writer.Write(36 + dataByteLength);
		WriteFourCc(writer, "WAVE");
		WriteFourCc(writer, "fmt ");
		writer.Write(16);
		writer.Write((ushort)1);
		writer.Write((ushort)channels);
		writer.Write(sampleRate);
		writer.Write(sampleRate * channels * 2);
		writer.Write((ushort)(channels * 2));
		writer.Write((ushort)16);
		WriteFourCc(writer, "data");
		writer.Write(dataByteLength);
		var data = new byte[dataByteLength];
		Buffer.BlockCopy(samples, 0, data, 0, data.Length);
		writer.Write(data);
	}

	private static string ReadFourCc(BinaryReader reader)
	{
		return new string(reader.ReadChars(4));
	}

	private static void WriteFourCc(BinaryWriter writer, string value)
	{
		writer.Write(value.ToCharArray());
	}

	private readonly record struct Pcm16Wave(int SampleRate, int Channels, short[] Samples);
}
