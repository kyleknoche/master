using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Http;
using System.Runtime.CompilerServices;
using KyleAI.Core;
using KyleAI.OpenAI;
using Workbench.Core;
using Workbench.Core.SystemResources;
using Workbench.Navigation;
using Workbench.Wpf.Coven;

namespace Workbench.Wpf;

/// <summary>
/// Main host view model for the Phase 1 workbench shell.
/// </summary>
public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly IAiProviderClient _aiProviderClient;
    private readonly IResourceInvestigator _resourceInvestigator;
    private WorkbenchNavigationItem? _selectedNavigationItem;
    private AiRunLogEntry? _lastPromptRun;
    private string _selectedModuleTitle = "Select a module";
    private string _selectedModuleDescription = "Choose an item in the left navigation panel.";
    private string _selectedModuleContent = "Module host is ready. Select any item to load placeholder content.";
    private string _promptLabSystemPrompt = "You are a concise creative workbench assistant.";
    private string _promptLabUserPrompt = string.Empty;
    private string _promptLabModelName = "gpt-5-mini";
    private string _promptLabStatus = "Ready";
    private string _promptLabOutput = "Prompt Lab is ready. Enter a user prompt and click Send.";
    private bool _isPromptRequestRunning;
    private string _resourceStatus = "Ready";
    private string _resourceCapturedAt = "Not captured";
    private string _memoryTotal = "-";
    private string _memoryAvailable = "-";
    private string _memoryUsed = "-";
    private string _memoryUsedPercent = "-";
    private WpfCovenRackDevice? _selectedRackDevice;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="navigationProvider">Provider that supplies typed navigation data.</param>
    public MainWindowViewModel(IWorkbenchNavigationProvider navigationProvider)
    {
        NavigationRoot = navigationProvider.GetNavigation();
        NavigationGroups = new ObservableCollection<WorkbenchNavigationGroup>(NavigationRoot.Groups);
        EventLogEntries = new ObservableCollection<WorkbenchEventLogEntry>();
        PromptRunLogEntries = new ObservableCollection<AiRunLogEntry>();
        PluginRackDevices = new ObservableCollection<WpfCovenRackDevice>(CreatePluginRackMockup());
        _selectedRackDevice = PluginRackDevices.FirstOrDefault();

        var providerSettings = OpenAiProviderClient.CreateDefaultSettings(_promptLabModelName);
        _aiProviderClient = new OpenAiProviderClient(new HttpClient(), providerSettings);
        _resourceInvestigator = new WindowsResourceInvestigator();

        AppendInfo("Workbench host startup complete.");
        AppendInfo("Navigation model loaded from Workbench.Navigation.");
        AppendInfo("Prompt Lab provider configured for OpenAI Responses API.");
        AppendInfo("Resource Investigator registered with Windows memory probe.");
        AppendInfo("Plugin Rack mockup seeded with COVEN Gen 3 rack devices.");

        var promptLab = NavigationRoot.Groups
            .SelectMany(group => group.Items)
            .FirstOrDefault(item => item.Id == "prompt-lab");

        if (promptLab is not null)
        {
            SelectedNavigationItem = promptLab;
        }
    }

    /// <summary>
    /// Gets app title displayed in the header.
    /// </summary>
    public string ApplicationTitle => "Mouthbreather Studio++";

    /// <summary>
    /// Gets app subtitle displayed in the header.
    /// </summary>
    public string ApplicationSubtitle => "Creative host for AI labs, files, music workflows, and experiments";

    /// <summary>
    /// Gets typed navigation root data.
    /// </summary>
    public WorkbenchNavigationRoot NavigationRoot { get; }

    /// <summary>
    /// Gets left-panel grouped navigation collection.
    /// </summary>
    public ObservableCollection<WorkbenchNavigationGroup> NavigationGroups { get; }

    /// <summary>
    /// Gets bottom console log entries.
    /// </summary>
    public ObservableCollection<WorkbenchEventLogEntry> EventLogEntries { get; }

    /// <summary>
    /// Gets in-memory Prompt Lab run entries.
    /// </summary>
    public ObservableCollection<AiRunLogEntry> PromptRunLogEntries { get; }

    /// <summary>
    /// Gets mock plugin rack devices for the first rack UI.
    /// </summary>
    public ObservableCollection<WpfCovenRackDevice> PluginRackDevices { get; }

    /// <summary>
    /// Gets or sets selected navigation item.
    /// </summary>
    public WorkbenchNavigationItem? SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set
        {
            if (ReferenceEquals(_selectedNavigationItem, value))
            {
                return;
            }

            _selectedNavigationItem = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsPromptLabSelected));
            OnPropertyChanged(nameof(IsResourceInvestigatorSelected));
            OnPropertyChanged(nameof(IsPluginRackSelected));
            OnPropertyChanged(nameof(IsPlaceholderModuleSelected));
            UpdateSelectedSurface();
            RaiseInspectorChanges();
        }
    }

    /// <summary>
    /// Gets a value indicating whether Prompt Lab is selected.
    /// </summary>
    public bool IsPromptLabSelected => SelectedNavigationItem?.Id == "prompt-lab";

    /// <summary>
    /// Gets a value indicating whether Resource Investigator is selected.
    /// </summary>
    public bool IsResourceInvestigatorSelected => SelectedNavigationItem?.Id == "resource-investigator";

    /// <summary>
    /// Gets a value indicating whether Plugin Rack is selected.
    /// </summary>
    public bool IsPluginRackSelected => SelectedNavigationItem?.Id == "plugin-rack";

    /// <summary>
    /// Gets a value indicating whether a placeholder module should be shown.
    /// </summary>
    public bool IsPlaceholderModuleSelected => !IsPromptLabSelected && !IsResourceInvestigatorSelected && !IsPluginRackSelected;

    /// <summary>
    /// Gets selected module host title.
    /// </summary>
    public string SelectedModuleTitle
    {
        get => _selectedModuleTitle;
        private set => SetProperty(ref _selectedModuleTitle, value);
    }

    /// <summary>
    /// Gets selected module description text.
    /// </summary>
    public string SelectedModuleDescription
    {
        get => _selectedModuleDescription;
        private set => SetProperty(ref _selectedModuleDescription, value);
    }

    /// <summary>
    /// Gets selected module placeholder content.
    /// </summary>
    public string SelectedModuleContent
    {
        get => _selectedModuleContent;
        private set => SetProperty(ref _selectedModuleContent, value);
    }

    /// <summary>
    /// Gets or sets the optional Prompt Lab system prompt.
    /// </summary>
    public string PromptLabSystemPrompt
    {
        get => _promptLabSystemPrompt;
        set => SetProperty(ref _promptLabSystemPrompt, value);
    }

    /// <summary>
    /// Gets or sets the Prompt Lab user prompt.
    /// </summary>
    public string PromptLabUserPrompt
    {
        get => _promptLabUserPrompt;
        set => SetProperty(ref _promptLabUserPrompt, value);
    }

    /// <summary>
    /// Gets the configured provider name.
    /// </summary>
    public string PromptLabProviderName => "OpenAI";

    /// <summary>
    /// Gets or sets the Prompt Lab model name.
    /// </summary>
    public string PromptLabModelName
    {
        get => _promptLabModelName;
        set
        {
            if (SetProperty(ref _promptLabModelName, value))
            {
                OnPropertyChanged(nameof(PromptInspectorModel));
            }
        }
    }

    /// <summary>
    /// Gets Prompt Lab status text.
    /// </summary>
    public string PromptLabStatus
    {
        get => _promptLabStatus;
        private set => SetProperty(ref _promptLabStatus, value);
    }

    /// <summary>
    /// Gets Prompt Lab output text.
    /// </summary>
    public string PromptLabOutput
    {
        get => _promptLabOutput;
        private set => SetProperty(ref _promptLabOutput, value);
    }

    /// <summary>
    /// Gets a value indicating whether the Prompt Lab request is running.
    /// </summary>
    public bool IsPromptRequestRunning
    {
        get => _isPromptRequestRunning;
        private set
        {
            if (SetProperty(ref _isPromptRequestRunning, value))
            {
                OnPropertyChanged(nameof(IsPromptSendEnabled));
                OnPropertyChanged(nameof(PromptSendButtonText));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether Prompt Lab can send a request.
    /// </summary>
    public bool IsPromptSendEnabled => !IsPromptRequestRunning;

    /// <summary>
    /// Gets Prompt Lab send button text.
    /// </summary>
    public string PromptSendButtonText => IsPromptRequestRunning ? "Sending..." : "Send";

    /// <summary>
    /// Gets Resource Investigator status text.
    /// </summary>
    public string ResourceStatus
    {
        get => _resourceStatus;
        private set => SetProperty(ref _resourceStatus, value);
    }

    /// <summary>
    /// Gets local time for the latest resource capture.
    /// </summary>
    public string ResourceCapturedAt
    {
        get => _resourceCapturedAt;
        private set => SetProperty(ref _resourceCapturedAt, value);
    }

    /// <summary>
    /// Gets total physical memory text.
    /// </summary>
    public string MemoryTotal
    {
        get => _memoryTotal;
        private set => SetProperty(ref _memoryTotal, value);
    }

    /// <summary>
    /// Gets available physical memory text.
    /// </summary>
    public string MemoryAvailable
    {
        get => _memoryAvailable;
        private set => SetProperty(ref _memoryAvailable, value);
    }

    /// <summary>
    /// Gets used physical memory text.
    /// </summary>
    public string MemoryUsed
    {
        get => _memoryUsed;
        private set => SetProperty(ref _memoryUsed, value);
    }

    /// <summary>
    /// Gets used physical memory percent text.
    /// </summary>
    public string MemoryUsedPercent
    {
        get => _memoryUsedPercent;
        private set => SetProperty(ref _memoryUsedPercent, value);
    }

    /// <summary>
    /// Gets or sets selected plugin rack device.
    /// </summary>
    public WpfCovenRackDevice? SelectedRackDevice
    {
        get => _selectedRackDevice;
        set
        {
            if (SetProperty(ref _selectedRackDevice, value))
            {
                OnPropertyChanged(nameof(RackInspectorDeviceId));
                OnPropertyChanged(nameof(RackInspectorRoute));
                OnPropertyChanged(nameof(RackInspectorArtifact));
                OnPropertyChanged(nameof(RackInspectorUpstream));
                OnPropertyChanged(nameof(RackInspectorDownstream));
                OnPropertyChanged(nameof(RackInspectorError));
            }
        }
    }

    /// <summary>
    /// Gets selected rack device id.
    /// </summary>
    public string RackInspectorDeviceId => SelectedRackDevice?.DeviceId ?? "-";

    /// <summary>
    /// Gets selected rack route text.
    /// </summary>
    public string RackInspectorRoute => SelectedRackDevice is null ? "-" : $"{SelectedRackDevice.RouteKind} -> {SelectedRackDevice.RouteKey}";

    /// <summary>
    /// Gets selected rack artifact path.
    /// </summary>
    public string RackInspectorArtifact => SelectedRackDevice?.BuildArtifactPath ?? "-";

    /// <summary>
    /// Gets selected rack upstream trace.
    /// </summary>
    public string RackInspectorUpstream => SelectedRackDevice?.UpstreamTrace ?? "-";

    /// <summary>
    /// Gets selected rack downstream trace.
    /// </summary>
    public string RackInspectorDownstream => SelectedRackDevice?.DownstreamTrace ?? "-";

    /// <summary>
    /// Gets selected rack error text.
    /// </summary>
    public string RackInspectorError => string.IsNullOrWhiteSpace(SelectedRackDevice?.ErrorText) ? "-" : SelectedRackDevice.ErrorText;

    /// <summary>
    /// Gets selected item id for inspector.
    /// </summary>
    public string InspectorId => SelectedNavigationItem?.Id ?? "-";

    /// <summary>
    /// Gets selected display name for inspector.
    /// </summary>
    public string InspectorDisplayName => SelectedNavigationItem?.DisplayName ?? "-";

    /// <summary>
    /// Gets selected category for inspector.
    /// </summary>
    public string InspectorCategory => SelectedNavigationItem?.Category ?? "-";

    /// <summary>
    /// Gets selected target key for inspector.
    /// </summary>
    public string InspectorTargetKey => SelectedNavigationItem?.Route.TargetKey ?? "-";

    /// <summary>
    /// Gets selected target kind for inspector.
    /// </summary>
    public string InspectorTargetKind => SelectedNavigationItem?.Route.TargetKind ?? "-";

    /// <summary>
    /// Gets selected description for inspector.
    /// </summary>
    public string InspectorDescription => SelectedNavigationItem?.Description ?? "-";

    /// <summary>
    /// Gets selected status for inspector.
    /// </summary>
    public string InspectorStatus => SelectedNavigationItem?.Status ?? "-";

    /// <summary>
    /// Gets latest Prompt Lab run id for the inspector.
    /// </summary>
    public string PromptInspectorRunId => _lastPromptRun?.Id ?? "-";

    /// <summary>
    /// Gets latest Prompt Lab provider for the inspector.
    /// </summary>
    public string PromptInspectorProvider => _lastPromptRun?.Request.ProviderName ?? PromptLabProviderName;

    /// <summary>
    /// Gets latest Prompt Lab model for the inspector.
    /// </summary>
    public string PromptInspectorModel => _lastPromptRun?.Request.ModelName ?? PromptLabModelName;

    /// <summary>
    /// Gets latest Prompt Lab status for the inspector.
    /// </summary>
    public string PromptInspectorStatus => _lastPromptRun?.Status ?? PromptLabStatus;

    /// <summary>
    /// Gets latest Prompt Lab completion timestamp for the inspector.
    /// </summary>
    public string PromptInspectorCompletedAt => _lastPromptRun?.CompletedAt?.ToLocalTime().ToString("g") ?? "-";

    /// <summary>
    /// Sends the Prompt Lab request asynchronously.
    /// </summary>
    /// <returns>A task representing the async operation.</returns>
    public async Task SendPromptAsync()
    {
        if (IsPromptRequestRunning)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(PromptLabUserPrompt))
        {
            PromptLabStatus = "User prompt is empty.";
            PromptLabOutput = "Type a user prompt before sending.";
            AppendWarning("Prompt Lab send blocked: user prompt is empty.");
            return;
        }

        var modelName = string.IsNullOrWhiteSpace(PromptLabModelName) ? "gpt-5-mini" : PromptLabModelName.Trim();
        var request = new AiRequest(
            CreateShortId("req"),
            new AiPrompt(PromptLabSystemPrompt.Trim(), PromptLabUserPrompt.Trim(), "Plain text response"),
            PromptLabProviderName,
            modelName,
            DateTime.UtcNow);

        var run = new AiRunLogEntry(CreateShortId("run"), request, null, DateTime.UtcNow, null, "Running");
        PromptRunLogEntries.Add(run);
        _lastPromptRun = run;
        RaisePromptInspectorChanges();

        PromptLabStatus = $"Sending {request.Id}...";
        PromptLabOutput = "Waiting for provider response...";
        IsPromptRequestRunning = true;

        AppendInfo($"Prompt Lab request created: {request.Id}.");
        AppendInfo($"Prompt Lab request sent to {request.ProviderName} using {request.ModelName}.");

        try
        {
            var response = await _aiProviderClient.SendAsync(request, CancellationToken.None);
            var finalStatus = response.IsSuccess ? "Completed" : "Failed";
            var completedRun = run.Complete(response, finalStatus);
            ReplaceRun(run, completedRun);
            _lastPromptRun = completedRun;

            PromptLabOutput = response.RawText;
            PromptLabStatus = response.IsSuccess ? $"Completed {request.Id}" : $"Failed {request.Id}";

            if (response.IsSuccess)
            {
                AppendInfo($"Prompt Lab response received for {request.Id}.");
            }
            else if (response.ErrorMessage?.Contains("Missing API key", StringComparison.OrdinalIgnoreCase) == true)
            {
                AppendWarning(response.ErrorMessage);
            }
            else
            {
                AppendError($"Prompt Lab request failed for {request.Id}: {response.ErrorMessage}");
            }
        }
        finally
        {
            IsPromptRequestRunning = false;
            RaisePromptInspectorChanges();
        }
    }

    /// <summary>
    /// Clears Prompt Lab prompt and output text.
    /// </summary>
    public void ClearPromptLab()
    {
        PromptLabUserPrompt = string.Empty;
        PromptLabOutput = "Prompt Lab cleared. Enter a user prompt and click Send.";
        PromptLabStatus = "Ready";
        AppendInfo("Prompt Lab cleared.");
    }

    /// <summary>
    /// Refreshes Resource Investigator data.
    /// </summary>
    /// <returns>A task representing the async operation.</returns>
    public async Task RefreshResourceInvestigatorAsync()
    {
        ResourceStatus = "Scanning";
        AppendInfo("Resource Investigator scan started.");

        var snapshot = await _resourceInvestigator.CaptureAsync();
        MemoryTotal = FormatBytes(snapshot.Memory.TotalBytes);
        MemoryAvailable = FormatBytes(snapshot.Memory.AvailableBytes);
        MemoryUsed = FormatBytes(snapshot.Memory.UsedBytes);
        MemoryUsedPercent = $"{snapshot.Memory.UsedPercent:0.0}%";
        ResourceCapturedAt = snapshot.CapturedAt.LocalDateTime.ToString("g");

        var warning = snapshot.ProbeResults.FirstOrDefault(result => !string.IsNullOrWhiteSpace(result.Warning))?.Warning;
        if (warning is not null)
        {
            ResourceStatus = "Warning";
            AppendWarning(warning);
            return;
        }

        ResourceStatus = "Ready";
        AppendInfo($"Resource Investigator captured RAM usage: {MemoryUsed} used of {MemoryTotal}.");
    }

    /// <summary>
    /// Logs the current mock Plugin Rack scan action.
    /// </summary>
    public void ScanPluginRack()
    {
        AppendInfo($"Plugin Rack mock scan inspected {PluginRackDevices.Count} rack slots.");
    }

    /// <summary>
    /// Appends informational text to the bottom console.
    /// </summary>
    /// <param name="message">Message text.</param>
    public void AppendInfo(string message)
    {
        EventLogEntries.Add(WorkbenchEventLogEntry.Info(message));
    }

    /// <summary>
    /// Appends warning text to the bottom console.
    /// </summary>
    /// <param name="message">Message text.</param>
    public void AppendWarning(string message)
    {
        EventLogEntries.Add(WorkbenchEventLogEntry.Warning(message));
    }

    /// <summary>
    /// Appends error text to the bottom console.
    /// </summary>
    /// <param name="message">Message text.</param>
    public void AppendError(string message)
    {
        EventLogEntries.Add(WorkbenchEventLogEntry.Error(message));
    }

    /// <summary>
    /// Notifies listeners when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    private void UpdateSelectedSurface()
    {
        if (SelectedNavigationItem is null)
        {
            SelectedModuleTitle = "Select a module";
            SelectedModuleDescription = "Choose an item in the left navigation panel.";
            SelectedModuleContent = "Module host is ready. Select any item to load placeholder content.";
            return;
        }

        SelectedModuleTitle = SelectedNavigationItem.DisplayName;
        SelectedModuleDescription = IsPromptLabSelected
            ? "Thin AI integration test for sending one prompt and inspecting the practical request lifecycle."
            : IsResourceInvestigatorSelected
            ? "Local system probe for inspecting RAM now, with CPU, disk, GPU, and process views ready to grow here."
            : IsPluginRackSelected
            ? "Mock rack surface for quick-build DLL devices, mount state, and topological trace relationships."
            : SelectedNavigationItem.Description;
        SelectedModuleContent = BuildPlaceholderContent(SelectedNavigationItem);

        var routeSelection = new WorkbenchRouteSelection(
            SelectedNavigationItem.Id,
            SelectedNavigationItem.Route.TargetKey,
            SelectedNavigationItem.Route.TargetKind);

        AppendInfo($"Selected navigation item: {SelectedNavigationItem.DisplayName} ({SelectedNavigationItem.Id}).");
        AppendInfo($"Resolved fake route: {routeSelection.TargetKind} -> {routeSelection.TargetKey}.");
        AppendInfo(IsPromptLabSelected
            ? "Loaded Prompt Lab module."
            : IsResourceInvestigatorSelected
            ? "Loaded Resource Investigator module."
            : IsPluginRackSelected
            ? "Loaded Plugin Rack mockup module."
            : $"Loaded placeholder module content for {SelectedNavigationItem.DisplayName}.");
    }

    private static IReadOnlyList<WpfCovenRackDevice> CreatePluginRackMockup()
    {
        const string sourceRoot = @"C:\Projects\master\Plugins";

        var resourceCore = new WpfCovenRackDevice(
            "resource-probe-core",
            "Resource Probe Core",
            "Base generated DLL that exposes hardware probe contracts for downstream devices.",
            "system.resource.probe.core")
        {
            SlotNumber = 1,
            DeviceId = "resource-probe-core",
            Category = "System",
            RouteKey = "system.resource.probe.core",
            RouteKind = "Library",
            SourceAssemblyPath = $@"{sourceRoot}\ResourceProbeCore\ResourceProbeCore.dll",
            BuildArtifactPath = @"artifacts\coven\resource-probe-core\bin\ResourceProbeCore.dll",
            UpstreamTrace = "none",
            DownstreamTrace = "ram-investigator, optimization-advisor",
            SortOrder = 10,
        };
        resourceCore.State = Core.Coven.CovenObjectState.Ready;

        var ramInvestigator = new WpfCovenRackDevice(
            "ram-investigator",
            "RAM Investigator",
            "Generated DLL that reads memory snapshots and emits normalized pressure signals.",
            "system.resource.ram")
        {
            SlotNumber = 2,
            DeviceId = "ram-investigator",
            Category = "System",
            RouteKey = "system.resource.ram",
            RouteKind = "Module",
            SourceAssemblyPath = $@"{sourceRoot}\RamInvestigator\RamInvestigator.dll",
            BuildArtifactPath = @"artifacts\coven\ram-investigator\bin\RamInvestigator.dll",
            UpstreamTrace = "resource-probe-core",
            DownstreamTrace = "optimization-advisor",
            SortOrder = 20,
        };
        ramInvestigator.State = Core.Coven.CovenObjectState.Ready;

        var advisor = new WpfCovenRackDevice(
            "optimization-advisor",
            "Optimization Advisor",
            "AI-generated recommendation DLL that consumes hardware signals and proposes actions.",
            "system.optimization.advisor")
        {
            SlotNumber = 3,
            DeviceId = "optimization-advisor",
            Category = "AI Logic",
            RouteKey = "system.optimization.advisor",
            RouteKind = "Module",
            SourceAssemblyPath = $@"{sourceRoot}\OptimizationAdvisor\OptimizationAdvisor.dll",
            BuildArtifactPath = @"artifacts\coven\optimization-advisor\bin\OptimizationAdvisor.dll",
            UpstreamTrace = "resource-probe-core, ram-investigator",
            DownstreamTrace = "none",
            SortOrder = 30,
        };
        advisor.State = Core.Coven.CovenObjectState.Warning;

        var missingDevice = new WpfCovenRackDevice(
            "bounce-manager",
            "Bounce Manager",
            "Music workflow device reserved for a future quick-build DLL.",
            "music.bounce.manager")
        {
            SlotNumber = 4,
            DeviceId = "bounce-manager",
            Category = "Music",
            RouteKey = "music.bounce.manager",
            RouteKind = "Module",
            SourceAssemblyPath = $@"{sourceRoot}\BounceManager\BounceManager.dll",
            BuildArtifactPath = @"artifacts\coven\bounce-manager\bin\BounceManager.dll",
            UpstreamTrace = "none",
            DownstreamTrace = "none",
            ErrorText = "DLL not built yet. Waiting for quick-build artifact.",
            SortOrder = 40,
        };

        return [resourceCore, ramInvestigator, advisor, missingDevice];
    }

    private static string BuildPlaceholderContent(WorkbenchNavigationItem item)
    {
        if (item.Id == "ai-object-lab")
        {
            return "AI Object Lab is reserved for Phase 2. The host is ready, but live AI request/response behavior is intentionally deferred.";
        }

        return $"{item.DisplayName} is hosted as a Phase 1 placeholder module. This area will later load richer controls for {item.Route.TargetKey}.";
    }

    private static string FormatBytes(ulong bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = (double)bytes;
        var unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.##} {units[unit]}";
    }

    private static string CreateShortId(string prefix)
    {
        return $"{prefix}_{Guid.NewGuid():N}"[..16];
    }

    private void ReplaceRun(AiRunLogEntry originalRun, AiRunLogEntry completedRun)
    {
        var index = PromptRunLogEntries.IndexOf(originalRun);
        if (index >= 0)
        {
            PromptRunLogEntries[index] = completedRun;
        }
    }

    private void RaiseInspectorChanges()
    {
        OnPropertyChanged(nameof(InspectorId));
        OnPropertyChanged(nameof(InspectorDisplayName));
        OnPropertyChanged(nameof(InspectorCategory));
        OnPropertyChanged(nameof(InspectorTargetKey));
        OnPropertyChanged(nameof(InspectorTargetKind));
        OnPropertyChanged(nameof(InspectorDescription));
        OnPropertyChanged(nameof(InspectorStatus));
    }

    private void RaisePromptInspectorChanges()
    {
        OnPropertyChanged(nameof(PromptInspectorRunId));
        OnPropertyChanged(nameof(PromptInspectorProvider));
        OnPropertyChanged(nameof(PromptInspectorModel));
        OnPropertyChanged(nameof(PromptInspectorStatus));
        OnPropertyChanged(nameof(PromptInspectorCompletedAt));
    }

    private bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return false;
        }

        storage = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
