using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.ViewModels;

public sealed partial class SelectablePlaylistVideoViewModel : ObservableObject
{
    public PlaylistVideoEntry Entry { get; }

    [ObservableProperty]
    private bool _isSelected = true;

    public SelectablePlaylistVideoViewModel(PlaylistVideoEntry entry)
    {
        Entry = entry;
    }
}

public sealed partial class NewDownloadViewModel : PageViewModelBase
{
    private readonly IYouTubeMetadataService _metadataService;
    private readonly IDownloadQueueService _queueService;
    private readonly ISettingsService _settingsService;
    private readonly IDialogService _dialogService;
    private readonly Action _navigateToQueue;

    private CancellationTokenSource? _analysisCts;
    private VideoMetadata? _analyzedVideo;
    private PlaylistMetadata? _analyzedPlaylist;

    [ObservableProperty] private string _urlInput = string.Empty;
    [ObservableProperty] private bool _isAnalyzing;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool _hasVideoResult;
    [ObservableProperty] private bool _hasPlaylistResult;

    // Single video metadata display
    [ObservableProperty] private string _videoTitle = string.Empty;
    [ObservableProperty] private string _videoChannel = string.Empty;
    [ObservableProperty] private string _videoThumbnailUrl = string.Empty;
    [ObservableProperty] private TimeSpan _videoDuration;
    [ObservableProperty] private string _videoUploadDateText = string.Empty;
    [ObservableProperty] private string _videoDescription = string.Empty;
    [ObservableProperty] private string _sourceAudioSummary = string.Empty;

    // Playlist metadata display
    [ObservableProperty] private string _playlistTitle = string.Empty;
    [ObservableProperty] private string _playlistChannel = string.Empty;
    [ObservableProperty] private string _playlistThumbnailUrl = string.Empty;
    [ObservableProperty] private int _playlistTotalCount;
    [ObservableProperty] private int _selectedPlaylistCount;

    // Download Options
    [ObservableProperty] private MediaMode _selectedMode = MediaMode.Video;
    [ObservableProperty] private VideoFormat _selectedVideoFormat = VideoFormat.Mp4;
    [ObservableProperty] private VideoQualityPreset _selectedVideoQuality = VideoQualityPreset.P1080;
    [ObservableProperty] private AudioFormat _selectedAudioFormat = AudioFormat.Mp3;
    [ObservableProperty] private AudioBitratePreset _selectedAudioBitrate = AudioBitratePreset.Kbps320;
    [ObservableProperty] private bool _downloadSubtitles;
    [ObservableProperty] private SubtitleTrackInfo? _selectedSubtitle;
    [ObservableProperty] private bool _embedMetadata = true;
    [ObservableProperty] private bool _embedThumbnail = true;
    [ObservableProperty] private string _outputFolder = string.Empty;
    [ObservableProperty] private string _fileNameTemplate = "{title}";
    [ObservableProperty] private bool _avoidDuplicates = true;
    [ObservableProperty] private bool _preservePlaylistOrdering = true;
    [ObservableProperty] private string _audioQualityGuidance = string.Empty;

    public ObservableCollection<FormatQualityOption> AvailableVideoQualities { get; } = [];
    public ObservableCollection<VideoFormat> SupportedVideoFormats { get; } = [];
    public ObservableCollection<AudioFormat> SupportedAudioFormats { get; } = [AudioFormat.Mp3, AudioFormat.M4a, AudioFormat.Wav, AudioFormat.Flac];
    public ObservableCollection<AudioBitratePreset> SupportedAudioBitrates { get; } =
    [
        AudioBitratePreset.BestAvailable,
        AudioBitratePreset.Kbps320,
        AudioBitratePreset.Kbps256,
        AudioBitratePreset.Kbps192,
        AudioBitratePreset.Kbps128
    ];
    public ObservableCollection<SubtitleTrackInfo> AvailableSubtitles { get; } = [];
    public ObservableCollection<SelectablePlaylistVideoViewModel> PlaylistVideos { get; } = [];

    public bool IsVideoMode => SelectedMode == MediaMode.Video;
    public bool IsAudioMode => SelectedMode == MediaMode.Audio;
    public bool HasAnyResult => HasVideoResult || HasPlaylistResult;

    public NewDownloadViewModel(
        IYouTubeMetadataService metadataService,
        IDownloadQueueService queueService,
        ISettingsService settingsService,
        IDialogService dialogService,
        Action navigateToQueue)
    {
        _metadataService = metadataService;
        _queueService = queueService;
        _settingsService = settingsService;
        _dialogService = dialogService;
        _navigateToQueue = navigateToQueue;

        ApplyDefaultsFromSettings();
    }

    public override Task OnNavigatedToAsync()
    {
        if (string.IsNullOrWhiteSpace(OutputFolder))
        {
            ApplyDefaultsFromSettings();
        }

        return Task.CompletedTask;
    }

    private void ApplyDefaultsFromSettings()
    {
        var s = _settingsService.Current;
        OutputFolder = s.DefaultDownloadDirectory;
        SelectedMode = s.DefaultMediaMode;
        SelectedVideoFormat = s.DefaultVideoFormat;
        SelectedVideoQuality = s.DefaultVideoQuality;
        SelectedAudioFormat = s.DefaultAudioFormat;
        SelectedAudioBitrate = s.DefaultAudioBitrate;
        FileNameTemplate = s.FileNameTemplate;
        AvoidDuplicates = s.AvoidDuplicates;
        PreservePlaylistOrdering = s.PreservePlaylistOrdering;
        UpdateAudioQualityGuidance();
    }

    partial void OnSelectedModeChanged(MediaMode value)
    {
        OnPropertyChanged(nameof(IsVideoMode));
        OnPropertyChanged(nameof(IsAudioMode));
    }

    partial void OnSelectedVideoFormatChanged(VideoFormat value) => RefreshQualityOptionsForSelectedFormat();
    partial void OnSelectedAudioFormatChanged(AudioFormat value) => UpdateAudioQualityGuidance();
    partial void OnSelectedAudioBitrateChanged(AudioBitratePreset value) => UpdateAudioQualityGuidance();

    [RelayCommand]
    private async Task AnalyzeAsync()
    {
        ErrorMessage = null;
        _analysisCts?.Cancel();
        _analysisCts = new CancellationTokenSource();

        if (string.IsNullOrWhiteSpace(UrlInput))
        {
            ErrorMessage = "Please paste a YouTube video, playlist, or channel URL.";
            return;
        }

        IsAnalyzing = true;
        HasVideoResult = false;
        HasPlaylistResult = false;
        OnPropertyChanged(nameof(HasAnyResult));

        try
        {
            var result = await _metadataService.AnalyzeAsync(UrlInput.Trim(), _analysisCts.Token);
            if (result.UrlType == YouTubeUrlType.Video && result.Video is not null)
            {
                PopulateVideoResult(result.Video);
            }
            else if (result.Playlist is not null)
            {
                PopulatePlaylistResult(result.Playlist);
            }
        }
        catch (AppDownloadException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Unexpected error: {ex.Message}";
        }
        finally
        {
            IsAnalyzing = false;
            OnPropertyChanged(nameof(HasAnyResult));
        }
    }

    [RelayCommand]
    private void CancelAnalyze()
    {
        _analysisCts?.Cancel();
    }

    [RelayCommand]
    private void SelectAllPlaylistVideos()
    {
        foreach (var item in PlaylistVideos)
        {
            item.IsSelected = true;
        }
        RecalculateSelectedCount();
    }

    [RelayCommand]
    private void DeselectAllPlaylistVideos()
    {
        foreach (var item in PlaylistVideos)
        {
            item.IsSelected = false;
        }
        RecalculateSelectedCount();
    }

    [RelayCommand]
    private void BrowseOutputFolder()
    {
        var folder = _dialogService.BrowseFolder("Select Output Folder", OutputFolder);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            OutputFolder = folder;
        }
    }

    [RelayCommand]
    private async Task AddToQueueAsync()
    {
        ErrorMessage = null;

        if (!_settingsService.ValidatePath(OutputFolder, mustExist: false, out var pathError))
        {
            ErrorMessage = pathError;
            return;
        }

        var tasks = new List<DownloadTaskItem>();

        if (HasVideoResult && _analyzedVideo is not null)
        {
            tasks.Add(new DownloadTaskItem
            {
                VideoId = _analyzedVideo.VideoId,
                SourceUrl = _analyzedVideo.Url,
                Title = _analyzedVideo.Title,
                ChannelName = _analyzedVideo.ChannelName,
                ThumbnailUrl = _analyzedVideo.ThumbnailUrl,
                Duration = _analyzedVideo.Duration,
                Options = CloneCurrentOptions(null, null)
            });
        }
        else if (HasPlaylistResult && _analyzedPlaylist is not null)
        {
            var selected = PlaylistVideos.Where(v => v.IsSelected).ToList();
            if (selected.Count == 0)
            {
                ErrorMessage = "Select at least one video from the playlist to add to the queue.";
                return;
            }

            foreach (var item in selected)
            {
                tasks.Add(new DownloadTaskItem
                {
                    VideoId = item.Entry.VideoId,
                    SourceUrl = item.Entry.Url,
                    Title = item.Entry.Title,
                    ChannelName = item.Entry.ChannelName,
                    ThumbnailUrl = item.Entry.ThumbnailUrl,
                    Duration = item.Entry.Duration,
                    Options = CloneCurrentOptions(item.Entry.Index, _analyzedPlaylist.Title)
                });
            }
        }

        if (tasks.Count == 0)
        {
            return;
        }

        await _queueService.EnqueueRangeAsync(tasks);
        _navigateToQueue();
    }

    private void PopulateVideoResult(VideoMetadata video)
    {
        _analyzedVideo = video;
        _analyzedPlaylist = null;

        VideoTitle = video.Title;
        VideoChannel = video.ChannelName;
        VideoThumbnailUrl = video.ThumbnailUrl;
        VideoDuration = video.Duration;
        VideoUploadDateText = video.UploadDate.HasValue
            ? video.UploadDate.Value.ToString("yyyy-MM-dd")
            : "Unknown date";
        VideoDescription = video.DescriptionPreview;

        var bestAudio = video.AvailableAudioSources.FirstOrDefault();
        SourceAudioSummary = bestAudio is not null
            ? $"Source audio: {bestAudio.Codec.ToUpperInvariant()} ({bestAudio.Container}) ~{bestAudio.SourceBitrateKbps} kbps"
            : "Source audio available";

        SupportedVideoFormats.Clear();
        foreach (var fmt in video.AvailableVideoOptions.Select(o => o.Format).Distinct())
        {
            SupportedVideoFormats.Add(fmt);
        }

        if (SupportedVideoFormats.Count > 0 && !SupportedVideoFormats.Contains(SelectedVideoFormat))
        {
            SelectedVideoFormat = SupportedVideoFormats[0];
        }

        RefreshQualityOptionsForSelectedFormat();

        AvailableSubtitles.Clear();
        foreach (var sub in video.AvailableSubtitles)
        {
            AvailableSubtitles.Add(sub);
        }

        SelectedSubtitle = AvailableSubtitles.FirstOrDefault(s => s.LanguageCode.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            ?? AvailableSubtitles.FirstOrDefault();

        UpdateAudioQualityGuidance();
        HasVideoResult = true;
        HasPlaylistResult = false;
    }

    private void PopulatePlaylistResult(PlaylistMetadata playlist)
    {
        _analyzedPlaylist = playlist;
        _analyzedVideo = null;

        PlaylistTitle = playlist.Title;
        PlaylistChannel = playlist.ChannelName;
        PlaylistThumbnailUrl = playlist.ThumbnailUrl;
        PlaylistTotalCount = playlist.Videos.Count;

        // Playlists support full set of standard formats/qualities resolved per item
        SupportedVideoFormats.Clear();
        SupportedVideoFormats.Add(VideoFormat.Mp4);
        SupportedVideoFormats.Add(VideoFormat.Mkv);
        SupportedVideoFormats.Add(VideoFormat.WebM);

        RefreshPlaylistDefaultQualities();

        PlaylistVideos.Clear();
        foreach (var entry in playlist.Videos)
        {
            var vm = new SelectablePlaylistVideoViewModel(entry);
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(SelectablePlaylistVideoViewModel.IsSelected))
                {
                    RecalculateSelectedCount();
                }
            };
            PlaylistVideos.Add(vm);
        }

        RecalculateSelectedCount();
        HasPlaylistResult = true;
        HasVideoResult = false;
    }

    private void RefreshQualityOptionsForSelectedFormat()
    {
        if (_analyzedPlaylist is not null)
        {
            RefreshPlaylistDefaultQualities();
            return;
        }

        if (_analyzedVideo is null)
        {
            return;
        }

        AvailableVideoQualities.Clear();
        var matching = _analyzedVideo.AvailableVideoOptions
            .Where(o => o.Format == SelectedVideoFormat)
            .ToList();

        foreach (var option in matching)
        {
            AvailableVideoQualities.Add(option);
        }

        if (matching.Count > 0 && matching.All(o => o.Quality != SelectedVideoQuality))
        {
            SelectedVideoQuality = matching[0].Quality;
        }
    }

    private void RefreshPlaylistDefaultQualities()
    {
        AvailableVideoQualities.Clear();
        var presets = new (VideoQualityPreset Quality, string Label)[]
        {
            (VideoQualityPreset.BestAvailable, "Best Available"),
            (VideoQualityPreset.P2160, "2160p (4K if available)"),
            (VideoQualityPreset.P1440, "1440p (2K if available)"),
            (VideoQualityPreset.P1080, "1080p (Full HD)"),
            (VideoQualityPreset.P720, "720p (HD)"),
            (VideoQualityPreset.P480, "480p"),
            (VideoQualityPreset.P360, "360p"),
            (VideoQualityPreset.LowestAvailable, "Lowest Available")
        };

        foreach (var p in presets)
        {
            AvailableVideoQualities.Add(new FormatQualityOption
            {
                Format = SelectedVideoFormat,
                Quality = p.Quality,
                Label = p.Label
            });
        }
    }

    private void UpdateAudioQualityGuidance()
    {
        var sourceKbps = _analyzedVideo?.HighestSourceAudioBitrateKbps ?? 160;
        if (SelectedAudioFormat is AudioFormat.Wav or AudioFormat.Flac)
        {
            AudioQualityGuidance = $"Output: Lossless {SelectedAudioFormat.ToString().ToUpperInvariant()} converted from ~{sourceKbps} kbps source stream.";
            return;
        }

        var targetKbps = SelectedAudioBitrate switch
        {
            AudioBitratePreset.Kbps320 => 320,
            AudioBitratePreset.Kbps256 => 256,
            AudioBitratePreset.Kbps192 => 192,
            AudioBitratePreset.Kbps128 => 128,
            _ => sourceKbps
        };

        AudioQualityGuidance = targetKbps > sourceKbps
            ? $"Source stream is ~{sourceKbps} kbps; converting to {targetKbps} kbps {SelectedAudioFormat.ToString().ToUpperInvariant()} will not increase true source fidelity."
            : $"Source stream (~{sourceKbps} kbps) will be encoded to {targetKbps} kbps {SelectedAudioFormat.ToString().ToUpperInvariant()}.";
    }

    private void RecalculateSelectedCount()
    {
        SelectedPlaylistCount = PlaylistVideos.Count(v => v.IsSelected);
    }

    private DownloadOptions CloneCurrentOptions(int? playlistIndex, string? playlistTitle)
    {
        return new DownloadOptions
        {
            Mode = SelectedMode,
            VideoFormat = SelectedVideoFormat,
            VideoQuality = SelectedVideoQuality,
            AudioFormat = SelectedAudioFormat,
            AudioBitrate = SelectedAudioBitrate,
            DownloadSubtitles = DownloadSubtitles,
            SubtitleLanguageCode = SelectedSubtitle?.LanguageCode ?? "en",
            EmbedMetadata = EmbedMetadata,
            EmbedThumbnail = EmbedThumbnail,
            OutputDirectory = OutputFolder,
            FileNameTemplate = FileNameTemplate,
            AvoidDuplicates = AvoidDuplicates,
            PreservePlaylistOrder = PreservePlaylistOrdering,
            PlaylistIndex = playlistIndex,
            PlaylistTitle = playlistTitle
        };
    }
}
