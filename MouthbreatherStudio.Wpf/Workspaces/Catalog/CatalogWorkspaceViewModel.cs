using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace MouthbreatherStudio.Wpf.Workspaces.Catalog;

public sealed class CatalogWorkspaceViewModel : NotifyBase
{
    private readonly DemoCatalogService catalogService = new();
    private readonly DemoCatalogValidationService validationService = new();
    private readonly DemoModuleExecutionService executionService = new();
    private readonly DemoOmlNavigationService omlNavigationService;
    private readonly List<CatalogTreeRowViewModel> allRows = [];
    private CatalogTreeRowViewModel? selectedRow;
    private string searchText = string.Empty;
    private DateTimeOffset? lastValidatedAt;
    private CatalogBottomTab selectedBottomTab;
    private bool isBottomPanelExpanded = true;

    public CatalogWorkspaceViewModel()
    {
        omlNavigationService = new DemoOmlNavigationService(AddInfo);
        RefreshCommand = new RelayCommand(_ => Load());
        ValidateCommand = new RelayCommand(_ => Validate());
        ExpandAllCommand = new RelayCommand(_ => SetExpanded(true));
        CollapseAllCommand = new RelayCommand(_ => SetExpanded(false));
        ClearSearchCommand = new RelayCommand(_ => SearchText = string.Empty);
        RunModuleCommand = new RelayCommand(_ => RunSelectedModule(), _ => SelectedItem is ModuleCatalogItem);
        AddToOmlCommand = new RelayCommand(_ => AddSelectedToOml(), _ => SelectedItem is not null);
        FocusInOmlCommand = new RelayCommand(_ => FocusSelectedInOml(), _ => SelectedItem is not null);
        CopyIdCommand = new RelayCommand(_ => System.Windows.Clipboard.SetText(SelectedItem?.Id ?? string.Empty), _ => SelectedItem is not null);

        Load();
    }

    public ObservableCollection<CatalogTreeRowViewModel> VisibleRows { get; } = [];
    public ObservableCollection<ActivityEntry> ActivityEntries { get; } = [];
    public ObservableCollection<ValidationEntry> ValidationEntries { get; } = [];
    public ObservableCollection<InspectorField> InspectorFields { get; } = [];
    public ObservableCollection<InspectorField> InspectorParameters { get; } = [];
    public ObservableCollection<InspectorField> InspectorProvenance { get; } = [];
    public ObservableCollection<RunLogEntry> SelectedRunLog { get; } = [];

    public ICommand RefreshCommand { get; }
    public ICommand ValidateCommand { get; }
    public ICommand ExpandAllCommand { get; }
    public ICommand CollapseAllCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand RunModuleCommand { get; }
    public ICommand AddToOmlCommand { get; }
    public ICommand FocusInOmlCommand { get; }
    public ICommand CopyIdCommand { get; }

    public CatalogTreeRowViewModel? SelectedRow
    {
        get => selectedRow;
        set
        {
            if (SetProperty(ref selectedRow, value))
            {
                UpdateInspector();
                OnPropertyChanged(nameof(SelectedItem));
                OnPropertyChanged(nameof(SelectedSummary));
                RaiseCommandStates();
            }
        }
    }

    public CatalogItem? SelectedItem => SelectedRow?.Item;

    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value))
            {
                RebuildVisibleRows();
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public CatalogBottomTab SelectedBottomTab
    {
        get => selectedBottomTab;
        set => SetProperty(ref selectedBottomTab, value);
    }

    public bool IsBottomPanelExpanded
    {
        get => isBottomPanelExpanded;
        set => SetProperty(ref isBottomPanelExpanded, value);
    }

    public string StatusText
    {
        get
        {
            var selected = SelectedRow is null ? "0 selected" : "1 selected";
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                return $"{VisibleRows.Count} items ({selected})";
            }

            return $"{VisibleRows.Count} visible of {allRows.Count} items ({selected})";
        }
    }

    public string ValidationStatusText => lastValidatedAt is null
        ? "Last validated: never"
        : $"Last validated: {lastValidatedAt:yyyy-MM-dd HH:mm}  OK";

    public string SelectedSummary => SelectedItem is null
        ? "No selection"
        : $"{SelectedItem.Kind} / {SelectedItem.State} / OML {SelectedItem.OmlState}";

    public void ToggleRow(CatalogTreeRowViewModel row)
    {
        if (!row.HasChildren)
        {
            return;
        }

        row.IsExpanded = !row.IsExpanded;
        RebuildVisibleRows();
    }

    public void Load()
    {
        var root = catalogService.LoadSeedCatalog();
        allRows.Clear();
        BuildRows(root, 0, null);
        RebuildVisibleRows();
        SelectedRow = VisibleRows.FirstOrDefault(row => row.Item.Id == "AUD-0137") ?? VisibleRows.FirstOrDefault();
        AddInfo("Catalog", "Loaded Night Drive catalog seed with files, DLL modules, runs, outputs, automation, and OML relationships.");
    }

    private void BuildRows(CatalogItem item, int depth, CatalogTreeRowViewModel? parent)
    {
        var row = new CatalogTreeRowViewModel(item, depth, parent)
        {
            IsExpanded = depth < 2
        };
        parent?.Children.Add(row);
        allRows.Add(row);

        foreach (var child in item.Children)
        {
            BuildRows(child, depth + 1, row);
        }
    }

    private void RebuildVisibleRows()
    {
        VisibleRows.Clear();

        foreach (var row in allRows.Where(row => row.Parent is null))
        {
            AddVisibleRow(row);
        }

        OnPropertyChanged(nameof(StatusText));
    }

    private bool AddVisibleRow(CatalogTreeRowViewModel row)
    {
        var searching = !string.IsNullOrWhiteSpace(SearchText);
        var selfMatches = !searching || row.Matches(SearchText);
        var descendantMatches = false;

        foreach (var child in row.Children)
        {
            descendantMatches |= AddVisibleRowPreview(child);
        }

        var include = selfMatches || descendantMatches;
        if (!include)
        {
            return false;
        }

        VisibleRows.Add(row);
        if (searching || row.IsExpanded)
        {
            foreach (var child in row.Children)
            {
                AddVisibleRow(child);
            }
        }

        return true;
    }

    private bool AddVisibleRowPreview(CatalogTreeRowViewModel row)
    {
        return row.Matches(SearchText) || row.Children.Any(AddVisibleRowPreview);
    }

    private void Validate()
    {
        ValidationEntries.Clear();
        foreach (var entry in validationService.Validate(allRows.Select(row => row.Item)))
        {
            ValidationEntries.Add(entry);
        }

        lastValidatedAt = DateTimeOffset.Now;
        SelectedBottomTab = CatalogBottomTab.Validation;
        AddInfo("Validation", $"Validated {allRows.Count} catalog records. {ValidationEntries.Count} notices.");
        OnPropertyChanged(nameof(ValidationStatusText));
    }

    private void RunSelectedModule()
    {
        if (SelectedItem is not ModuleCatalogItem module)
        {
            return;
        }

        var source = allRows.Select(row => row.Item).OfType<AudioFileCatalogItem>().First(item => item.Id == "AUD-0137");
        var outputsFolder = allRows.Select(row => row.Item).First(item => item.Id == "OUTF-0001");
        var run = executionService.Execute(module, source);
        outputsFolder.Children.Add(run.Output);

        var runsFolder = allRows.Select(row => row.Item).First(item => item.Id == "RUNF-0001");
        runsFolder.Children.Add(run.Run);
        allRows.Clear();
        BuildRows(allRows.Count == 0 ? catalogService.Root! : catalogService.Root!, 0, null);
        RebuildVisibleRows();
        SelectedRow = allRows.FirstOrDefault(row => row.Item.Id == run.Run.Id);
        SelectedBottomTab = CatalogBottomTab.Activity;
        AddInfo("Run Engine", $"{run.Run.Id} completed. Created {run.Output.Name}.");
    }

    private void AddSelectedToOml()
    {
        if (SelectedItem is null)
        {
            return;
        }

        omlNavigationService.AddToOml(SelectedItem);
        SelectedItem.OmlState = OmlMembershipState.Linked;
        SelectedRow?.Refresh();
        UpdateInspector();
    }

    private void FocusSelectedInOml()
    {
        if (SelectedItem is not null)
        {
            omlNavigationService.FocusInOml(SelectedItem);
        }
    }

    private void SetExpanded(bool expanded)
    {
        foreach (var row in allRows.Where(row => row.HasChildren))
        {
            row.IsExpanded = expanded;
        }

        RebuildVisibleRows();
    }

    private void UpdateInspector()
    {
        InspectorFields.Clear();
        InspectorParameters.Clear();
        InspectorProvenance.Clear();
        SelectedRunLog.Clear();

        if (SelectedItem is null)
        {
            return;
        }

        AddField("Name", SelectedItem.Name);
        AddField("ID", SelectedItem.Id);
        AddField("Type", SelectedItem.Kind.ToString());
        AddField("State", SelectedItem.State.ToString());
        AddField("OML", SelectedItem.OmlState.ToString());
        AddField("Owner", SelectedItem.SourceOrOwner ?? "-");
        AddField("Path", SelectedItem.Path ?? "-");
        AddField("Modified", SelectedItem.ModifiedAt.ToString("yyyy-MM-dd HH:mm"));

        switch (SelectedItem)
        {
            case AudioFileCatalogItem audio:
                AddField("Role", audio.Role);
                AddField("Format", audio.Format);
                AddField("Duration", audio.Metadata.Duration.ToString(@"hh\:mm\:ss\.fff"));
                AddField("Sample Rate", $"{audio.Metadata.SampleRate:N0} Hz");
                AddField("Bit Depth", $"{audio.Metadata.BitDepth}-bit");
                AddField("Channels", $"{audio.Metadata.ChannelCount} / {audio.Metadata.ChannelLayout}");
                AddField("BPM", audio.Metadata.TempoBpm?.ToString() ?? "-");
                AddField("Key", audio.Metadata.MusicalKey ?? "-");
                AddField("Loudness", $"{audio.Metadata.IntegratedLufs:0.0} LUFS");
                AddField("Peak", $"{audio.Metadata.PeakDbtp:0.0} dBTP");
                break;
            case ModuleCatalogItem module:
                AddField("Display Name", module.DisplayName);
                AddField("Version", module.Version);
                AddField("Contract", module.Contract);
                AddField("Platform", module.Platform);
                AddField("Runtime", module.Runtime);
                AddField("Accepts", string.Join(", ", module.Capabilities.AcceptedInputTypes));
                AddField("Produces", string.Join(", ", module.Capabilities.ProducedOutputTypes));
                AddField("Batch", module.Capabilities.SupportsBatch ? "Yes" : "No");
                AddField("Automation Ready", module.Capabilities.SupportsAutomation ? "Yes" : "No");
                AddField("OML Compatible", module.Capabilities.SupportsOml ? "Yes" : "No");
                foreach (var parameter in module.Parameters)
                {
                    InspectorParameters.Add(new InspectorField(parameter.DisplayName, DescribeParameter(parameter)));
                }
                break;
            case ModuleRunCatalogItem run:
                AddField("Module", run.ModuleName);
                AddField("Started", run.StartedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                AddField("Finished", run.FinishedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "-");
                AddField("Triggered By", run.TriggeredBy);
                AddField("Inputs", string.Join(", ", run.Inputs.Select(input => input.Name)));
                AddField("Outputs", string.Join(", ", run.Outputs.Select(output => output.Name)));
                foreach (var parameter in run.Parameters)
                {
                    InspectorParameters.Add(new InspectorField(parameter.DisplayName, $"{parameter.Value} {parameter.Unit}".Trim()));
                }
                foreach (var log in run.LogEntries)
                {
                    SelectedRunLog.Add(log);
                }
                break;
            case OutputCatalogItem output:
                AddProvenance("Source", output.Provenance.SourceItemName);
                AddProvenance("Module", output.Provenance.ModuleName);
                AddProvenance("Run", output.Provenance.RunId);
                AddProvenance("Created", output.Provenance.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                AddProvenance("Created By", output.Provenance.CreatedBy);
                break;
            case AutomationCatalogItem automation:
                foreach (var value in automation.Values)
                {
                    InspectorParameters.Add(new InspectorField(value.DisplayName, $"{value.Value} {value.Unit}".Trim()));
                }
                break;
            case RelationshipCatalogItem relationship:
                AddField("Source", relationship.SourceItemId);
                AddField("Predicate", relationship.Predicate);
                AddField("Target", relationship.TargetItemId);
                AddField("Confidence", $"{relationship.Confidence:P0}");
                AddField("Origin", relationship.OriginatingRunId ?? "-");
                break;
        }

        OnPropertyChanged(nameof(SelectedSummary));
    }

    private static string DescribeParameter(ModuleParameterDefinition parameter)
    {
        return parameter switch
        {
            NumericParameterDefinition numeric => $"{numeric.Minimum:0.##}-{numeric.Maximum:0.##} {numeric.Unit} / default {numeric.DefaultValue:0.##}".Trim(),
            EnumParameterDefinition choice => $"{string.Join(", ", choice.Values)} / default {choice.DefaultValue}",
            BooleanParameterDefinition flag => $"Boolean / default {flag.DefaultValue}",
            TextParameterDefinition text => $"Text / default {text.DefaultValue}",
            _ => parameter.Description ?? parameter.Key
        };
    }

    private void AddField(string name, string value) => InspectorFields.Add(new InspectorField(name, value));
    private void AddProvenance(string name, string? value) => InspectorProvenance.Add(new InspectorField(name, value ?? "-"));
    private void AddInfo(string source, string message) => ActivityEntries.Insert(0, new ActivityEntry(DateTimeOffset.Now, "INFO", source, message));

    private void RaiseCommandStates()
    {
        foreach (var command in new[] { RunModuleCommand, AddToOmlCommand, FocusInOmlCommand, CopyIdCommand }.OfType<RelayCommand>())
        {
            command.RaiseCanExecuteChanged();
        }
    }
}

public sealed class CatalogTreeRowViewModel : NotifyBase
{
    private bool isExpanded;

    public CatalogTreeRowViewModel(CatalogItem item, int depth, CatalogTreeRowViewModel? parent)
    {
        Item = item;
        Depth = depth;
        Parent = parent;
    }

    public CatalogItem Item { get; }
    public int Depth { get; }
    public CatalogTreeRowViewModel? Parent { get; }
    public ObservableCollection<CatalogTreeRowViewModel> Children { get; } = [];
    public bool HasChildren => Children.Count > 0;

    public bool IsExpanded
    {
        get => isExpanded;
        set => SetProperty(ref isExpanded, value);
    }

    public string Chevron => HasChildren ? IsExpanded ? "v" : ">" : "";
    public string Name => Item.Name;
    public string Type => Item.Kind.ToString();
    public string State => Item.State.ToString();
    public string SourceOrOwner => Item.SourceOrOwner ?? "";
    public string Modified => Item.ModifiedAt.ToString("yyyy-MM-dd HH:mm");
    public string Oml => Item.OmlState.ToString();
    public string Id => Item.Id;
    public string Icon => Item.Kind switch
    {
        CatalogItemKind.Project => "PRJ",
        CatalogItemKind.Folder => "DIR",
        CatalogItemKind.AudioFile => "WAV",
        CatalogItemKind.JsonFile => "JSON",
        CatalogItemKind.Module => "DLL",
        CatalogItemKind.ModuleRun => "RUN",
        CatalogItemKind.Output => "OUT",
        CatalogItemKind.Automation => "AUTO",
        CatalogItemKind.Relationship => "REL",
        _ => "OBJ"
    };

    public string Accent => Item.Kind switch
    {
        CatalogItemKind.Module => "#E3A322",
        CatalogItemKind.ModuleRun => "#4CA4F5",
        CatalogItemKind.Output => "#68C96B",
        CatalogItemKind.Relationship => "#EDF2F4",
        CatalogItemKind.Automation => "#B890F5",
        _ => "#28D7E7"
    };

    public string Tooltip => $"{Item.Name}\n{Item.Kind} / {Item.State}\nID: {Item.Id}\nOML: {Item.OmlState}\n{Item.Description}";

    public bool Matches(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var haystack = $"{Item.Name} {Item.Id} {Item.Kind} {Item.State} {Item.SourceOrOwner} {Item.Path} {Item.Description} {Item.OmlState}";
        return haystack.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    public void Refresh()
    {
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(Oml));
        OnPropertyChanged(nameof(Tooltip));
    }
}

public sealed record InspectorField(string Name, string Value);

public sealed class DemoCatalogService
{
    public ProjectCatalogItem? Root { get; private set; }

    public ProjectCatalogItem LoadSeedCatalog()
    {
        var now = DateTimeOffset.Now;
        var root = new ProjectCatalogItem
        {
            Id = "PRJ-0001",
            Name = "Night Drive",
            Kind = CatalogItemKind.Project,
            State = CatalogItemState.Ready,
            SourceOrOwner = "Studio++",
            Description = "Active Studio++ project catalog.",
            CreatedAt = now.AddDays(-12),
            ModifiedAt = now,
            OmlState = OmlMembershipState.Visible
        };

        var files = Folder("FDR-0001", "Files", now);
        var sourceAudio = Folder("FDR-0101", "Source Audio", now);
        sourceAudio.Children.Add(new AudioFileCatalogItem
        {
            Id = "AUD-0137",
            Name = "Analog Rain Guitar.wav",
            Kind = CatalogItemKind.AudioFile,
            State = CatalogItemState.Ready,
            SourceOrOwner = "Files / Source Audio",
            Path = @"D:\Studio++\Projects\Night Drive\Audio\Analog Rain Guitar.wav",
            Description = "Primary guitar stem prepared for module processing.",
            CreatedAt = now.AddDays(-2),
            ModifiedAt = now.AddMinutes(-51),
            OmlState = OmlMembershipState.Linked,
            SizeBytes = 14_400_000,
            Metadata = new AudioMetadata
            {
                Duration = TimeSpan.FromMilliseconds(24173),
                SampleRate = 48000,
                BitDepth = 24,
                ChannelCount = 2,
                ChannelLayout = "Stereo",
                TempoBpm = 96,
                MusicalKey = "G minor",
                IntegratedLufs = -18.3,
                PeakDbtp = -1.2
            }
        });
        sourceAudio.Children.Add(new AudioFileCatalogItem
        {
            Id = "AUD-0138",
            Name = "Verse 2.wav",
            Kind = CatalogItemKind.AudioFile,
            State = CatalogItemState.Missing,
            SourceOrOwner = "Files / Source Audio",
            Path = @"D:\Studio++\Projects\Night Drive\Audio\Verse 2.wav",
            Description = "Catalog record exists, but the file has not been located.",
            CreatedAt = now.AddDays(-2),
            ModifiedAt = now.AddMinutes(-45),
            OmlState = OmlMembershipState.Unmapped,
            Metadata = new AudioMetadata { Duration = TimeSpan.FromSeconds(32), SampleRate = 48000, BitDepth = 24, ChannelCount = 2, ChannelLayout = "Stereo" }
        });

        var reports = Folder("FDR-0102", "Reports", now);
        reports.Children.Add(new JsonFileCatalogItem
        {
            Id = "REP-0019",
            Name = "mix-report.json",
            Kind = CatalogItemKind.JsonFile,
            State = CatalogItemState.Ready,
            SourceOrOwner = "Analysis",
            Path = @"D:\Studio++\Projects\Night Drive\Reports\mix-report.json",
            Description = "Analysis report with loudness and render metadata.",
            CreatedAt = now.AddHours(-3),
            ModifiedAt = now.AddHours(-3),
            OmlState = OmlMembershipState.None
        });
        files.Children.Add(sourceAudio);
        files.Children.Add(reports);

        var modules = Folder("MODF-0001", "Modules", now);
        var reverb = new ModuleCatalogItem
        {
            Id = "MOD-0101",
            Name = "Basic Reverb.dll",
            DisplayName = "Basic Reverb",
            Kind = CatalogItemKind.Module,
            State = CatalogItemState.Loaded,
            SourceOrOwner = "Workbench.BasicModules",
            Path = @".\Workbench.BasicModules\bin\Debug\net10.0\Workbench.BasicModules.dll",
            Description = "Automation-ready file module that renders a processed WAV and report.",
            CreatedAt = now.AddDays(-1),
            ModifiedAt = now.AddMinutes(-30),
            OmlState = OmlMembershipState.Linked,
            Capabilities = new ModuleCapabilities
            {
                AcceptedInputTypes = ["AudioFile"],
                ProducedOutputTypes = ["AudioFile", "JsonReport"],
                SupportsBatch = true,
                SupportsAutomation = true,
                SupportsOml = true,
                InputChannelCount = 2,
                OutputChannelCount = 2
            }
        };
        reverb.Parameters.Add(new NumericParameterDefinition { Key = "mix", DisplayName = "Mix", Minimum = 0, Maximum = 1, DefaultValue = 0.35, IsAutomatable = true });
        reverb.Parameters.Add(new NumericParameterDefinition { Key = "roomSize", DisplayName = "Room Size", Minimum = 0, Maximum = 1, DefaultValue = 0.70, IsAutomatable = true });
        reverb.Parameters.Add(new NumericParameterDefinition { Key = "decaySeconds", DisplayName = "Decay Seconds", Unit = "s", Minimum = 0.10, Maximum = 20, DefaultValue = 2.40, IsAutomatable = true });
        reverb.Parameters.Add(new NumericParameterDefinition { Key = "preDelayMs", DisplayName = "Pre-Delay", Unit = "ms", Minimum = 0, Maximum = 500, DefaultValue = 20, IsAutomatable = true });
        reverb.Parameters.Add(new EnumParameterDefinition { Key = "quality", DisplayName = "Quality", Values = ["Draft", "Normal", "High"], DefaultValue = "High" });
        modules.Children.Add(reverb);
        modules.Children.Add(new ModuleCatalogItem
        {
            Id = "MOD-0102",
            Name = "Stem Analyzer.dll",
            DisplayName = "Stem Analyzer",
            Kind = CatalogItemKind.Module,
            State = CatalogItemState.Disabled,
            SourceOrOwner = "External Modules",
            Description = "Planned analysis DLL for tempo, key, and stem diagnostics.",
            CreatedAt = now.AddDays(-1),
            ModifiedAt = now.AddDays(-1),
            OmlState = OmlMembershipState.Unmapped,
            Capabilities = new ModuleCapabilities { AcceptedInputTypes = ["AudioFile"], ProducedOutputTypes = ["JsonReport"], SupportsAutomation = false, SupportsOml = true }
        });

        var run = BuildRun("RUN-0182", reverb, now.AddMinutes(-40), "OUT-0245", "Analog Rain Guitar.reverb.wav");
        var runs = Folder("RUNF-0001", "Runs", now);
        runs.Children.Add(run);

        var outputs = Folder("OUTF-0001", "Outputs", now);
        outputs.Children.Add(BuildOutput("OUT-0245", "Analog Rain Guitar.reverb.wav", run, now.AddMinutes(-39)));

        var automation = Folder("AUTF-0001", "Automation", now);
        var warmRoom = new AutomationCatalogItem
        {
            Id = "AUT-0033",
            Name = "Warm Room",
            Kind = CatalogItemKind.Automation,
            State = CatalogItemState.Ready,
            SourceOrOwner = "Basic Reverb",
            Description = "Reusable automation parameter set.",
            CreatedAt = now.AddHours(-2),
            ModifiedAt = now.AddHours(-2),
            OmlState = OmlMembershipState.None
        };
        warmRoom.Values.Add(new ModuleParameterValue("mix", "Mix", "35", "%"));
        warmRoom.Values.Add(new ModuleParameterValue("roomSize", "Room Size", "0.70"));
        warmRoom.Values.Add(new ModuleParameterValue("decaySeconds", "Decay Seconds", "2.40", "s"));
        warmRoom.Values.Add(new ModuleParameterValue("preDelayMs", "Pre-Delay", "20", "ms"));
        warmRoom.Values.Add(new ModuleParameterValue("quality", "Quality", "High"));
        automation.Children.Add(warmRoom);

        var relationships = Folder("RELF-0001", "Relationships", now);
        relationships.Children.Add(new RelationshipCatalogItem
        {
            Id = "REL-0024",
            Name = "Analog Rain Guitar.wav ProcessedBy Basic Reverb.dll",
            Kind = CatalogItemKind.Relationship,
            State = CatalogItemState.Ready,
            SourceOrOwner = "RUN-0182",
            Description = "Accepted processing relationship created from module run.",
            CreatedAt = now.AddMinutes(-39),
            ModifiedAt = now.AddMinutes(-39),
            OmlState = OmlMembershipState.Validated,
            SourceItemId = "AUD-0137",
            Predicate = "ProcessedBy",
            TargetItemId = "MOD-0101",
            Confidence = 1.0,
            OriginatingRunId = "RUN-0182"
        });

        root.Children.Add(files);
        root.Children.Add(modules);
        root.Children.Add(runs);
        root.Children.Add(outputs);
        root.Children.Add(automation);
        root.Children.Add(relationships);
        Root = root;
        return root;
    }

    public static ModuleRunCatalogItem BuildRun(string runId, ModuleCatalogItem module, DateTimeOffset startedAt, string outputId, string outputName)
    {
        var run = new ModuleRunCatalogItem
        {
            Id = runId,
            Name = runId,
            Kind = CatalogItemKind.ModuleRun,
            State = CatalogItemState.Completed,
            ModuleId = module.Id,
            ModuleName = $"{module.DisplayName} {module.Version}",
            StartedAt = startedAt,
            FinishedAt = startedAt.AddSeconds(3.824),
            SourceOrOwner = module.DisplayName,
            Description = "Completed Basic Reverb render.",
            CreatedAt = startedAt,
            ModifiedAt = startedAt.AddSeconds(3.824),
            OmlState = OmlMembershipState.Validated
        };
        run.Inputs.Add(new CatalogReference("AUD-0137", "Analog Rain Guitar.wav", CatalogItemKind.AudioFile));
        run.Outputs.Add(new CatalogReference(outputId, outputName, CatalogItemKind.Output));
        run.Parameters.Add(new ModuleParameterValue("mix", "Mix", "35", "%"));
        run.Parameters.Add(new ModuleParameterValue("roomSize", "Room Size", "0.70"));
        run.Parameters.Add(new ModuleParameterValue("decaySeconds", "Decay Seconds", "2.40", "s"));
        run.Parameters.Add(new ModuleParameterValue("preDelayMs", "Pre-Delay", "20", "ms"));
        run.Parameters.Add(new ModuleParameterValue("quality", "Quality", "High"));
        run.LogEntries.Add(new RunLogEntry(startedAt.AddSeconds(3.824), "INFO", "Run Engine", $"{runId} completed successfully in 3.824 seconds."));
        return run;
    }

    public static OutputCatalogItem BuildOutput(string outputId, string outputName, ModuleRunCatalogItem run, DateTimeOffset createdAt)
    {
        return new OutputCatalogItem
        {
            Id = outputId,
            Name = outputName,
            Kind = CatalogItemKind.Output,
            State = CatalogItemState.Ready,
            SourceOrOwner = run.Id,
            Path = @$"D:\Studio++\Projects\Night Drive\Outputs\Basic Reverb\{outputName}",
            Description = "Generated audio output with explicit provenance.",
            CreatedAt = createdAt,
            ModifiedAt = createdAt,
            OmlState = OmlMembershipState.Validated,
            AudioMetadata = new AudioMetadata { Duration = TimeSpan.FromMilliseconds(24173), SampleRate = 48000, BitDepth = 24, ChannelCount = 2, ChannelLayout = "Stereo" },
            Provenance = new ProvenanceRecord("AUD-0137", "Analog Rain Guitar.wav", "MOD-0101", "Basic Reverb.dll", run.Id, createdAt, "Manual")
        };
    }

    private static CatalogFolderItem Folder(string id, string name, DateTimeOffset now)
    {
        return new CatalogFolderItem
        {
            Id = id,
            Name = name,
            Kind = CatalogItemKind.Folder,
            State = CatalogItemState.Ready,
            SourceOrOwner = "Catalog",
            CreatedAt = now.AddDays(-7),
            ModifiedAt = now,
            OmlState = OmlMembershipState.None
        };
    }
}

public sealed class DemoCatalogValidationService
{
    public IReadOnlyList<ValidationEntry> Validate(IEnumerable<CatalogItem> items)
    {
        var list = items.ToList();
        var results = new List<ValidationEntry>();
        foreach (var duplicate in list.GroupBy(item => item.Id).Where(group => group.Count() > 1))
        {
            results.Add(new ValidationEntry(duplicate.Key, "ERROR", "Duplicate catalog ID detected.", "Assign stable unique IDs."));
        }

        foreach (var item in list)
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                results.Add(new ValidationEntry(item.Name, "ERROR", "Required ID is empty.", "Assign a catalog ID."));
            }

            if (item.State == CatalogItemState.Missing)
            {
                results.Add(new ValidationEntry(item.Name, "WARNING", "Physical file has not been located.", "Locate File or remove the catalog record."));
            }

            if (item is RelationshipCatalogItem relationship)
            {
                if (list.All(candidate => candidate.Id != relationship.SourceItemId))
                {
                    results.Add(new ValidationEntry(item.Name, "ERROR", "Relationship source is missing.", "Repair or remove the relationship."));
                }

                if (list.All(candidate => candidate.Id != relationship.TargetItemId))
                {
                    results.Add(new ValidationEntry(item.Name, "ERROR", "Relationship target is missing.", "Repair or remove the relationship."));
                }
            }
        }

        if (results.Count == 0)
        {
            results.Add(new ValidationEntry("Night Drive", "INFO", "Catalog validation passed.", "No action required."));
        }

        return results;
    }
}

public sealed class DemoModuleExecutionService
{
    private int nextRun = 183;

    public (ModuleRunCatalogItem Run, OutputCatalogItem Output) Execute(ModuleCatalogItem module, AudioFileCatalogItem source)
    {
        var now = DateTimeOffset.Now;
        var runId = $"RUN-{nextRun++:0000}";
        var outputId = $"OUT-{Random.Shared.Next(300, 999):0000}";
        var outputName = source.Name.Replace(".wav", $".reverb.{runId}.wav", StringComparison.OrdinalIgnoreCase);
        var run = DemoCatalogService.BuildRun(runId, module, now, outputId, outputName);
        var output = DemoCatalogService.BuildOutput(outputId, outputName, run, now.AddSeconds(3.824));
        return (run, output);
    }
}

public sealed class DemoOmlNavigationService(Action<string, string> log)
{
    public void AddToOml(CatalogItem item) => log("OML", $"Linked {item.Id} to OML.");
    public void FocusInOml(CatalogItem item) => log("OML", $"Focus requested for {item.Id}. OML navigation is stubbed for this catalog slice.");
}

public abstract class NotifyBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => execute(parameter);
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
