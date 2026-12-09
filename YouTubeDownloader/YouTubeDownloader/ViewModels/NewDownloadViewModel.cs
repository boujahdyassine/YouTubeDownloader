using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Helpers;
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
    private readonly IFileManagementService _fileManagement;
    private readonly Action _navigateToQueue;

    private CancellationTokenSource? _analysisCts;
    private VideoMetadata? _analyzedVideo;
    private PlaylistMetadata? _analyzedPlaylist;

    [ObservableProperty] private string _urlInput = string.Empty;
    [ObservableProperty] private string _bulkUrlInput = string.Empty;
    [ObservableProperty] private bool _isBulkMode;
    [ObservableProperty] private string _bulkProgressText = string.Empty;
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

    // Playlist metadata display & range/duration filters
    [ObservableProperty] private string _playlistTitle = string.Empty;
    [ObservableProperty] private string _playlistChannel = string.Empty;
    [ObservableProperty] private string _playlistThumbnailUrl = string.Empty;
    [ObservableProperty] private int _playlistTotalCount;
    [ObservableProperty] private int _selectedPlaylistCount;
    [ObservableProperty] private string _playlistRangeStart = string.Empty;
    [ObservableProperty] private string _playlistRangeEnd = string.Empty;
    [ObservableProperty] private DurationFilterMode _selectedDurationFilter = DurationFilterMode.None;
    [ObservableProperty] private string _durationFilterMinutes = "10";

    // Download Options
    [ObservableProperty] private MediaMode _selectedMode = MediaMode.Video;
    [ObservableProperty] private VideoFormat _selectedVideoFormat = VideoFormat.Mp4;
    [ObservableProperty] private VideoQualityPreset _selectedVideoQuality = VideoQualityPreset.P1080;
    [ObservableProperty] private bool _preferHighestFps = true;
    [ObservableProperty] private AudioFormat _selectedAudioFormat = AudioFormat.Mp3;
    [ObservableProperty] private AudioBitratePreset _selectedAudioBitrate = AudioBitratePreset.Kbps320;
    [ObservableProperty] private AudioLanguageOption? _selectedAudioLanguage;
    [ObservableProperty] private bool _downloadSubtitles;
    [ObservableProperty] private SubtitleTrackInfo? _selectedSubtitle;
    [ObservableProperty] private bool _embedMetadata = true;
    [ObservableProperty] private bool _embedThumbnail = true;
    [ObservableProperty] private bool _squareAlbumArt = true;
    [ObservableProperty] private string _outputFolder = string.Empty;
    [ObservableProperty] private string _fileNameTemplate = "{title}";
    [ObservableProperty] private DuplicateHandlingMode _selectedDuplicateHandling = DuplicateHandlingMode.Rename;
    [ObservableProperty] private bool _preservePlaylistOrdering = true;
    [ObservableProperty] private string _audioQualityGuidance = string.Empty;

    public ObservableCollection<FormatQualityOption> AvailableVideoQualities { get; } = [];
    public ObservableCollection<VideoFormat> SupportedVideoFormats { get; } = [VideoFormat.Mp4, VideoFormat.Mkv, VideoFormat.WebM];
    public ObservableCollection<AudioFormat> SupportedAudioFormats { get; } =
    [
        AudioFormat.Mp3,
        AudioFormat.M4a,
        AudioFormat.Opus,
        AudioFormat.Aac,
        AudioFormat.Ogg,
        AudioFormat.Wav,
        AudioFormat.Flac,
        AudioFormat.SourceAudio
    ];
    public ObservableCollection<AudioBitratePreset> SupportedAudioBitrates { get; } =
    [
        AudioBitratePreset.BestAvailable,
        AudioBitratePreset.Kbps320,
        AudioBitratePreset.Kbps256,
        AudioBitratePreset.Kbps192,
        AudioBitratePreset.Kbps128
    ];
    public ObservableCollection<AudioLanguageOption> AvailableAudioLanguages { get; } = [];
    public ObservableCollection<SubtitleTrackInfo> AvailableSubtitles { get; } = [];
    public ObservableCollection<SelectablePlaylistVideoViewModel> PlaylistVideos { get; } = [];
    public IReadOnlyList<DuplicateHandlingMode> DuplicateHandlingOptions { get; } =
        [DuplicateHandlingMode.Rename, DuplicateHandlingMode.Skip, DuplicateHandlingMode.Overwrite];
    public IReadOnlyList<DurationFilterMode> DurationFilterOptions { get; } =
        [DurationFilterMode.None, DurationFilterMode.ShorterThanMinutes, DurationFilterMode.LongerThanMinutes];

    public bool IsVideoMode => SelectedMode == MediaMode.Video;
    public bool IsAudioMode => SelectedMode == MediaMode.Audio;
    public bool ShowAudioBitratePicker => IsAudioMode && SelectedAudioFormat is not (AudioFormat.Wav or AudioFormat.Flac or AudioFormat.SourceAudio);
    public bool HasMultipleAudioLanguages => AvailableAudioLanguages.Count > 1;
    public bool HasAnyResult => HasVideoResult || HasPlaylistResult;

    public NewDownloadViewModel(
        IYouTubeMetadataService metadataService,
        IDownloadQueueService queueService,
        ISettingsService settingsService,
        IDialogService dialogService,
        IFileManagementService fileManagement,
        Action navigateToQueue)
    {
        _metadataService = metadataService;
        _queueService = queueService;
        _settingsService = settingsService;
        _dialogService = dialogService;
        _fileManagement = fileManagement;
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
        PreferHighestFps = s.PreferHighestFps;
        SelectedAudioFormat = s.DefaultAudioFormat;
        SelectedAudioBitrate = s.DefaultAudioBitrate;
        FileNameTemplate = s.FileNameTemplate;
        SelectedDuplicateHandling = s.DuplicateHandling;
        PreservePlaylistOrdering = s.PreservePlaylistOrdering;
        SquareAlbumArt = s.SquareAlbumArt;
        RefreshPlaylistDefaultQualities();
        UpdateAudioQualityGuidance();
    }

    partial void OnSelectedModeChanged(MediaMode value)
    {
        OnPropertyChanged(nameof(IsVideoMode));
        OnPropertyChanged(nameof(IsAudioMode));
        OnPropertyChanged(nameof(ShowAudioBitratePicker));
    }

    partial void OnSelectedVideoFormatChanged(VideoFormat value) => RefreshQualityOptionsForSelectedFormat();
    partial void OnSelectedAudioFormatChanged(AudioFormat value)
    {
        OnPropertyChanged(nameof(ShowAudioBitratePicker));
        UpdateAudioQualityGuidance();
    }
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
    private async Task AnalyzeAndQueueBulkAsync()
    {
        ErrorMessage = null;
        BulkProgressText = string.Empty;

        if (!_settingsService.ValidatePath(OutputFolder, mustExist: false, out var pathError))
        {
            ErrorMessage = pathError;
            return;
        }

        if (!_fileManagement.TryEnsureDirectoryWritable(OutputFolder, out var writeErr))
        {
            ErrorMessage = writeErr;
            return;
        }

        var parsed = YouTubeUrlParser.ParseMany(BulkUrlInput);
        if (parsed.ValidUrls.Count == 0)
        {
            ErrorMessage = "Paste one or more valid YouTube video, playlist, or channel URLs (one per line).";
            return;
        }

        _analysisCts?.Cancel();
        _analysisCts = new CancellationTokenSource();
        var ct = _analysisCts.Token;

        IsAnalyzing = true;
        var tasks = new List<DownloadTaskItem>();
        var skippedErrors = new List<string>();

        try
        {
            for (var i = 0; i < parsed.ValidUrls.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var item = parsed.ValidUrls[i];
                BulkProgressText = $"Resolving link {i + 1} of {parsed.ValidUrls.Count}...";

                try
                {
                    var result = await _metadataService.AnalyzeAsync(item.NormalizedUrl, ct);
                    if (result.UrlType == YouTubeUrlType.Video && result.Video is not null)
                    {
                        tasks.Add(new DownloadTaskItem
                        {
                            VideoId = result.Video.VideoId,
                            SourceUrl = result.Video.Url,
                            Title = result.Video.Title,
                            ChannelName = result.Video.ChannelName,
                            ThumbnailUrl = result.Video.ThumbnailUrl,
                            Description = result.Video.FullDescription,
                            UploadDate = result.Video.UploadDate,
                            Duration = result.Video.Duration,
                            Options = CloneCurrentOptions(null, null)
                        });
                    }
                    else if (result.Playlist is not null)
                    {
                        foreach (var entry in result.Playlist.Videos)
                        {
                            tasks.Add(new DownloadTaskItem
                            {
                                VideoId = entry.VideoId,
                                SourceUrl = entry.Url,
                                Title = entry.Title,
                                ChannelName = entry.ChannelName,
                                ThumbnailUrl = entry.ThumbnailUrl,
                                Duration = entry.Duration,
                                Options = CloneCurrentOptions(entry.Index, result.Playlist.Title)
                            });
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    skippedErrors.Add($"{item.NormalizedUrl}: {ex.Message}");
                }
            }

            if (tasks.Count > 0)
            {
                await _queueService.EnqueueRangeAsync(tasks, ct);
            }

            if (skippedErrors.Count > 0 || parsed.InvalidTokens.Count > 0)
            {
                var skippedSummary = parsed.InvalidTokens.Count > 0
                    ? $"{parsed.InvalidTokens.Count} unrecognized line(s). "
                    : string.Empty;
                var errorSummary = skippedErrors.Count > 0
                    ? string.Join(Environment.NewLine, skippedErrors.Take(3))
                    : string.Empty;
                ErrorMessage = $"Queued {tasks.Count} video(s). {skippedSummary}{errorSummary}".Trim();
            }

            if (tasks.Count > 0 && skippedErrors.Count == 0 && parsed.InvalidTokens.Count == 0)
            {
                BulkUrlInput = string.Empty;
                _navigateToQueue();
            }
        }
        catch (OperationCanceledException)
        {
            BulkProgressText = "Bulk analysis cancelled.";
        }
        finally
        {
            IsAnalyzing = false;
            BulkProgressText = string.Empty;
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
    private void ApplyPlaylistFilters()
    {
        if (PlaylistVideos.Count == 0)
        {
            return;
        }

        int? startIdx = int.TryParse(PlaylistRangeStart.Trim(), out var s) && s > 0 ? s : null;
        int? endIdx = int.TryParse(PlaylistRangeEnd.Trim(), out var e) && e > 0 ? e : null;
        double.TryParse(DurationFilterMinutes.Trim(), out var filterMinutes);

        foreach (var item in PlaylistVideos)
        {
            var matchesRange = (!startIdx.HasValue || item.Entry.Index >= startIdx.Value) &&
                               (!endIdx.HasValue || item.Entry.Index <= endIdx.Value);

            var matchesDuration = SelectedDurationFilter switch
            {
                DurationFilterMode.ShorterThanMinutes when filterMinutes > 0 && item.Entry.Duration.HasValue
                    => item.Entry.Duration.Value.TotalMinutes <= filterMinutes,
                DurationFilterMode.LongerThanMinutes when filterMinutes > 0 && item.Entry.Duration.HasValue
                    => item.Entry.Duration.Value.TotalMinutes >= filterMinutes,
                _ => true
            };

            item.IsSelected = matchesRange && matchesDuration;
        }

        RecalculateSelectedCount();
    }

    [RelayCommand]
    private void ResetPlaylistFilters()
    {
        PlaylistRangeStart = string.Empty;
        PlaylistRangeEnd = string.Empty;
        SelectedDurationFilter = DurationFilterMode.None;
        SelectAllPlaylistVideos();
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

        if (!_fileManagement.TryEnsureDirectoryWritable(OutputFolder, out var writeErr))
        {
            ErrorMessage = writeErr;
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
                Description = _analyzedVideo.FullDescription,
                UploadDate = _analyzedVideo.UploadDate,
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

        AvailableAudioLanguages.Clear();
        AvailableAudioLanguages.Add(new AudioLanguageOption { Code = string.Empty, Name = "Default / Original Audio", IsDefault = true });
        foreach (var lang in video.AvailableAudioLanguages)
        {
            AvailableAudioLanguages.Add(lang);
        }
        SelectedAudioLanguage = AvailableAudioLanguages.FirstOrDefault();
        OnPropertyChanged(nameof(HasMultipleAudioLanguages));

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
        PlaylistRangeStart = string.Empty;
        PlaylistRangeEnd = string.Empty;
        SelectedDurationFilter = DurationFilterMode.None;

        AvailableAudioLanguages.Clear();
        OnPropertyChanged(nameof(HasMultipleAudioLanguages));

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
        if (SelectedAudioFormat == AudioFormat.SourceAudio)
        {
            AudioQualityGuidance = $"Downloads the original ~{sourceKbps} kbps YouTube audio stream directly with zero lossy re-encoding.";
            return;
        }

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
            PreferHighestFps = PreferHighestFps,
            AudioFormat = SelectedAudioFormat,
            AudioBitrate = SelectedAudioBitrate,
            PreferredAudioLanguageCode = string.IsNullOrWhiteSpace(SelectedAudioLanguage?.Code) ? null : SelectedAudioLanguage.Code,
            DownloadSubtitles = DownloadSubtitles,
            SubtitleLanguageCode = SelectedSubtitle?.LanguageCode ?? "en",
            EmbedMetadata = EmbedMetadata,
            EmbedThumbnail = EmbedThumbnail,
            SquareAlbumArt = SquareAlbumArt,
            OutputDirectory = OutputFolder,
            FileNameTemplate = FileNameTemplate,
            AvoidDuplicates = SelectedDuplicateHandling != DuplicateHandlingMode.Overwrite,
            DuplicateHandling = SelectedDuplicateHandling,
            PreservePlaylistOrder = PreservePlaylistOrdering,
            PlaylistIndex = playlistIndex,
            PlaylistTitle = playlistTitle
        };
    }
}
