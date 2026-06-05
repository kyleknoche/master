using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Data;
using KyleAI.Core;
using KyleAI.OpenAI;
using Workbench.Bounce;
using Workbench.Core;
using Workbench.Core.Coven;
using Workbench.Core.ObjectModeling;
using Workbench.Core.SystemResources;
using Workbench.Core.Uml;
using Workbench.Navigation;
using Workbench.Wpf.Coven;

namespace Workbench.Wpf;

/// <summary>
/// Main host view model for the Phase 1 workbench shell.
/// </summary>
public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private const string DefaultBounceTargetPath = @"C:\Users\kfkno\Downloads\lovego\Bounce alLTHEWAY\Bounce {AIN";

    private readonly IAiProviderClient _aiProviderClient;
    private readonly IObjectModelerEngine _objectModelerEngine;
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
    private string _objectModelLabSystemPrompt = "Infer COVEN Generation 4 nodes and relationships from the provided source snapshot. Return strict JSON only.";
    private string _objectModelLabInput = "";
    private string _objectModelLabModelName = "gpt-5-mini";
    private string _objectModelLabStatus = "Ready";
    private string _objectModelLabOutput = "Object Model Lab is ready. Click Infer Gen4 to generate fourth-generation objects and relationships.";
    private bool _isObjectModelInferenceRunning;
    private string _umlDraftText = "class ResourceProbeCore\nclass RamInvestigator\nclass OptimizationAdvisor\nResourceProbeCore -> RamInvestigator : emits\nRamInvestigator -> OptimizationAdvisor : feeds";
    private string _umlStatus = "Ready";
    private string _umlRelationshipSummary = "No UML parse has been run yet.";
    private string _umlLastGraphJson = "{}";
    private int _umlErrorCount;
    private int _umlWarningCount;
    private int _umlClassCount;
    private int _umlRelationshipCount;
    private bool _umlHasCycle;
    private double _umlObjectScale = 1.0;
    private double _umlObjectRotationX = 24.0;
    private double _umlObjectRotationY = 30.0;
    private string _umlObjectBrush = "#2D8DA1";
    private string _umlObjectBackBrush = "#246D7D";
    private string _gen4Summary = "Nodes inferred: -\nRelationships inferred: -\nGeneration value: -";
    private UmlGraph? _lastValidUmlGraph;
    private string _resourceStatus = "Ready";
    private string _resourceCapturedAt = "Not captured";
    private string _memoryTotal = "-";
    private string _memoryAvailable = "-";
    private string _memoryUsed = "-";
    private string _memoryUsedPercent = "-";
    private string _bounceStatus = "Ready";
    private string _bounceTargetPath = DefaultBounceTargetPath;
    private string _bounceScannedAt = "Not loaded";
    private string _bounceTotalSize = "-";
    private string _bounceLongestDuration = "-";
    private string _bounceCsvPath = Path.Combine(DefaultBounceTargetPath, "bounce-analysis.csv");
    private string _bounceIndexPath = Path.Combine(DefaultBounceTargetPath, "bounce-index.json");
    private string _bounceRenamedCopyFolder = Path.Combine(DefaultBounceTargetPath, "mbpers-audio-analyst-renamed");
    private string _lastDllFeedPackagePath = "-";
    private bool _isBounceRefreshRunning;
    private WpfCovenRackDevice? _selectedRackDevice;
    private BounceAudioFile? _selectedBounceFile;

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
        UmlDiagnostics = new ObservableCollection<UmlDiagnostic>();
        UmlGraphNodes = new ObservableCollection<UmlGraphNodeView>();
        UmlGraphEdges = new ObservableCollection<UmlGraphEdgeView>();
        PluginRackDevices = new ObservableCollection<WpfCovenRackDevice>(CreatePluginRackMockup());
        BounceAudioFiles = new ObservableCollection<BounceAudioFile>();
        BounceAudioFilesView = CollectionViewSource.GetDefaultView(BounceAudioFiles);
        BounceAudioFilesView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(BounceAudioFile.Role)));
        BounceAudioFilesView.SortDescriptions.Add(new SortDescription(nameof(BounceAudioFile.Role), ListSortDirection.Ascending));
        BounceAudioFilesView.SortDescriptions.Add(new SortDescription(nameof(BounceAudioFile.FileName), ListSortDirection.Ascending));
        _selectedRackDevice = PluginRackDevices.FirstOrDefault();

        var providerSettings = OpenAiProviderClient.CreateDefaultSettings(_promptLabModelName);
        _aiProviderClient = new OpenAiProviderClient(new HttpClient(), providerSettings);
        _objectModelerEngine = new DefaultObjectModelerEngine();
        _resourceInvestigator = new WindowsResourceInvestigator();

        AppendInfo("Workbench host startup complete.");
        AppendInfo("Navigation model loaded from Workbench.Navigation.");
        AppendInfo("Prompt Lab provider configured for OpenAI Responses API.");
        AppendInfo("Resource Investigator registered with Windows memory probe.");
        AppendInfo("Plugin Rack mockup seeded with COVEN Gen 3 rack devices.");
        AppendInfo("Bounce Manager registered for MBPERS++ audio analysis.");
        SeedObjectModelLabInput();
        AnalyzeUmlDraft();

        var prioritizedStartupItem = NavigationRoot.Groups
            .SelectMany(group => group.Items)
            .FirstOrDefault(item => item.Id == "object-model-lab")
            ?? NavigationRoot.Groups
                .SelectMany(group => group.Items)
                .FirstOrDefault(item => item.Id == "prompt-lab");

        if (prioritizedStartupItem is not null)
        {
            SelectedNavigationItem = prioritizedStartupItem;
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
    /// Gets the current UML parse diagnostics for Object Model Lab.
    /// </summary>
    public ObservableCollection<UmlDiagnostic> UmlDiagnostics { get; }

    /// <summary>
    /// Gets visual UML graph nodes for the Object Model Lab canvas.
    /// </summary>
    public ObservableCollection<UmlGraphNodeView> UmlGraphNodes { get; }

    /// <summary>
    /// Gets visual UML graph edges for the Object Model Lab canvas.
    /// </summary>
    public ObservableCollection<UmlGraphEdgeView> UmlGraphEdges { get; }

    /// <summary>
    /// Gets mock plugin rack devices for the first rack UI.
    /// </summary>
    public ObservableCollection<WpfCovenRackDevice> PluginRackDevices { get; }

    /// <summary>
    /// Gets analyzed bounce audio files.
    /// </summary>
    public ObservableCollection<BounceAudioFile> BounceAudioFiles { get; }

    /// <summary>
    /// Gets grouped and sorted bounce audio files for the WPF analyst table.
    /// </summary>
    public ICollectionView BounceAudioFilesView { get; }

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
            OnPropertyChanged(nameof(IsObjectModelLabSelected));
            OnPropertyChanged(nameof(IsResourceInvestigatorSelected));
            OnPropertyChanged(nameof(IsBounceManagerSelected));
            OnPropertyChanged(nameof(IsPluginRackSelected));
            OnPropertyChanged(nameof(IsPlaceholderModuleSelected));
            UpdateSelectedSurface();
            RaiseInspectorChanges();

            if (IsBounceManagerSelected && BounceAudioFiles.Count == 0 && !IsBounceRefreshRunning)
            {
                _ = RefreshBounceManagerAsync();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether Prompt Lab is selected.
    /// </summary>
    public bool IsPromptLabSelected => SelectedNavigationItem?.Id == "prompt-lab";

    /// <summary>
    /// Gets a value indicating whether Object Model Lab is selected.
    /// </summary>
    public bool IsObjectModelLabSelected => SelectedNavigationItem?.Id == "object-model-lab";

    /// <summary>
    /// Gets a value indicating whether Resource Investigator is selected.
    /// </summary>
    public bool IsResourceInvestigatorSelected => SelectedNavigationItem?.Id == "resource-investigator";

    /// <summary>
    /// Gets a value indicating whether Bounce Manager is selected.
    /// </summary>
    public bool IsBounceManagerSelected => SelectedNavigationItem?.Id == "bounce-manager";

    /// <summary>
    /// Gets a value indicating whether Plugin Rack is selected.
    /// </summary>
    public bool IsPluginRackSelected => SelectedNavigationItem?.Id == "plugin-rack";

    /// <summary>
    /// Gets a value indicating whether a placeholder module should be shown.
    /// </summary>
    public bool IsPlaceholderModuleSelected => !IsPromptLabSelected && !IsObjectModelLabSelected && !IsResourceInvestigatorSelected && !IsBounceManagerSelected && !IsPluginRackSelected;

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
    /// Gets or sets Object Model Lab system prompt.
    /// </summary>
    public string ObjectModelLabSystemPrompt
    {
        get => _objectModelLabSystemPrompt;
        set => SetProperty(ref _objectModelLabSystemPrompt, value);
    }

    /// <summary>
    /// Gets or sets Object Model Lab source snapshot input.
    /// </summary>
    public string ObjectModelLabInput
    {
        get => _objectModelLabInput;
        set => SetProperty(ref _objectModelLabInput, value);
    }

    /// <summary>
    /// Gets or sets Object Model Lab model name.
    /// </summary>
    public string ObjectModelLabModelName
    {
        get => _objectModelLabModelName;
        set => SetProperty(ref _objectModelLabModelName, value);
    }

    /// <summary>
    /// Gets Object Model Lab status text.
    /// </summary>
    public string ObjectModelLabStatus
    {
        get => _objectModelLabStatus;
        private set => SetProperty(ref _objectModelLabStatus, value);
    }

    /// <summary>
    /// Gets Object Model Lab output text.
    /// </summary>
    public string ObjectModelLabOutput
    {
        get => _objectModelLabOutput;
        private set => SetProperty(ref _objectModelLabOutput, value);
    }

    /// <summary>
    /// Gets a value indicating whether Object Model Lab inference is running.
    /// </summary>
    public bool IsObjectModelInferenceRunning
    {
        get => _isObjectModelInferenceRunning;
        private set
        {
            if (SetProperty(ref _isObjectModelInferenceRunning, value))
            {
                OnPropertyChanged(nameof(IsObjectModelInferEnabled));
                OnPropertyChanged(nameof(ObjectModelInferButtonText));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether Object Model Lab can run inference.
    /// </summary>
    public bool IsObjectModelInferEnabled => !IsObjectModelInferenceRunning;

    /// <summary>
    /// Gets Object Model Lab infer button text.
    /// </summary>
    public string ObjectModelInferButtonText => IsObjectModelInferenceRunning ? "Inferring..." : "Infer Gen4";

    /// <summary>
    /// Gets or sets UML draft text for Object Model Lab editing.
    /// </summary>
    public string UmlDraftText
    {
        get => _umlDraftText;
        set => SetProperty(ref _umlDraftText, value);
    }

    /// <summary>
    /// Gets UML parser status text.
    /// </summary>
    public string UmlStatus
    {
        get => _umlStatus;
        private set => SetProperty(ref _umlStatus, value);
    }

    /// <summary>
    /// Gets UML relationship summary text.
    /// </summary>
    public string UmlRelationshipSummary
    {
        get => _umlRelationshipSummary;
        private set => SetProperty(ref _umlRelationshipSummary, value);
    }

    /// <summary>
    /// Gets last valid UML graph JSON.
    /// </summary>
    public string UmlLastGraphJson
    {
        get => _umlLastGraphJson;
        private set => SetProperty(ref _umlLastGraphJson, value);
    }

    /// <summary>
    /// Gets current UML parser error count.
    /// </summary>
    public int UmlErrorCount
    {
        get => _umlErrorCount;
        private set => SetProperty(ref _umlErrorCount, value);
    }

    /// <summary>
    /// Gets current UML parser warning count.
    /// </summary>
    public int UmlWarningCount
    {
        get => _umlWarningCount;
        private set => SetProperty(ref _umlWarningCount, value);
    }

    /// <summary>
    /// Gets parsed UML class count.
    /// </summary>
    public int UmlClassCount
    {
        get => _umlClassCount;
        private set => SetProperty(ref _umlClassCount, value);
    }

    /// <summary>
    /// Gets parsed UML relationship count.
    /// </summary>
    public int UmlRelationshipCount
    {
        get => _umlRelationshipCount;
        private set => SetProperty(ref _umlRelationshipCount, value);
    }

    /// <summary>
    /// Gets a value indicating whether UML relationships contain a direct cycle pair.
    /// </summary>
    public bool UmlHasCycle
    {
        get => _umlHasCycle;
        private set => SetProperty(ref _umlHasCycle, value);
    }

    /// <summary>
    /// Gets 3D object scale for UML complexity preview.
    /// </summary>
    public double UmlObjectScale
    {
        get => _umlObjectScale;
        private set => SetProperty(ref _umlObjectScale, value);
    }

    /// <summary>
    /// Gets 3D object X-axis rotation.
    /// </summary>
    public double UmlObjectRotationX
    {
        get => _umlObjectRotationX;
        private set => SetProperty(ref _umlObjectRotationX, value);
    }

    /// <summary>
    /// Gets 3D object Y-axis rotation.
    /// </summary>
    public double UmlObjectRotationY
    {
        get => _umlObjectRotationY;
        private set => SetProperty(ref _umlObjectRotationY, value);
    }

    /// <summary>
    /// Gets front brush color for the UML 3D object.
    /// </summary>
    public string UmlObjectBrush
    {
        get => _umlObjectBrush;
        private set => SetProperty(ref _umlObjectBrush, value);
    }

    /// <summary>
    /// Gets back brush color for the UML 3D object.
    /// </summary>
    public string UmlObjectBackBrush
    {
        get => _umlObjectBackBrush;
        private set => SetProperty(ref _umlObjectBackBrush, value);
    }

    /// <summary>
    /// Gets compact validated Gen4 inference summary.
    /// </summary>
    public string Gen4Summary
    {
        get => _gen4Summary;
        private set => SetProperty(ref _gen4Summary, value);
    }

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
    /// Gets Bounce Manager status text.
    /// </summary>
    public string BounceStatus
    {
        get => _bounceStatus;
        private set => SetProperty(ref _bounceStatus, value);
    }

    /// <summary>
    /// Gets or sets the target folder for the Bounce Manager.
    /// </summary>
    public string BounceTargetPath
    {
        get => _bounceTargetPath;
        set => SetProperty(ref _bounceTargetPath, value);
    }

    /// <summary>
    /// Gets latest Bounce Manager scan timestamp.
    /// </summary>
    public string BounceScannedAt
    {
        get => _bounceScannedAt;
        private set => SetProperty(ref _bounceScannedAt, value);
    }

    /// <summary>
    /// Gets total analyzed audio size text.
    /// </summary>
    public string BounceTotalSize
    {
        get => _bounceTotalSize;
        private set => SetProperty(ref _bounceTotalSize, value);
    }

    /// <summary>
    /// Gets longest analyzed bounce duration.
    /// </summary>
    public string BounceLongestDuration
    {
        get => _bounceLongestDuration;
        private set => SetProperty(ref _bounceLongestDuration, value);
    }

    /// <summary>
    /// Gets generated bounce CSV path.
    /// </summary>
    public string BounceCsvPath
    {
        get => _bounceCsvPath;
        private set => SetProperty(ref _bounceCsvPath, value);
    }

    /// <summary>
    /// Gets generated bounce index path.
    /// </summary>
    public string BounceIndexPath
    {
        get => _bounceIndexPath;
        private set => SetProperty(ref _bounceIndexPath, value);
    }

    /// <summary>
    /// Gets renamed copy output folder.
    /// </summary>
    public string BounceRenamedCopyFolder
    {
        get => _bounceRenamedCopyFolder;
        private set => SetProperty(ref _bounceRenamedCopyFolder, value);
    }

    /// <summary>
    /// Gets the latest DLL feed package written by Bounce Manager.
    /// </summary>
    public string LastDllFeedPackagePath
    {
        get => _lastDllFeedPackagePath;
        private set => SetProperty(ref _lastDllFeedPackagePath, value);
    }

    /// <summary>
    /// Gets a value indicating whether the bounce analysis is running.
    /// </summary>
    public bool IsBounceRefreshRunning
    {
        get => _isBounceRefreshRunning;
        private set => SetProperty(ref _isBounceRefreshRunning, value);
    }

    /// <summary>
    /// Gets or sets selected analyzed bounce file.
    /// </summary>
    public BounceAudioFile? SelectedBounceFile
    {
        get => _selectedBounceFile;
        set
        {
            if (SetProperty(ref _selectedBounceFile, value))
            {
                OnPropertyChanged(nameof(BounceSelectedDetail));
            }
        }
    }

    /// <summary>
    /// Gets selected bounce file details.
    /// </summary>
    public string BounceSelectedDetail => SelectedBounceFile is null
        ? "Select a row to inspect content-derived naming and pattern stats."
        : $"Fingerprint {SelectedBounceFile.Analysis.ContentFingerprint}\n{SelectedBounceFile.FullPath}";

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
    /// Regenerates the Object Model Lab source snapshot from current in-memory objects.
    /// </summary>
    public void RefreshObjectModelLabInput()
    {
        SeedObjectModelLabInput();
        ObjectModelLabStatus = "Source snapshot refreshed.";
        AppendInfo("Object Model Lab source snapshot refreshed.");
    }

    /// <summary>
    /// Runs AI inference to derive COVEN Generation 4 nodes and relationships.
    /// </summary>
    /// <returns>A task representing the async operation.</returns>
    public async Task InferObjectModelGen4Async()
    {
        if (IsObjectModelInferenceRunning)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ObjectModelLabInput))
        {
            ObjectModelLabStatus = "Source snapshot is empty.";
            ObjectModelLabOutput = "Refresh source or paste a snapshot before inferring Gen4.";
            AppendWarning("Object Model Lab Gen4 inference blocked: source snapshot is empty.");
            return;
        }

        var modelName = string.IsNullOrWhiteSpace(ObjectModelLabModelName) ? "gpt-5-mini" : ObjectModelLabModelName.Trim();
        var outputExpectation = "Return strict JSON with shape: {\"generation\":4,\"nodes\":[...],\"relationships\":[...]} where relationships cover all known links.";
        var request = new AiRequest(
            CreateShortId("gen4"),
            new AiPrompt(ObjectModelLabSystemPrompt.Trim(), ObjectModelLabInput.Trim(), outputExpectation),
            PromptLabProviderName,
            modelName,
            DateTime.UtcNow);

        ObjectModelLabStatus = $"Inferring {request.Id}...";
        ObjectModelLabOutput = "Waiting for AI inference result...";
        IsObjectModelInferenceRunning = true;
        AppendInfo($"Object Model Lab Gen4 request created: {request.Id}.");

        try
        {
            var response = await _aiProviderClient.SendAsync(request, CancellationToken.None);
            if (!response.IsSuccess)
            {
                ObjectModelLabStatus = $"Failed {request.Id}";
                ObjectModelLabOutput = response.ErrorMessage ?? "Provider request failed.";
                AppendError($"Object Model Lab Gen4 inference failed for {request.Id}: {response.ErrorMessage}");
                return;
            }

            if (TryNormalizeGen4Response(response.RawText, out var normalizedJson, out var nodeCount, out var relationshipCount, out var generationValue, out var schemaError))
            {
                ObjectModelLabOutput = normalizedJson;
                Gen4Summary = $"Nodes inferred: {nodeCount}\nRelationships inferred: {relationshipCount}\nGeneration value: {generationValue}";
                ObjectModelLabStatus = $"Completed {request.Id} ({nodeCount} nodes, {relationshipCount} relationships)";
                AppendInfo($"Object Model Lab Gen4 inference completed with {nodeCount} nodes and {relationshipCount} relationships.");
            }
            else
            {
                ObjectModelLabOutput = response.RawText;
                Gen4Summary = "Nodes inferred: -\nRelationships inferred: -\nGeneration value: invalid";
                ObjectModelLabStatus = $"Completed {request.Id} (invalid Gen4 schema)";
                AppendWarning($"Object Model Lab Gen4 inference returned invalid schema: {schemaError}");
            }
        }
        finally
        {
            IsObjectModelInferenceRunning = false;
        }
    }

    /// <summary>
    /// Parses UML draft text and updates model metrics plus 3D preview state.
    /// </summary>
    public void AnalyzeUmlDraft()
    {
        var snapshot = _objectModelerEngine.Analyze(UmlDraftText);
        ApplyUmlDiagnostics(snapshot);

        if (!snapshot.IsValid)
        {
            UmlStatus = $"Parse failed: {snapshot.ErrorCount} errors, {snapshot.WarningCount} warnings. Prior valid graph preserved.";
            ApplyUmlPreviewState(hasErrors: true, _lastValidUmlGraph);
            AppendWarning($"Object Model Lab UML parse failed with {snapshot.ErrorCount} errors.");
            return;
        }

        ApplyValidUmlGraph(snapshot);
        UmlStatus = $"Parsed {UmlClassCount} classes and {UmlRelationshipCount} relationships; {UmlWarningCount} warnings.";
        AppendInfo($"Object Model Lab UML parsed: {UmlClassCount} classes, {UmlRelationshipCount} relationships, {UmlWarningCount} warnings.");
    }

    /// <summary>
    /// Resets the UML draft editor to a starter template and re-parses it.
    /// </summary>
    public void ResetUmlDraftTemplate()
    {
        UmlDraftText = "class ResourceProbeCore\nclass RamInvestigator\nclass OptimizationAdvisor\nResourceProbeCore -> RamInvestigator : emits\nRamInvestigator -> OptimizationAdvisor : feeds\nOptimizationAdvisor -> ResourceProbeCore : tunes";
        AnalyzeUmlDraft();
        AppendInfo("Object Model Lab UML draft reset to template.");
    }

    /// <summary>
    /// Normalizes the UML draft into stable sorted syntax.
    /// </summary>
    public void NormalizeUmlDraft()
    {
        var snapshot = _objectModelerEngine.Normalize(UmlDraftText);
        ApplyUmlDiagnostics(snapshot);
        if (!snapshot.IsValid)
        {
            UmlStatus = $"Normalize blocked: {snapshot.ErrorCount} errors. Prior valid graph preserved.";
            ApplyUmlPreviewState(hasErrors: true, _lastValidUmlGraph);
            AppendWarning("Object Model Lab UML normalize blocked by parser errors.");
            return;
        }

        UmlDraftText = snapshot.NormalizedText;
        ApplyValidUmlGraph(snapshot);
        UmlStatus = $"Normalized {UmlClassCount} classes and {UmlRelationshipCount} relationships.";
        AppendInfo("Object Model Lab UML draft normalized.");
    }

    /// <summary>
    /// Exports last valid UML graph JSON to a local file.
    /// </summary>
    public async Task ExportUmlGraphJsonAsync()
    {
        if (_lastValidUmlGraph is null)
        {
            AnalyzeUmlDraft();
        }

        if (_lastValidUmlGraph is null)
        {
            AppendWarning("Object Model Lab export blocked: no valid UML graph is available.");
            return;
        }

        await SafeWriteTextAsync(GetObjectModelLabGraphPath(), _objectModelerEngine.SerializeGraph(_lastValidUmlGraph), "UML graph exported");
    }

    /// <summary>
    /// Imports UML graph JSON from the local export file.
    /// </summary>
    public async Task ImportUmlGraphJsonAsync()
    {
        var path = GetObjectModelLabGraphPath();
        try
        {
            if (!File.Exists(path))
            {
                UmlStatus = "Import failed: graph JSON file was not found.";
                AppendWarning($"Object Model Lab import failed: {path} was not found.");
                return;
            }

            var json = await File.ReadAllTextAsync(path);
            if (!_objectModelerEngine.TryDeserializeGraph(json, out var graph, out var error) || graph is null)
            {
                UmlStatus = $"Import failed: {error}";
                AppendWarning($"Object Model Lab import failed: {error}");
                return;
            }

            UmlDraftText = _objectModelerEngine.Normalize(UmlGraphParser.Normalize(graph)).NormalizedText;
            AnalyzeUmlDraft();
            AppendInfo($"Object Model Lab imported UML graph JSON from {path}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            UmlStatus = $"Import failed: {ex.Message}";
            AppendError($"Object Model Lab import failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Saves Object Model Lab working state to a local JSON file.
    /// </summary>
    public async Task SaveObjectModelLabStateAsync()
    {
        var state = new ObjectModelLabState(
            UmlDraftText,
            _lastValidUmlGraph is null ? string.Empty : _objectModelerEngine.SerializeGraph(_lastValidUmlGraph),
            ObjectModelLabOutput,
            UmlDiagnostics.ToList());
        await SafeWriteTextAsync(GetObjectModelLabStatePath(), JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }), "Object Model Lab state saved");
    }

    /// <summary>
    /// Loads Object Model Lab working state from the local JSON file.
    /// </summary>
    public async Task LoadObjectModelLabStateAsync()
    {
        var path = GetObjectModelLabStatePath();
        try
        {
            if (!File.Exists(path))
            {
                ObjectModelLabStatus = "Load failed: no saved Object Model Lab state was found.";
                AppendWarning($"Object Model Lab state load failed: {path} was not found.");
                return;
            }

            var json = await File.ReadAllTextAsync(path);
            var state = JsonSerializer.Deserialize<ObjectModelLabState>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (state is null)
            {
                ObjectModelLabStatus = "Load failed: saved state was empty.";
                AppendWarning("Object Model Lab state load failed: saved state was empty.");
                return;
            }

            UmlDraftText = state.UmlDraftText ?? string.Empty;
            ObjectModelLabOutput = string.IsNullOrWhiteSpace(state.LastAiOutput)
                ? "No saved AI output."
                : state.LastAiOutput;
            AnalyzeUmlDraft();
            ObjectModelLabStatus = "Object Model Lab state loaded.";
            AppendInfo($"Object Model Lab state loaded from {path}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            ObjectModelLabStatus = $"Load failed: {ex.Message}";
            AppendError($"Object Model Lab state load failed: {ex.Message}");
        }
    }

    private void ApplyUmlDiagnostics(ObjectModelerSnapshot snapshot)
    {
        UmlDiagnostics.Clear();
        foreach (var diagnostic in snapshot.Diagnostics)
        {
            UmlDiagnostics.Add(diagnostic);
        }

        UmlErrorCount = snapshot.ErrorCount;
        UmlWarningCount = snapshot.WarningCount;
    }

    private void ApplyValidUmlGraph(ObjectModelerSnapshot snapshot)
    {
        var graph = snapshot.Graph;
        _lastValidUmlGraph = graph;
        UmlClassCount = graph.Classes.Count;
        UmlRelationshipCount = graph.Relationships.Count;
        UmlHasCycle = graph.HasCycle;
        UmlLastGraphJson = snapshot.GraphJson;

        var previewLines = graph.Relationships
            .Take(8)
            .Select(edge => string.IsNullOrWhiteSpace(edge.Label)
                ? $"- {edge.From} -> {edge.To}"
                : $"- {edge.From} -> {edge.To} ({edge.Label})")
            .ToList();

        UmlRelationshipSummary = previewLines.Count == 0
            ? "No relationships parsed. Use syntax: ClassA -> ClassB : label"
            : string.Join(Environment.NewLine, previewLines);

        UpdateUmlGraphCanvas(snapshot.Layout);
        ApplyUmlPreviewState(hasErrors: false, graph);
    }

    private void ApplyUmlPreviewState(bool hasErrors, UmlGraph? graph)
    {
        var classCount = graph?.Classes.Count ?? UmlClassCount;
        var relationshipCount = graph?.Relationships.Count ?? UmlRelationshipCount;
        var hasCycle = graph?.HasCycle ?? UmlHasCycle;

        UmlObjectScale = Math.Clamp(0.8 + (classCount * 0.12), 0.8, 2.6);
        UmlObjectRotationX = hasErrors ? 62 : hasCycle ? 48 : 24;
        UmlObjectRotationY = (relationshipCount * 29 + (hasErrors ? 17 : 0)) % 360;
        UmlObjectBrush = hasErrors ? "#A12D3D" : hasCycle ? "#B8872B" : "#2D8DA1";
        UmlObjectBackBrush = hasErrors ? "#7B1E2C" : hasCycle ? "#84621F" : "#246D7D";
    }

    private void UpdateUmlGraphCanvas(ObjectModelerGraphLayout layout)
    {
        const double canvasWidth = 310;
        const double canvasHeight = 225;
        const double nodeWidth = 92;
        const double nodeHeight = 38;

        UmlGraphNodes.Clear();
        UmlGraphEdges.Clear();

        foreach (var node in layout.Nodes)
        {
            var nodeCenterX = node.X * canvasWidth;
            var nodeCenterY = node.Y * canvasHeight;
            var x = Math.Clamp(nodeCenterX - (nodeWidth / 2), 6, canvasWidth - nodeWidth - 6);
            var y = Math.Clamp(nodeCenterY - (nodeHeight / 2), 6, canvasHeight - nodeHeight - 6);
            UmlGraphNodes.Add(new UmlGraphNodeView(node.Label, x, y));
        }

        foreach (var edge in layout.Edges)
        {
            UmlGraphEdges.Add(new UmlGraphEdgeView(
                edge.From,
                edge.To,
                edge.Label,
                edge.X1 * canvasWidth,
                edge.Y1 * canvasHeight,
                edge.X2 * canvasWidth,
                edge.Y2 * canvasHeight,
                edge.LabelX * canvasWidth,
                edge.LabelY * canvasHeight));
        }
    }

    private async Task SafeWriteTextAsync(string path, string content, string successMessage)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(path, content);
            ObjectModelLabStatus = $"{successMessage}: {path}";
            AppendInfo($"{successMessage}: {path}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ObjectModelLabStatus = $"{successMessage} failed: {ex.Message}";
            AppendError($"{successMessage} failed: {ex.Message}");
        }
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
    /// Refreshes Bounce Manager analysis data.
    /// </summary>
    /// <returns>A task representing the async operation.</returns>
    public async Task RefreshBounceManagerAsync()
    {
        if (IsBounceRefreshRunning)
        {
            return;
        }

        IsBounceRefreshRunning = true;
        BounceStatus = "Analyzing";
        AppendInfo($"Bounce Manager analysis started for {BounceTargetPath}.");

        try
        {
            var report = await Task.Run(() => new BounceTargetScanner().Scan(BounceTargetPath));

            BounceAudioFiles.Clear();
            foreach (var file in report.AudioFiles)
            {
                BounceAudioFiles.Add(file);
            }

            SelectedBounceFile = BounceAudioFiles.FirstOrDefault();
            BounceScannedAt = report.ScannedAtUtc.ToLocalTime().ToString("g");
            BounceTotalSize = FormatBytes((ulong)Math.Max(0, report.TotalBytes));
            BounceLongestDuration = FormatDuration(report.LongestDuration);
            BounceIndexPath = Path.Combine(report.TargetPath, "bounce-index.json");
            BounceCsvPath = Path.Combine(report.TargetPath, "bounce-analysis.csv");
            BounceRenamedCopyFolder = Path.Combine(report.TargetPath, "mbpers-audio-analyst-renamed");

            BounceStatus = report.Warnings.Count == 0 ? "Ready" : "Warning";

            foreach (var warning in report.Warnings)
            {
                AppendWarning(warning);
            }

            AppendInfo($"Bounce Manager loaded {BounceAudioFiles.Count} WAV files.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            BounceStatus = "Faulted";
            AppendError($"Bounce Manager analysis failed: {ex.Message}");
        }
        finally
        {
            IsBounceRefreshRunning = false;
        }
    }

    /// <summary>
    /// Writes a package that hands selected bounce tracks to a new DLL build workflow.
    /// </summary>
    /// <param name="tracks">Selected bounce tracks.</param>
    /// <returns>Path to the feed package.</returns>
    public async Task<string?> FeedBounceTracksToNewDllAsync(IReadOnlyList<BounceAudioFile> tracks)
    {
        return await WriteDllFeedPackageAsync("new-dll", tracks);
    }

    /// <summary>
    /// Writes a package that hands selected bounce tracks to an existing DLL workflow.
    /// </summary>
    /// <param name="tracks">Selected bounce tracks.</param>
    /// <returns>Path to the feed package.</returns>
    public async Task<string?> FeedBounceTracksToExistingDllAsync(IReadOnlyList<BounceAudioFile> tracks)
    {
        return await WriteDllFeedPackageAsync("existing-dll", tracks);
    }

    private async Task<string?> WriteDllFeedPackageAsync(string feedMode, IReadOnlyList<BounceAudioFile> tracks)
    {
        if (tracks.Count == 0)
        {
            AppendWarning("Bounce Manager DLL feed blocked: no tracks selected.");
            return null;
        }

        var packageFolder = Path.Combine(BounceTargetPath, "dll-feed-packages");
        Directory.CreateDirectory(packageFolder);
        var packagePath = Path.Combine(packageFolder, $"mbpers-{feedMode}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
        var package = new
        {
            FeedMode = feedMode,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourceTarget = BounceTargetPath,
            TrackCount = tracks.Count,
            Tracks = tracks.Select(track => new
            {
                track.Id,
                track.Role,
                track.FileName,
                track.FullPath,
                track.AnalystFileName,
                track.Analysis.LoudnessBand,
                track.Analysis.BrightnessBand,
                track.Analysis.DynamicsBand,
                track.Analysis.RmsDb,
                track.Analysis.Peak,
                track.Analysis.ContentFingerprint,
            }).ToList(),
        };

        await File.WriteAllTextAsync(packagePath, JsonSerializer.Serialize(package, new JsonSerializerOptions { WriteIndented = true }));
        LastDllFeedPackagePath = packagePath;
        AppendInfo($"Bounce Manager wrote {feedMode} feed package with {tracks.Count} tracks: {packagePath}");
        return packagePath;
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
            : IsObjectModelLabSelected
            ? "AI-assisted model analysis that derives COVEN Generation 4 nodes and complete relationship maps from current object snapshots."
            : IsResourceInvestigatorSelected
            ? "Local system probe for inspecting RAM now, with CPU, disk, GPU, and process views ready to grow here."
            : IsBounceManagerSelected
            ? "MBPERS++ audio analyst console for WAV pattern cataloging, CSV output, and content-derived renamed copies."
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
            : IsObjectModelLabSelected
            ? "Loaded Object Model Lab Gen4 inference module."
            : IsResourceInvestigatorSelected
            ? "Loaded Resource Investigator module."
            : IsBounceManagerSelected
            ? "Loaded Bounce Manager analyst console."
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

    private void SeedObjectModelLabInput()
    {
        var snapshot = new
        {
            generatedAtUtc = DateTimeOffset.UtcNow,
            sourceGeneration = (int)CovenGeneration.Third,
            sourceDevices = PluginRackDevices.Select(device => new
            {
                id = device.Id,
                displayName = device.DisplayName,
                category = device.Category,
                routeKey = device.RouteKey,
                routeKind = device.RouteKind,
                state = device.State.ToString(),
                upstream = SplitTrace(device.UpstreamTrace),
                downstream = SplitTrace(device.DownstreamTrace),
            }).ToList(),
            guidance = new
            {
                targetGeneration = (int)CovenGeneration.Fourth,
                expectation = "Infer 4th-generation orchestration nodes and include all explicit relationships among source and inferred nodes.",
            },
        };

        ObjectModelLabInput = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true });
    }

    private static IReadOnlyList<string> SplitTrace(string trace)
    {
        if (string.IsNullOrWhiteSpace(trace) || trace.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        return trace
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(token => !token.Equals("none", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static bool TryNormalizeGen4Response(
        string rawText,
        out string normalizedJson,
        out int nodeCount,
        out int relationshipCount,
        out int generationValue,
        out string schemaError)
    {
        normalizedJson = rawText;
        nodeCount = 0;
        relationshipCount = 0;
        generationValue = 0;
        schemaError = string.Empty;

        var candidateJson = TryExtractJsonObject(rawText);
        if (candidateJson is null)
        {
            schemaError = "No JSON object was found in the response.";
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(candidateJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                schemaError = "Root JSON value must be an object.";
                return false;
            }

            if (!document.RootElement.TryGetProperty("generation", out var generationElement) || !generationElement.TryGetInt32(out generationValue))
            {
                schemaError = "Required integer property 'generation' is missing.";
                return false;
            }

            if (generationValue != (int)CovenGeneration.Fourth)
            {
                schemaError = "Property 'generation' must equal 4.";
                return false;
            }

            if (document.RootElement.TryGetProperty("nodes", out var nodesElement) && nodesElement.ValueKind == JsonValueKind.Array)
            {
                nodeCount = nodesElement.GetArrayLength();
            }
            else
            {
                schemaError = "Required array property 'nodes' is missing.";
                return false;
            }

            if (document.RootElement.TryGetProperty("relationships", out var relationshipsElement) && relationshipsElement.ValueKind == JsonValueKind.Array)
            {
                relationshipCount = relationshipsElement.GetArrayLength();
            }
            else
            {
                schemaError = "Required array property 'relationships' is missing.";
                return false;
            }

            if (!AllArrayItemsAreObjects(nodesElement))
            {
                schemaError = "Every node entry must be an object.";
                return false;
            }

            if (!AllArrayItemsAreObjects(relationshipsElement))
            {
                schemaError = "Every relationship entry must be an object.";
                return false;
            }

            normalizedJson = JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true });
            return true;
        }
        catch (JsonException ex)
        {
            schemaError = ex.Message;
            return false;
        }
    }

    private static bool AllArrayItemsAreObjects(JsonElement arrayElement)
    {
        foreach (var item in arrayElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                return false;
            }
        }

        return true;
    }

    private static string? TryExtractJsonObject(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return null;
        }

        var fencedStart = rawText.IndexOf("```json", StringComparison.OrdinalIgnoreCase);
        if (fencedStart >= 0)
        {
            var start = rawText.IndexOf('{', fencedStart);
            var endFence = rawText.IndexOf("```", fencedStart + 7, StringComparison.OrdinalIgnoreCase);
            if (start >= 0 && endFence > start)
            {
                return rawText[start..endFence].Trim();
            }
        }

        var firstBrace = rawText.IndexOf('{');
        var lastBrace = rawText.LastIndexOf('}');
        if (firstBrace < 0 || lastBrace <= firstBrace)
        {
            return null;
        }

        return rawText[firstBrace..(lastBrace + 1)].Trim();
    }

    private static string GetObjectModelLabStatePath()
    {
        return Path.Combine(GetObjectModelLabDataFolder(), "object-model-lab-state.json");
    }

    private static string GetObjectModelLabGraphPath()
    {
        return Path.Combine(GetObjectModelLabDataFolder(), "uml-graph.json");
    }

    private static string GetObjectModelLabDataFolder()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MouthbreatherStudio",
            "ObjectModelLab");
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

    private static string FormatDuration(TimeSpan duration)
    {
        return duration.TotalHours >= 1
            ? duration.ToString(@"h\:mm\:ss")
            : duration.ToString(@"m\:ss");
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

    private sealed record ObjectModelLabState(
        string UmlDraftText,
        string LastParsedGraphJson,
        string LastAiOutput,
        List<UmlDiagnostic> LastDiagnostics);
}

/// <summary>
/// WPF projection of a UML graph node.
/// </summary>
public sealed class UmlGraphNodeView
{
    public UmlGraphNodeView(string name, double x, double y)
    {
        Name = name;
        X = x;
        Y = y;
    }

    public string Name { get; }

    public double X { get; }

    public double Y { get; }
}

/// <summary>
/// WPF projection of a directed UML graph edge.
/// </summary>
public sealed class UmlGraphEdgeView
{
    public UmlGraphEdgeView(string from, string to, string label, double x1, double y1, double x2, double y2, double labelX, double labelY)
    {
        From = from;
        To = to;
        Label = label;
        X1 = x1;
        Y1 = y1;
        X2 = x2;
        Y2 = y2;
        LabelX = labelX;
        LabelY = labelY;
    }

    public string From { get; }

    public string To { get; }

    public string Label { get; }

    public double X1 { get; }

    public double Y1 { get; }

    public double X2 { get; }

    public double Y2 { get; }

    public double LabelX { get; }

    public double LabelY { get; }
}
