using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MouthbreatherStudio.Wpf.Workspaces.MusicMatchmaking;

public partial class MusicMatchmakingControl : UserControl
{
	private readonly List<MusicCandidate> _candidates = new()
	{
		new("Analog Rain Guitar", "Guitar stem", 96, "G minor", "12 bars", "Detroit session archive", 0.93, "warm, bridge, analog, no vocal, textured", "Compatible key, close tempo, appropriate bridge length, and complementary frequency profile.", 2, 1.0417, -1.2, "00:00.8", "00:23.4"),
		new("Glass Transit Pad", "Synth transition", 94, "E minor", "8 bars", "Local library", 0.88, "pad, transition, wide, medium energy", "Exact key center, compact transition length, and low vocal conflict.", 0, 1.0200, -2.0, "00:00.0", "00:16.0"),
		new("Northline Break", "Drum and texture loop", 98, "B minor", "16 bars", "Imported pack", 0.81, "rhythmic, bridge, sparse, commercial", "Tempo sits in range and the rhythmic density leaves space for the requesting object.", 5, 0.9796, -1.8, "00:01.2", "00:31.0")
	};

	private int _candidateIndex;
	private bool _isPreviewing;
	private AcceptedMusicMatch? _acceptedMatch;

	public event EventHandler<AcceptedMusicMatch>? OpenInOmlRequested;
	public event EventHandler<AcceptedMusicMatch>? MatchAccepted;

	public MusicMatchmakingControl()
	{
		InitializeComponent();
		Loaded += (_, _) =>
		{
			RenderCandidate();
			DrawWaveform();
		};
		WaveformCanvas.SizeChanged += (_, _) => DrawWaveform();
	}

	private MusicCandidate CurrentCandidate => _candidates[_candidateIndex];

	private void RenderCandidate()
	{
		var candidate = CurrentCandidate;
		CandidateNameText.Text = candidate.Name;
		CandidateTypeText.Text = candidate.AssetType;
		ScoreText.Text = $"{candidate.Score:P0}";
		BpmText.Text = $"BPM: {candidate.Bpm}";
		KeyText.Text = $"Key: {candidate.Key}";
		LengthText.Text = $"Length: {candidate.Length}";
		OriginText.Text = $"Origin: {candidate.Origin}";
		ReasonText.Text = candidate.Reason;
		TagsText.Text = candidate.Tags;
		CandidateCountText.Text = $"{_candidateIndex + 1} / {_candidates.Count}";
		ActionStateText.Text = "OML locked until an accepted relationship exists.";
		PlaybackText.Text = _isPreviewing ? "previewing candidate" : "idle";
		PlayButton.Content = _isPreviewing ? "PAUSE PREVIEW" : "PLAY PREVIEW";
		DrawWaveform();
		DrawCandidateSprite(candidate);
	}

	private void DrawWaveform()
	{
		if (WaveformCanvas.ActualWidth <= 0 || WaveformCanvas.ActualHeight <= 0)
		{
			return;
		}

		WaveformCanvas.Children.Clear();
		var center = WaveformCanvas.ActualHeight / 2;
		var brush = (Brush)FindResource("OmlCyanBrush");
		var dimBrush = (Brush)FindResource("OmlRailMarkDimBrush");
		for (var index = 0; index < 56; index++)
		{
			var x = 8 + index * ((WaveformCanvas.ActualWidth - 16) / 56);
			var height = 16 + (Math.Abs(Math.Sin(index * 0.71 + _candidateIndex)) * (WaveformCanvas.ActualHeight - 42));
			var bar = new Rectangle
			{
				Width = 3,
				Height = height,
				Fill = index % 5 == 0 ? brush : dimBrush,
				RadiusX = 1,
				RadiusY = 1
			};
			WaveformCanvas.Children.Add(bar);
			Canvas.SetLeft(bar, x);
			Canvas.SetTop(bar, center - (height / 2));
		}
	}

	private void DrawCandidateSprite(MusicCandidate candidate)
	{
		if (CandidateSpriteCanvas is null)
		{
			return;
		}

		CandidateSpriteCanvas.Children.Clear();
		var accent = candidate.AssetType.Contains("Guitar", StringComparison.OrdinalIgnoreCase)
			? (Brush)FindResource("OmlAmberBrush")
			: (Brush)FindResource("OmlCyanBrush");
		var dim = (Brush)FindResource("OmlRailMarkDimBrush");
		var plate = new SolidColorBrush(Color.FromRgb(32, 38, 43));

		var moduleBody = new Rectangle
		{
			Width = 58,
			Height = 48,
			RadiusX = 4,
			RadiusY = 4,
			Fill = plate,
			Stroke = accent,
			StrokeThickness = 1.4
		};
		CandidateSpriteCanvas.Children.Add(moduleBody);
		Canvas.SetLeft(moduleBody, 17);
		Canvas.SetTop(moduleBody, 20);

		for (var index = 0; index < 4; index++)
		{
			var slot = new Rectangle
			{
				Width = 28 + (index * 5),
				Height = 3,
				Fill = index == 0 ? accent : dim,
				RadiusX = 1,
				RadiusY = 1
			};
			CandidateSpriteCanvas.Children.Add(slot);
			Canvas.SetLeft(slot, 27);
			Canvas.SetTop(slot, 30 + (index * 8));
		}

		var waveform = new Path
		{
			Stroke = accent,
			StrokeThickness = 1.7,
			Data = Geometry.Parse("M 12 78 C 24 58, 34 92, 46 74 S 70 72, 80 56")
		};
		CandidateSpriteCanvas.Children.Add(waveform);

		var text = new TextBlock
		{
			Text = candidate.AssetType.Contains("Guitar", StringComparison.OrdinalIgnoreCase)
				? "STEM"
				: candidate.AssetType.Contains("Synth", StringComparison.OrdinalIgnoreCase) ? "PAD" : "LOOP",
			Foreground = accent,
			FontFamily = new FontFamily("Consolas"),
			FontSize = 10,
			FontWeight = FontWeights.Bold
		};
		CandidateSpriteCanvas.Children.Add(text);
		Canvas.SetLeft(text, 28);
		Canvas.SetTop(text, 5);
	}

	private void PlayButton_Click(object sender, RoutedEventArgs e)
	{
		_isPreviewing = !_isPreviewing;
		RenderCandidate();
	}

	private void PreviewTogetherButton_Click(object sender, RoutedEventArgs e)
	{
		_isPreviewing = true;
		PlaybackText.Text = "previewing Verse 2 + candidate";
		ActionStateText.Text = "Mock audition active. Matching still requires explicit acceptance.";
		PlayButton.Content = "PAUSE PREVIEW";
	}

	private void PreviousButton_Click(object sender, RoutedEventArgs e)
	{
		_candidateIndex = (_candidateIndex - 1 + _candidates.Count) % _candidates.Count;
		_isPreviewing = false;
		RenderCandidate();
	}

	private void NextButton_Click(object sender, RoutedEventArgs e)
	{
		_candidateIndex = (_candidateIndex + 1) % _candidates.Count;
		_isPreviewing = false;
		RenderCandidate();
	}

	private void RejectButton_Click(object sender, RoutedEventArgs e)
	{
		ActionStateText.Text = $"Rejected {CurrentCandidate.Name}. Showing next compatible candidate.";
		NextButton_Click(sender, e);
	}

	private void MatchButton_Click(object sender, RoutedEventArgs e)
	{
		var candidate = CurrentCandidate;
		_acceptedMatch = new AcceptedMusicMatch(
			"Night Drive / Verse 2",
			candidate.Name,
			"ProvidesBridgeFor",
			candidate.Score,
			DateTimeOffset.Now,
			candidate.TransposeSemitones,
			candidate.TimeStretchRatio,
			candidate.GainDb,
			candidate.TrimStart,
			candidate.TrimEnd);

		MatchAccepted?.Invoke(this, _acceptedMatch);
		ShowAcceptedMatch();
	}

	private void ShowAcceptedMatch()
	{
		if (_acceptedMatch is null)
		{
			return;
		}

		BrowsingGrid.Visibility = Visibility.Collapsed;
		PostMatchPanel.Visibility = Visibility.Visible;
		AcceptedSourceText.Text = $"Source: {_acceptedMatch.SourceObject}";
		AcceptedTargetText.Text = $"Matched: {_acceptedMatch.MatchedObject}";
		AcceptedDetailsText.Text = $"Relationship: {_acceptedMatch.RelationshipType} / score {_acceptedMatch.CompatibilityScore:P0} / accepted {_acceptedMatch.AcceptedAt:yyyy-MM-dd HH:mm}";
		TransformText.Text =
			$"transposeSemitones: {_acceptedMatch.TransposeSemitones}\n" +
			$"timeStretchRatio: {_acceptedMatch.TimeStretchRatio:0.0000}\n" +
			$"gainDb: {_acceptedMatch.GainDb:0.0}\n" +
			$"trimStart: {_acceptedMatch.TrimStart}\n" +
			$"trimEnd: {_acceptedMatch.TrimEnd}\n\n" +
			_generatedDocumentHeader + "\n" +
			_acceptedMatch.ToOmlDocument();
	}

	private void BackToMatchesButton_Click(object sender, RoutedEventArgs e)
	{
		PostMatchPanel.Visibility = Visibility.Collapsed;
		BrowsingGrid.Visibility = Visibility.Visible;
	}

	private void OpenInOmlButton_Click(object sender, RoutedEventArgs e)
	{
		if (_acceptedMatch is not null)
		{
			OpenInOmlRequested?.Invoke(this, _acceptedMatch);
		}
	}

	private const string _generatedDocumentHeader = "Generated OML relationship document:";
}

public sealed record MusicCandidate(
	string Name,
	string AssetType,
	int Bpm,
	string Key,
	string Length,
	string Origin,
	double Score,
	string Tags,
	string Reason,
	int TransposeSemitones,
	double TimeStretchRatio,
	double GainDb,
	string TrimStart,
	string TrimEnd);

public sealed record AcceptedMusicMatch(
	string SourceObject,
	string MatchedObject,
	string RelationshipType,
	double CompatibilityScore,
	DateTimeOffset AcceptedAt,
	int TransposeSemitones,
	double TimeStretchRatio,
	double GainDb,
	string TrimStart,
	string TrimEnd)
{
	public string ToOmlDocument() =>
		$"relationship {RelationshipType} {{\n" +
		$"    source: \"{SourceObject}\"\n" +
		$"    target: \"{MatchedObject}\"\n" +
		$"    confidence: {CompatibilityScore:0.00}\n\n" +
		$"    transform {{\n" +
		$"        transposeSemitones: {TransposeSemitones}\n" +
		$"        timeStretchRatio: {TimeStretchRatio:0.0000}\n" +
		$"        gainDb: {GainDb:0.0}\n" +
		$"    }}\n" +
		$"}}";
}
