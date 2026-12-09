import React, { useMemo, useState } from 'react';
import { Search, Loader2, Folder } from 'lucide-react';
import type {
  AppSettings,
  AudioBitratePreset,
  AudioFormat,
  DownloadTaskItem,
  DuplicateHandlingMode,
  DurationFilterMode,
  LayoutDensity,
  MediaMode,
  PlaylistPreview,
  VideoFormat,
  VideoPreview,
  VideoQualityPreset,
} from '../../types/streamvault';
import type { LocalizationStrings } from '../../data/localization';
import {
  SAMPLE_BULK_URLS,
  SAMPLE_CHANNEL_UPLOADS,
  SAMPLE_PLAYLIST,
  SAMPLE_VIDEO_MUSIC,
  SAMPLE_VIDEO_TECH,
} from '../../data/mockCatalog';
import {
  detectSampleFromVideoOrFallback,
  formatDuration,
  previewRenderedFilename,
} from '../../utils/formatters';
import { MediaThumb } from '../MediaThumb';

interface NewDownloadPageProps {
  strings: LocalizationStrings;
  settings: AppSettings;
  density: LayoutDensity;
  onQueueTasks: (tasks: DownloadTaskItem[], navigateToQueue: boolean) => void;
  onToast: (message: string) => void;
}

const VIDEO_FORMATS: VideoFormat[] = ['Mp4', 'Mkv', 'WebM'];
const AUDIO_FORMATS: AudioFormat[] = ['Mp3', 'M4a', 'Opus', 'Aac', 'Ogg', 'Wav', 'Flac', 'SourceAudio'];
const AUDIO_BITRATES: AudioBitratePreset[] = ['BestAvailable', 'Kbps320', 'Kbps256', 'Kbps192', 'Kbps128'];
const DUPLICATE_MODES: DuplicateHandlingMode[] = ['Rename', 'Skip', 'Overwrite'];

export const NewDownloadPage: React.FC<NewDownloadPageProps> = ({
  strings,
  settings,
  density,
  onQueueTasks,
  onToast,
}) => {
  const [isBulkMode, setIsBulkMode] = useState(false);
  const [urlInput, setUrlInput] = useState(SAMPLE_VIDEO_MUSIC.url);
  const [bulkUrlInput, setBulkUrlInput] = useState(SAMPLE_BULK_URLS);
  const [isAnalyzing, setIsAnalyzing] = useState(false);
  const [bulkProgressText, setBulkProgressText] = useState('');
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const [analyzedVideo, setAnalyzedVideo] = useState<VideoPreview | null>(null);
  const [analyzedPlaylist, setAnalyzedPlaylist] = useState<PlaylistPreview | null>(null);

  // Playlist filters
  const [rangeStart, setRangeStart] = useState('');
  const [rangeEnd, setRangeEnd] = useState('');
  const [durationFilter, setDurationFilter] = useState<DurationFilterMode>('None');
  const [durationMinutes, setDurationMinutes] = useState('10');

  // Download options
  const [selectedMode, setSelectedMode] = useState<MediaMode>(settings.defaultMediaMode);
  const [selectedVideoFormat, setSelectedVideoFormat] = useState<VideoFormat>(settings.defaultVideoFormat);
  const [selectedVideoQuality, setSelectedVideoQuality] = useState<VideoQualityPreset>(settings.defaultVideoQuality);
  const [preferHighestFps, setPreferHighestFps] = useState(settings.preferHighestFps);
  const [selectedAudioFormat, setSelectedAudioFormat] = useState<AudioFormat>('Mp3');
  const [selectedAudioBitrate, setSelectedAudioBitrate] = useState<AudioBitratePreset>('Kbps320');
  const [selectedAudioLang, setSelectedAudioLang] = useState('');
  const [downloadSubtitles, setDownloadSubtitles] = useState(false);
  const [selectedSubtitleCode, setSelectedSubtitleCode] = useState('en');
  const [embedMetadata, setEmbedMetadata] = useState(true);
  const [embedThumbnail, setEmbedThumbnail] = useState(true);
  const [squareAlbumArt, setSquareAlbumArt] = useState(settings.squareAlbumArt);
  const [duplicateHandling, setDuplicateHandling] = useState<DuplicateHandlingMode>(settings.duplicateHandling);
  const [preservePlaylistOrdering, setPreservePlaylistOrdering] = useState(settings.preservePlaylistOrdering);
  const [outputFolder, setOutputFolder] = useState(settings.defaultDownloadDirectory);
  const [fileNameTemplate, setFileNameTemplate] = useState(settings.fileNameTemplate);

  const padClass = density === 'Compact' ? 'p-4' : 'p-6';
  const cardPad = density === 'Compact' ? 'p-4' : 'p-5';

  const hasAnyResult = Boolean(analyzedVideo || analyzedPlaylist);
  const showSplitLayout = isBulkMode || hasAnyResult;

  const videoQualityOptions = useMemo(() => {
    if (analyzedVideo) {
      const matching = analyzedVideo.availableVideoOptions.filter((o) => o.format === selectedVideoFormat);
      if (matching.length > 0) return matching;
    }
    return [
      { format: selectedVideoFormat, quality: 'BestAvailable' as VideoQualityPreset, label: 'Best Available', fps60Available: true },
      { format: selectedVideoFormat, quality: 'P2160' as VideoQualityPreset, label: '2160p (4K if available)', fps60Available: true },
      { format: selectedVideoFormat, quality: 'P1440' as VideoQualityPreset, label: '1440p (2K if available)', fps60Available: true },
      { format: selectedVideoFormat, quality: 'P1080' as VideoQualityPreset, label: '1080p (Full HD)', fps60Available: true },
      { format: selectedVideoFormat, quality: 'P720' as VideoQualityPreset, label: '720p (HD)', fps60Available: true },
      { format: selectedVideoFormat, quality: 'P480' as VideoQualityPreset, label: '480p', fps60Available: false },
      { format: selectedVideoFormat, quality: 'P360' as VideoQualityPreset, label: '360p', fps60Available: false },
    ];
  }, [analyzedVideo, selectedVideoFormat]);

  const showAudioBitratePicker =
    selectedMode === 'Audio' && !['Wav', 'Flac', 'SourceAudio'].includes(selectedAudioFormat);

  const audioQualityGuidance = useMemo(() => {
    const sourceKbps = analyzedVideo?.highestSourceAudioKbps ?? 160;
    if (selectedAudioFormat === 'SourceAudio') {
      return `Downloads the original ~${sourceKbps} kbps YouTube audio stream directly with zero lossy re-encoding.`;
    }
    if (selectedAudioFormat === 'Wav' || selectedAudioFormat === 'Flac') {
      return `Output: Lossless ${selectedAudioFormat.toUpperCase()} converted from ~${sourceKbps} kbps source stream.`;
    }
    const targetKbps =
      selectedAudioBitrate === 'Kbps320'
        ? 320
        : selectedAudioBitrate === 'Kbps256'
        ? 256
        : selectedAudioBitrate === 'Kbps192'
        ? 192
        : selectedAudioBitrate === 'Kbps128'
        ? 128
        : sourceKbps;
    return targetKbps > sourceKbps
      ? `Source stream is ~${sourceKbps} kbps; converting to ${targetKbps} kbps ${selectedAudioFormat.toUpperCase()} will not increase true source fidelity.`
      : `Source stream (~${sourceKbps} kbps) will be encoded to ${targetKbps} kbps ${selectedAudioFormat.toUpperCase()}.`;
  }, [analyzedVideo, selectedAudioFormat, selectedAudioBitrate]);

  const liveFilenamePreview = useMemo(() => {
    const sample = detectSampleFromVideoOrFallback(analyzedVideo);
    const title = analyzedVideo?.title ?? analyzedPlaylist?.videos[0]?.title ?? 'Daft Punk - Instant Crush';
    const channel = analyzedVideo?.channelName ?? analyzedPlaylist?.channelName ?? 'Daft Punk Official';
    const qualityStr =
      selectedMode === 'Video'
        ? selectedVideoQuality.replace('P', '') + (preferHighestFps ? 'p60' : 'p')
        : selectedAudioFormat === 'SourceAudio'
        ? 'SOURCE'
        : selectedAudioBitrate.replace('Kbps', '') + 'kbps';
    const formatStr = selectedMode === 'Video' ? selectedVideoFormat : selectedAudioFormat === 'SourceAudio' ? 'webm' : selectedAudioFormat;

    return previewRenderedFilename({
      template: fileNameTemplate,
      title,
      channel,
      artist: sample.artist,
      songTitle: sample.songTitle,
      genre: sample.genre,
      year: sample.year,
      playlistTitle: analyzedPlaylist?.title,
      playlistIndex: analyzedPlaylist ? 1 : undefined,
      preservePlaylistOrdering,
      quality: qualityStr,
      format: formatStr,
      videoId: analyzedVideo?.videoId ?? 'a5uQMwRMHcs',
    });
  }, [
    analyzedVideo,
    analyzedPlaylist,
    fileNameTemplate,
    selectedMode,
    selectedVideoQuality,
    preferHighestFps,
    selectedAudioFormat,
    selectedAudioBitrate,
    preservePlaylistOrdering,
  ]);

  const runAnalyze = (overrideUrl?: string) => {
    const target = (overrideUrl ?? urlInput).trim();
    setErrorMessage(null);
    if (!target) {
      setErrorMessage('Please paste a YouTube video, playlist, or channel URL.');
      return;
    }
    if (!target.includes('youtube.com') && !target.includes('youtu.be')) {
      setErrorMessage('Enter a valid YouTube link (youtube.com/watch, playlist, @channel, or youtu.be).');
      return;
    }

    setIsAnalyzing(true);
    setTimeout(() => {
      setIsAnalyzing(false);
      if (target.includes('playlist?list=')) {
        setAnalyzedVideo(null);
        setAnalyzedPlaylist({
          ...SAMPLE_PLAYLIST,
          videos: SAMPLE_PLAYLIST.videos.map((v) => ({ ...v, isSelected: true })),
        });
        setRangeStart('');
        setRangeEnd('');
        setDurationFilter('None');
      } else if (target.includes('@') || target.includes('/channel/') || target.includes('/c/')) {
        setAnalyzedVideo(null);
        setAnalyzedPlaylist({
          ...SAMPLE_CHANNEL_UPLOADS,
          videos: SAMPLE_CHANNEL_UPLOADS.videos.map((v) => ({ ...v, isSelected: true })),
        });
        setRangeStart('');
        setRangeEnd('');
        setDurationFilter('None');
      } else if (target.includes('tech4k')) {
        setAnalyzedPlaylist(null);
        setAnalyzedVideo(SAMPLE_VIDEO_TECH);
        setSelectedAudioLang('');
      } else {
        setAnalyzedPlaylist(null);
        setAnalyzedVideo(SAMPLE_VIDEO_MUSIC);
        setSelectedAudioLang('');
      }
    }, 350);
  };

  const applyPlaylistFilters = () => {
    if (!analyzedPlaylist) return;
    const start = parseInt(rangeStart.trim(), 10);
    const end = parseInt(rangeEnd.trim(), 10);
    const mins = parseFloat(durationMinutes.trim());

    setAnalyzedPlaylist({
      ...analyzedPlaylist,
      videos: analyzedPlaylist.videos.map((v) => {
        const matchesStart = Number.isNaN(start) || start <= 0 || v.index >= start;
        const matchesEnd = Number.isNaN(end) || end <= 0 || v.index <= end;
        let matchesDur = true;
        if (durationFilter === 'ShorterThanMinutes' && !Number.isNaN(mins) && mins > 0) {
          matchesDur = v.durationSeconds / 60 <= mins;
        } else if (durationFilter === 'LongerThanMinutes' && !Number.isNaN(mins) && mins > 0) {
          matchesDur = v.durationSeconds / 60 >= mins;
        }
        return { ...v, isSelected: matchesStart && matchesEnd && matchesDur };
      }),
    });
  };

  const resetPlaylistFilters = () => {
    setRangeStart('');
    setRangeEnd('');
    setDurationFilter('None');
    if (!analyzedPlaylist) return;
    setAnalyzedPlaylist({
      ...analyzedPlaylist,
      videos: analyzedPlaylist.videos.map((v) => ({ ...v, isSelected: true })),
    });
  };

  const togglePlaylistItem = (videoId: string) => {
    if (!analyzedPlaylist) return;
    setAnalyzedPlaylist({
      ...analyzedPlaylist,
      videos: analyzedPlaylist.videos.map((v) =>
        v.videoId === videoId ? { ...v, isSelected: !v.isSelected } : v
      ),
    });
  };

  const handleAddToQueue = () => {
    setErrorMessage(null);
    const formatLabel =
      selectedMode === 'Video'
        ? selectedVideoFormat.toUpperCase()
        : selectedAudioFormat === 'SourceAudio'
        ? 'SOURCE'
        : selectedAudioFormat.toUpperCase();
    const qualityLabel =
      selectedMode === 'Video'
        ? `${selectedVideoQuality.replace('P', '')}p${preferHighestFps ? '60' : ''}`
        : selectedAudioFormat === 'Wav' || selectedAudioFormat === 'Flac'
        ? 'Lossless'
        : selectedAudioFormat === 'SourceAudio'
        ? 'Original'
        : `${selectedAudioBitrate.replace('Kbps', '')} kbps${squareAlbumArt && embedThumbnail ? ' · 1:1 Cover' : ''}`;

    if (analyzedVideo) {
      const task: DownloadTaskItem = {
        id: `task-${Date.now()}`,
        videoId: analyzedVideo.videoId,
        sourceUrl: analyzedVideo.url,
        title: analyzedVideo.title,
        channelName: analyzedVideo.channelName,
        thumbTheme: analyzedVideo.thumbTheme,
        formatLabel,
        qualityLabel,
        status: 'Queued',
        statusDetail: 'Waiting in queue slot...',
        progressPercentage: 0,
        downloadedBytes: 0,
        totalBytes: selectedMode === 'Video' ? 142_000_000 : 11_400_000,
        bytesPerSecond: 0,
        estimatedRemainingSeconds: 0,
        outputPath: `${outputFolder}\\${liveFilenamePreview}`,
        mode: selectedMode,
        category: selectedMode === 'Video' ? 'Videos' : 'Audio',
      };
      onQueueTasks([task], true);
      return;
    }

    if (analyzedPlaylist) {
      const selected = analyzedPlaylist.videos.filter((v) => v.isSelected);
      if (selected.length === 0) {
        setErrorMessage('Select at least one video from the playlist to add to the queue.');
        return;
      }

      const tasks: DownloadTaskItem[] = selected.map((entry, idx) => ({
        id: `task-${Date.now()}-${idx}`,
        videoId: entry.videoId,
        sourceUrl: entry.url,
        title: entry.title,
        channelName: entry.channelName,
        thumbTheme: entry.thumbTheme,
        formatLabel,
        qualityLabel,
        status: 'Queued',
        statusDetail: 'Waiting in queue slot...',
        progressPercentage: 0,
        downloadedBytes: 0,
        totalBytes: selectedMode === 'Video' ? 118_000_000 : 9_600_000,
        bytesPerSecond: 0,
        estimatedRemainingSeconds: 0,
        outputPath: `${outputFolder}\\${preservePlaylistOrdering ? String(entry.index).padStart(3, '0') + ' - ' : ''}${entry.title}.${formatLabel.toLowerCase()}`,
        mode: selectedMode,
        category: 'Playlists',
      }));
      onQueueTasks(tasks, true);
    }
  };

  const handleBulkQueue = () => {
    setErrorMessage(null);
    const lines = bulkUrlInput
      .split(/\r?\n/)
      .map((l) => l.trim())
      .filter(Boolean);

    const uniqueValid = Array.from(
      new Set(lines.filter((l) => l.includes('youtube.com') || l.includes('youtu.be')))
    );

    if (uniqueValid.length === 0) {
      setErrorMessage('Paste one or more valid YouTube video, playlist, or channel URLs (one per line).');
      return;
    }

    setIsAnalyzing(true);
    setBulkProgressText(`Resolving link 1 of ${uniqueValid.length}...`);

    setTimeout(() => {
      setIsAnalyzing(false);
      setBulkProgressText('');
      const formatLabel =
        selectedMode === 'Video'
          ? selectedVideoFormat.toUpperCase()
          : selectedAudioFormat === 'SourceAudio'
          ? 'SOURCE'
          : selectedAudioFormat.toUpperCase();
      const qualityLabel =
        selectedMode === 'Video'
          ? `${selectedVideoQuality.replace('P', '')}p`
          : `${selectedAudioBitrate.replace('Kbps', '')} kbps`;

      const tasks: DownloadTaskItem[] = uniqueValid.map((link, idx) => ({
        id: `bulk-${Date.now()}-${idx}`,
        videoId: `bulk_${idx + 1}`,
        sourceUrl: link,
        title:
          link.includes('a5uQMwRMHcs')
            ? SAMPLE_VIDEO_MUSIC.title
            : link.includes('tech4k')
            ? SAMPLE_VIDEO_TECH.title
            : `Bulk Queued Media #${idx + 1} (${link.split('/').pop() || 'video'})`,
        channelName: idx === 0 ? 'Daft Punk Official' : 'Batch Link Import',
        thumbTheme: idx % 2 === 0 ? 'synth' : 'tech',
        formatLabel,
        qualityLabel,
        status: 'Queued',
        statusDetail: 'Waiting in queue slot...',
        progressPercentage: 0,
        downloadedBytes: 0,
        totalBytes: selectedMode === 'Video' ? 128_000_000 : 10_200_000,
        bytesPerSecond: 0,
        estimatedRemainingSeconds: 0,
        outputPath: `${outputFolder}\\Bulk_Item_${idx + 1}.${formatLabel.toLowerCase()}`,
        mode: selectedMode,
        category: selectedMode === 'Video' ? 'Videos' : 'Audio',
      }));

      onQueueTasks(tasks, true);
    }, 550);
  };

  const selectedCount = analyzedPlaylist?.videos.filter((v) => v.isSelected).length ?? 0;

  return (
    <div className={`flex-1 overflow-y-auto sv-scroll ${padClass}`}>
      <div className="space-y-4">
        {/* URL Input Card */}
        <div
          className={`rounded-[10px] border ${cardPad}`}
          style={{
            backgroundColor: 'var(--sv-card-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <div className="flex flex-wrap items-center justify-between gap-3 mb-3">
            <h2 className="text-[15px] font-semibold">{strings.NewDownload_Prompt}</h2>
            <div className="flex items-center gap-1.5">
              <button
                type="button"
                onClick={() => setIsBulkMode(false)}
                className="px-3 py-1.5 rounded-[8px] text-[12.5px] font-medium cursor-pointer transition-colors whitespace-nowrap"
                style={{
                  backgroundColor: !isBulkMode ? 'var(--sv-accent-soft)' : 'transparent',
                  color: !isBulkMode ? 'var(--sv-accent-secondary)' : 'var(--sv-text-secondary)',
                }}
              >
                Single / Playlist
              </button>
              <button
                type="button"
                onClick={() => setIsBulkMode(true)}
                className="px-3 py-1.5 rounded-[8px] text-[12.5px] font-medium cursor-pointer transition-colors whitespace-nowrap"
                style={{
                  backgroundColor: isBulkMode ? 'var(--sv-accent-soft)' : 'transparent',
                  color: isBulkMode ? 'var(--sv-accent-secondary)' : 'var(--sv-text-secondary)',
                }}
              >
                Bulk Multi-URL
              </button>
            </div>
          </div>

          {!isBulkMode ? (
            <>
              <div className="flex flex-wrap sm:flex-nowrap items-center gap-2.5">
                <input
                  type="text"
                  value={urlInput}
                  onChange={(e) => setUrlInput(e.target.value)}
                  onKeyDown={(e) => e.key === 'Enter' && runAnalyze()}
                  placeholder="https://www.youtube.com/watch?v=... | playlist | @channel"
                  className="flex-1 min-w-[200px] h-[42px] px-3.5 rounded-[8px] border text-[13.5px] outline-none focus:ring-2"
                  style={{
                    backgroundColor: 'var(--sv-input-bg)',
                    borderColor: 'var(--sv-border)',
                    color: 'var(--sv-text-primary)',
                  }}
                />
                <button
                  type="button"
                  disabled={isAnalyzing}
                  onClick={() => runAnalyze()}
                  className="h-[42px] px-5 rounded-[8px] text-[13.5px] font-semibold text-white inline-flex items-center gap-2 cursor-pointer disabled:opacity-60 whitespace-nowrap"
                  style={{ backgroundColor: 'var(--sv-accent)' }}
                >
                  {isAnalyzing && <Loader2 className="w-4 h-4 animate-spin" />}
                  <span>{strings.Action_Analyze}</span>
                </button>
              </div>

              {/* Quick Test Sample Presets */}
              <div className="flex flex-wrap items-center gap-2 mt-2.5 text-[11.5px]">
                <span style={{ color: 'var(--sv-text-secondary)' }}>Quick test links:</span>
                <button
                  type="button"
                  onClick={() => {
                    setUrlInput(SAMPLE_VIDEO_MUSIC.url);
                    runAnalyze(SAMPLE_VIDEO_MUSIC.url);
                  }}
                  className="px-2 py-1 rounded-[6px] border cursor-pointer hover:opacity-80"
                  style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
                >
                  Music Video (Multi-Audio)
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setUrlInput(SAMPLE_VIDEO_TECH.url);
                    runAnalyze(SAMPLE_VIDEO_TECH.url);
                  }}
                  className="px-2 py-1 rounded-[6px] border cursor-pointer hover:opacity-80"
                  style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
                >
                  4K60 Video
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setUrlInput(SAMPLE_PLAYLIST.url);
                    runAnalyze(SAMPLE_PLAYLIST.url);
                  }}
                  className="px-2 py-1 rounded-[6px] border cursor-pointer hover:opacity-80"
                  style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
                >
                  8-Track Playlist (Filters)
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setUrlInput(SAMPLE_CHANNEL_UPLOADS.url);
                    runAnalyze(SAMPLE_CHANNEL_UPLOADS.url);
                  }}
                  className="px-2 py-1 rounded-[6px] border cursor-pointer hover:opacity-80"
                  style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
                >
                  Channel @Handle
                </button>
              </div>
            </>
          ) : (
            <div className="space-y-2.5">
              <textarea
                value={bulkUrlInput}
                onChange={(e) => setBulkUrlInput(e.target.value)}
                rows={4}
                placeholder="Paste multiple video, playlist, or channel URLs (one per line)"
                className="w-full p-3 rounded-[8px] border text-[13px] font-mono-tabular outline-none resize-y"
                style={{
                  backgroundColor: 'var(--sv-input-bg)',
                  borderColor: 'var(--sv-border)',
                  color: 'var(--sv-text-primary)',
                }}
              />
              <div className="flex items-center justify-between gap-3">
                <span className="text-[12.5px]" style={{ color: 'var(--sv-accent-secondary)' }}>
                  {bulkProgressText}
                </span>
                <button
                  type="button"
                  disabled={isAnalyzing}
                  onClick={handleBulkQueue}
                  className="px-4 py-2 rounded-[8px] text-[13px] font-semibold text-white inline-flex items-center gap-2 cursor-pointer disabled:opacity-60 whitespace-nowrap"
                  style={{ backgroundColor: 'var(--sv-accent)' }}
                >
                  {isAnalyzing && <Loader2 className="w-4 h-4 animate-spin" />}
                  <span>Analyze & Queue All</span>
                </button>
              </div>
            </div>
          )}

          <p className="text-[12px] mt-2" style={{ color: 'var(--sv-text-secondary)' }}>
            Supports single videos, playlists, channel URLs (@handle, /channel/, /c/), or multi-link bulk batches using the Download Options below.
          </p>

          {errorMessage && (
            <div
              className="mt-3 rounded-[8px] border px-3 py-2 text-[12.5px]"
              style={{
                backgroundColor: 'rgba(239, 68, 68, 0.12)',
                borderColor: 'var(--sv-danger)',
                color: 'var(--sv-danger)',
              }}
            >
              {errorMessage}
            </div>
          )}
        </div>

        {/* Empty Guidance State */}
        {!isBulkMode && !hasAnyResult && (
          <div
            className="rounded-[10px] border p-8 flex flex-col items-center text-center"
            style={{
              backgroundColor: 'var(--sv-card-bg)',
              borderColor: 'var(--sv-border)',
            }}
          >
            <Search className="w-8 h-8 mb-3 opacity-65" style={{ color: 'var(--sv-text-secondary)' }} />
            <div className="text-[15px] font-semibold">Paste a URL and click Analyze</div>
            <p className="text-[13px] mt-1.5 max-w-xl" style={{ color: 'var(--sv-text-secondary)' }}>
              Available video resolutions, audio languages, subtitles, playlist range/duration filters, and metadata options will appear here.
            </p>
          </div>
        )}

        {/* Analyzed Result & Options Split */}
        {showSplitLayout && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
            {/* Left Column (1.2 ratio -> 7 cols) */}
            <div className="lg:col-span-7 space-y-4">
              {!isBulkMode && analyzedVideo && (
                <div
                  className={`rounded-[10px] border ${cardPad} space-y-3`}
                  style={{
                    backgroundColor: 'var(--sv-card-bg)',
                    borderColor: 'var(--sv-border)',
                  }}
                >
                  <div className="relative h-[210px] rounded-[8px] overflow-hidden">
                    <MediaThumb
                      theme={analyzedVideo.thumbTheme}
                      squareArt={embedThumbnail && squareAlbumArt && selectedMode === 'Audio'}
                      className="w-full h-full"
                    />
                    <span
                      className="absolute bottom-2.5 right-2.5 px-2 py-1 rounded-[6px] text-[12px] font-semibold text-white tabular-nums"
                      style={{ backgroundColor: 'rgba(16, 17, 20, 0.85)' }}
                    >
                      {formatDuration(analyzedVideo.durationSeconds)}
                    </span>
                  </div>

                  <div>
                    <h3 className="text-[16px] font-bold leading-snug">{analyzedVideo.title}</h3>
                    <div className="flex items-center gap-2 text-[13px] mt-1.5">
                      <span className="font-semibold" style={{ color: 'var(--sv-accent-secondary)' }}>
                        {analyzedVideo.channelName}
                      </span>
                      <span style={{ color: 'var(--sv-text-secondary)' }}>·</span>
                      <span className="tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                        {analyzedVideo.uploadDateText}
                      </span>
                    </div>
                  </div>

                  <p className="text-[12.5px] leading-relaxed" style={{ color: 'var(--sv-text-secondary)' }}>
                    {analyzedVideo.descriptionPreview}
                  </p>

                  <div
                    className="rounded-[6px] px-3 py-2 text-[12px]"
                    style={{
                      backgroundColor: 'var(--sv-card-elevated)',
                      color: 'var(--sv-text-secondary)',
                    }}
                  >
                    {analyzedVideo.sourceAudioSummary}
                  </div>
                </div>
              )}

              {!isBulkMode && analyzedPlaylist && (
                <div
                  className={`rounded-[10px] border ${cardPad} space-y-3`}
                  style={{
                    backgroundColor: 'var(--sv-card-bg)',
                    borderColor: 'var(--sv-border)',
                  }}
                >
                  <div className="flex items-center gap-3">
                    <div className="w-[120px] h-[68px] rounded-[8px] overflow-hidden shrink-0">
                      <MediaThumb theme={analyzedPlaylist.thumbTheme} className="w-full h-full" />
                    </div>
                    <div className="min-w-0">
                      <h3 className="text-[15.5px] font-bold leading-snug">{analyzedPlaylist.title}</h3>
                      <div className="text-[13px] mt-0.5" style={{ color: 'var(--sv-accent-secondary)' }}>
                        {analyzedPlaylist.channelName}
                      </div>
                      <div className="text-[12px] mt-0.5 tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                        {selectedCount} / {analyzedPlaylist.videos.length} selected
                      </div>
                    </div>
                  </div>

                  {/* Playlist Range & Duration Filter Bar */}
                  <div
                    className="rounded-[8px] p-2.5 flex flex-wrap items-center gap-2 text-[12px]"
                    style={{ backgroundColor: 'var(--sv-card-elevated)' }}
                  >
                    <span style={{ color: 'var(--sv-text-secondary)' }}>Range #</span>
                    <input
                      type="number"
                      min={1}
                      value={rangeStart}
                      onChange={(e) => setRangeStart(e.target.value)}
                      placeholder="1"
                      className="w-14 px-2 py-1 rounded-[6px] border text-[12px] tabular-nums"
                      style={{
                        backgroundColor: 'var(--sv-input-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    />
                    <span style={{ color: 'var(--sv-text-secondary)' }}>to</span>
                    <input
                      type="number"
                      min={1}
                      value={rangeEnd}
                      onChange={(e) => setRangeEnd(e.target.value)}
                      placeholder="End"
                      className="w-14 px-2 py-1 rounded-[6px] border text-[12px] tabular-nums"
                      style={{
                        backgroundColor: 'var(--sv-input-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    />

                    <span className="ml-1" style={{ color: 'var(--sv-text-secondary)' }}>
                      Duration
                    </span>
                    <select
                      value={durationFilter}
                      onChange={(e) => setDurationFilter(e.target.value as DurationFilterMode)}
                      className="px-2 py-1 rounded-[6px] border text-[12px]"
                      style={{
                        backgroundColor: 'var(--sv-input-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      <option value="None">No limit</option>
                      <option value="ShorterThanMinutes">Shorter than</option>
                      <option value="LongerThanMinutes">Longer than</option>
                    </select>
                    <input
                      type="number"
                      min={1}
                      value={durationMinutes}
                      onChange={(e) => setDurationMinutes(e.target.value)}
                      className="w-14 px-2 py-1 rounded-[6px] border text-[12px] tabular-nums"
                      style={{
                        backgroundColor: 'var(--sv-input-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    />
                    <span style={{ color: 'var(--sv-text-secondary)' }}>min</span>

                    <button
                      type="button"
                      onClick={applyPlaylistFilters}
                      className="px-2.5 py-1 rounded-[6px] border font-medium cursor-pointer hover:opacity-80"
                      style={{
                        backgroundColor: 'var(--sv-card-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      Apply
                    </button>
                    <button
                      type="button"
                      onClick={resetPlaylistFilters}
                      className="px-2.5 py-1 rounded-[6px] border font-medium cursor-pointer hover:opacity-80"
                      style={{
                        backgroundColor: 'var(--sv-card-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      Reset
                    </button>
                  </div>

                  {/* Select / Deselect All */}
                  <div className="flex items-center gap-2">
                    <button
                      type="button"
                      onClick={() =>
                        setAnalyzedPlaylist({
                          ...analyzedPlaylist,
                          videos: analyzedPlaylist.videos.map((v) => ({ ...v, isSelected: true })),
                        })
                      }
                      className="px-3 py-1 rounded-[6px] border text-[12px] font-medium cursor-pointer"
                      style={{
                        backgroundColor: 'var(--sv-card-elevated)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      Select All
                    </button>
                    <button
                      type="button"
                      onClick={() =>
                        setAnalyzedPlaylist({
                          ...analyzedPlaylist,
                          videos: analyzedPlaylist.videos.map((v) => ({ ...v, isSelected: false })),
                        })
                      }
                      className="px-3 py-1 rounded-[6px] border text-[12px] font-medium cursor-pointer"
                      style={{
                        backgroundColor: 'var(--sv-card-elevated)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      Deselect All
                    </button>
                  </div>

                  {/* Playlist Video List */}
                  <div className="max-h-[380px] overflow-y-auto sv-scroll space-y-2 pr-1">
                    {analyzedPlaylist.videos.map((entry) => (
                      <label
                        key={entry.videoId}
                        className="flex items-center gap-2.5 p-2 rounded-[8px] cursor-pointer"
                        style={{ backgroundColor: 'var(--sv-card-elevated)' }}
                      >
                        <input
                          type="checkbox"
                          checked={entry.isSelected}
                          onChange={() => togglePlaylistItem(entry.videoId)}
                          className="w-4 h-4 accent-[var(--sv-accent)] shrink-0"
                        />
                        <div className="w-[70px] h-[40px] rounded-[5px] overflow-hidden shrink-0">
                          <MediaThumb theme={entry.thumbTheme} className="w-full h-full" />
                        </div>
                        <div className="flex-1 min-w-0">
                          <div className="text-[12.5px] font-medium truncate">{entry.title}</div>
                          <div className="text-[11.5px] tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                            #{entry.index} · {entry.channelName}
                          </div>
                        </div>
                        <span
                          className="text-[12px] tabular-nums shrink-0"
                          style={{ color: 'var(--sv-text-secondary)' }}
                        >
                          {formatDuration(entry.durationSeconds)}
                        </span>
                      </label>
                    ))}
                  </div>
                </div>
              )}

              {isBulkMode && (
                <div
                  className={`rounded-[10px] border ${cardPad} space-y-3`}
                  style={{
                    backgroundColor: 'var(--sv-card-bg)',
                    borderColor: 'var(--sv-border)',
                  }}
                >
                  <h3 className="text-[15.5px] font-semibold">Bulk Batch Queue Mode</h3>
                  <p className="text-[13px]" style={{ color: 'var(--sv-text-secondary)' }}>
                    Configure your preferred format, quality, naming template, and duplicate handling on the right, then click Analyze & Queue All above.
                  </p>
                  <div
                    className="rounded-[8px] p-3.5 space-y-1.5 text-[12px]"
                    style={{ backgroundColor: 'var(--sv-card-elevated)' }}
                  >
                    <div className="font-semibold text-[12.5px]">Smart Features Active in Bulk Mode:</div>
                    <div style={{ color: 'var(--sv-text-secondary)' }}>
                      • Mix single video links, playlist links, and channel handles together
                    </div>
                    <div style={{ color: 'var(--sv-text-secondary)' }}>
                      • Duplicate URLs in the batch are automatically deduplicated
                    </div>
                    <div style={{ color: 'var(--sv-text-secondary)' }}>
                      • Drag & drop URLs directly into the text box above
                    </div>
                    <div style={{ color: 'var(--sv-text-secondary)' }}>
                      • Smart music tagging extracts artist, song title, album & genre
                    </div>
                  </div>
                </div>
              )}
            </div>

            {/* Right Column: Download Options (1.0 ratio -> 5 cols) */}
            <div
              className={`lg:col-span-5 rounded-[10px] border ${cardPad} space-y-3`}
              style={{
                backgroundColor: 'var(--sv-card-bg)',
                borderColor: 'var(--sv-border)',
              }}
            >
              <h3 className="text-[15.5px] font-semibold">{strings.NewDownload_Options}</h3>

              {/* Mode Switch */}
              <div className="grid grid-cols-2 gap-2">
                <button
                  type="button"
                  onClick={() => setSelectedMode('Video')}
                  className="py-2 rounded-[8px] text-[13px] font-semibold cursor-pointer transition-colors"
                  style={{
                    backgroundColor: selectedMode === 'Video' ? 'var(--sv-accent-soft)' : 'var(--sv-card-elevated)',
                    color: selectedMode === 'Video' ? 'var(--sv-accent-secondary)' : 'var(--sv-text-secondary)',
                  }}
                >
                  Video
                </button>
                <button
                  type="button"
                  onClick={() => setSelectedMode('Audio')}
                  className="py-2 rounded-[8px] text-[13px] font-semibold cursor-pointer transition-colors"
                  style={{
                    backgroundColor: selectedMode === 'Audio' ? 'var(--sv-accent-soft)' : 'var(--sv-card-elevated)',
                    color: selectedMode === 'Audio' ? 'var(--sv-accent-secondary)' : 'var(--sv-text-secondary)',
                  }}
                >
                  Audio Only
                </button>
              </div>

              {selectedMode === 'Video' ? (
                <div className="space-y-2.5">
                  <div>
                    <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                      Container Format
                    </label>
                    <select
                      value={selectedVideoFormat}
                      onChange={(e) => setSelectedVideoFormat(e.target.value as VideoFormat)}
                      className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                      style={{
                        backgroundColor: 'var(--sv-input-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      {VIDEO_FORMATS.map((f) => (
                        <option key={f} value={f}>
                          {f.toUpperCase()}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div>
                    <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                      Video Quality
                    </label>
                    <select
                      value={selectedVideoQuality}
                      onChange={(e) => setSelectedVideoQuality(e.target.value as VideoQualityPreset)}
                      className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                      style={{
                        backgroundColor: 'var(--sv-input-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      {videoQualityOptions.map((opt) => (
                        <option key={opt.quality} value={opt.quality}>
                          {opt.label}
                        </option>
                      ))}
                    </select>
                  </div>

                  <label className="flex items-center gap-2 text-[12.5px] cursor-pointer">
                    <input
                      type="checkbox"
                      checked={preferHighestFps}
                      onChange={(e) => setPreferHighestFps(e.target.checked)}
                      className="w-4 h-4 accent-[var(--sv-accent)]"
                    />
                    <span>Prefer highest frame rate (60fps when available)</span>
                  </label>
                </div>
              ) : (
                <div className="space-y-2.5">
                  <div>
                    <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                      Audio Format
                    </label>
                    <select
                      value={selectedAudioFormat}
                      onChange={(e) => setSelectedAudioFormat(e.target.value as AudioFormat)}
                      className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                      style={{
                        backgroundColor: 'var(--sv-input-bg)',
                        borderColor: 'var(--sv-border)',
                      }}
                    >
                      {AUDIO_FORMATS.map((f) => (
                        <option key={f} value={f}>
                          {f === 'SourceAudio' ? 'SourceAudio (Untouched Original)' : f.toUpperCase()}
                        </option>
                      ))}
                    </select>
                  </div>

                  {showAudioBitratePicker && (
                    <div>
                      <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                        Target Output Quality
                      </label>
                      <select
                        value={selectedAudioBitrate}
                        onChange={(e) => setSelectedAudioBitrate(e.target.value as AudioBitratePreset)}
                        className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                        style={{
                          backgroundColor: 'var(--sv-input-bg)',
                          borderColor: 'var(--sv-border)',
                        }}
                      >
                        {AUDIO_BITRATES.map((b) => (
                          <option key={b} value={b}>
                            {b === 'BestAvailable' ? 'Best Available' : `${b.replace('Kbps', '')} kbps`}
                          </option>
                        ))}
                      </select>
                    </div>
                  )}

                  <div
                    className="rounded-[6px] px-3 py-2 text-[11.5px]"
                    style={{
                      backgroundColor: 'var(--sv-accent-soft)',
                      color: 'var(--sv-accent-secondary)',
                    }}
                  >
                    {audioQualityGuidance}
                  </div>
                </div>
              )}

              {/* Multi-Audio Language Picker */}
              {analyzedVideo && analyzedVideo.availableAudioLanguages.length > 1 && (
                <div>
                  <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                    Audio Track Language
                  </label>
                  <select
                    value={selectedAudioLang}
                    onChange={(e) => setSelectedAudioLang(e.target.value)}
                    className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                    style={{
                      backgroundColor: 'var(--sv-input-bg)',
                      borderColor: 'var(--sv-border)',
                    }}
                  >
                    {analyzedVideo.availableAudioLanguages.map((lang) => (
                      <option key={lang.code || 'default'} value={lang.code}>
                        {lang.displayName}
                      </option>
                    ))}
                  </select>
                </div>
              )}

              {/* Subtitles & Tagging */}
              <div className="space-y-2 pt-1">
                <label className="flex items-center gap-2 text-[12.5px] cursor-pointer">
                  <input
                    type="checkbox"
                    checked={downloadSubtitles}
                    onChange={(e) => setDownloadSubtitles(e.target.checked)}
                    className="w-4 h-4 accent-[var(--sv-accent)]"
                  />
                  <span>Download subtitles when available</span>
                </label>

                {downloadSubtitles && (
                  <select
                    value={selectedSubtitleCode}
                    onChange={(e) => setSelectedSubtitleCode(e.target.value)}
                    className="w-full px-3 py-1.5 rounded-[8px] border text-[12.5px]"
                    style={{
                      backgroundColor: 'var(--sv-input-bg)',
                      borderColor: 'var(--sv-border)',
                    }}
                  >
                    {(analyzedVideo?.availableSubtitles ?? [{ languageCode: 'en', displayName: 'English' }]).map((sub) => (
                      <option key={sub.languageCode} value={sub.languageCode}>
                        {sub.displayName}
                      </option>
                    ))}
                  </select>
                )}

                <label className="flex items-center gap-2 text-[12.5px] cursor-pointer">
                  <input
                    type="checkbox"
                    checked={embedMetadata}
                    onChange={(e) => setEmbedMetadata(e.target.checked)}
                    className="w-4 h-4 accent-[var(--sv-accent)]"
                  />
                  <span>Embed smart metadata (title, artist, album, genre)</span>
                </label>

                <label className="flex items-center gap-2 text-[12.5px] cursor-pointer">
                  <input
                    type="checkbox"
                    checked={embedThumbnail}
                    onChange={(e) => setEmbedThumbnail(e.target.checked)}
                    className="w-4 h-4 accent-[var(--sv-accent)]"
                  />
                  <span>Embed cover thumbnail when supported</span>
                </label>

                {embedThumbnail && (
                  <label className="flex items-center gap-2 text-[12.5px] pl-5 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={squareAlbumArt}
                      onChange={(e) => setSquareAlbumArt(e.target.checked)}
                      className="w-4 h-4 accent-[var(--sv-accent)]"
                    />
                    <span>Crop cover art to 1:1 square for music</span>
                  </label>
                )}
              </div>

              {/* Duplicate Handling */}
              <div>
                <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                  When Output File Exists
                </label>
                <select
                  value={duplicateHandling}
                  onChange={(e) => setDuplicateHandling(e.target.value as DuplicateHandlingMode)}
                  className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                  style={{
                    backgroundColor: 'var(--sv-input-bg)',
                    borderColor: 'var(--sv-border)',
                  }}
                >
                  {DUPLICATE_MODES.map((m) => (
                    <option key={m} value={m}>
                      {m}
                    </option>
                  ))}
                </select>
              </div>

              <label className="flex items-center gap-2 text-[12.5px] cursor-pointer">
                <input
                  type="checkbox"
                  checked={preservePlaylistOrdering}
                  onChange={(e) => setPreservePlaylistOrdering(e.target.checked)}
                  className="w-4 h-4 accent-[var(--sv-accent)]"
                />
                <span>Preserve playlist ordering (001 - Title)</span>
              </label>

              {/* Output Folder */}
              <div>
                <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                  Output Folder
                </label>
                <div className="flex items-center gap-2">
                  <input
                    type="text"
                    value={outputFolder}
                    onChange={(e) => setOutputFolder(e.target.value)}
                    className="flex-1 min-w-0 px-3 py-2 rounded-[8px] border text-[12.5px]"
                    style={{
                      backgroundColor: 'var(--sv-input-bg)',
                      borderColor: 'var(--sv-border)',
                    }}
                  />
                  <button
                    type="button"
                    onClick={() => onToast(`Folder browser opens at ${outputFolder}`)}
                    className="px-3 py-2 rounded-[8px] border text-[12.5px] font-medium inline-flex items-center gap-1.5 cursor-pointer shrink-0"
                    style={{
                      backgroundColor: 'var(--sv-card-elevated)',
                      borderColor: 'var(--sv-border)',
                    }}
                  >
                    <Folder className="w-3.5 h-3.5" />
                    <span>Browse</span>
                  </button>
                </div>
              </div>

              {/* Filename Template + Live Preview */}
              <div>
                <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                  Filename Template ({'{title}'}, {'{artist}'}, {'{songtitle}'}, {'{playlist}'}, {'{index}'}, {'{quality}'})
                </label>
                <input
                  type="text"
                  value={fileNameTemplate}
                  onChange={(e) => setFileNameTemplate(e.target.value)}
                  className="w-full px-3 py-2 rounded-[8px] border text-[12.5px] font-mono-tabular"
                  style={{
                    backgroundColor: 'var(--sv-input-bg)',
                    borderColor: 'var(--sv-border)',
                  }}
                />
                <div className="text-[11.5px] mt-1.5 truncate" style={{ color: 'var(--sv-text-secondary)' }}>
                  Output preview: <span className="font-mono-tabular">{liveFilenamePreview}</span>
                </div>
              </div>

              {!isBulkMode && (
                <button
                  type="button"
                  onClick={handleAddToQueue}
                  className="w-full h-[42px] rounded-[8px] text-[13.5px] font-semibold text-white cursor-pointer transition-opacity hover:opacity-90"
                  style={{ backgroundColor: 'var(--sv-accent)' }}
                >
                  {strings.Action_AddToQueue}
                </button>
              )}
            </div>
          </div>
        )}
      </div>
    </div>
  );
};
