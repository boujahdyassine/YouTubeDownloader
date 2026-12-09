export type AppPage =
  | 'Dashboard'
  | 'NewDownload'
  | 'DownloadQueue'
  | 'DownloadHistory'
  | 'Library'
  | 'Settings'
  | 'About';

export type AppThemeMode = 'Dark' | 'Light';
export type LayoutDensity = 'Comfortable' | 'Compact';
export type AppLanguage = 'English' | 'French' | 'Arabic';

export type MediaMode = 'Video' | 'Audio';
export type VideoFormat = 'Mp4' | 'Mkv' | 'WebM';
export type VideoQualityPreset =
  | 'BestAvailable'
  | 'P2160'
  | 'P1440'
  | 'P1080'
  | 'P720'
  | 'P480'
  | 'P360'
  | 'LowestAvailable';

export type AudioFormat =
  | 'Mp3'
  | 'M4a'
  | 'Opus'
  | 'Aac'
  | 'Ogg'
  | 'Wav'
  | 'Flac'
  | 'SourceAudio';

export type AudioBitratePreset =
  | 'BestAvailable'
  | 'Kbps320'
  | 'Kbps256'
  | 'Kbps192'
  | 'Kbps128';

export type DuplicateHandlingMode = 'Rename' | 'Skip' | 'Overwrite';
export type DurationFilterMode = 'None' | 'ShorterThanMinutes' | 'LongerThanMinutes';

export type DownloadStatus =
  | 'Queued'
  | 'Fetching'
  | 'Downloading'
  | 'Converting'
  | 'Tagging'
  | 'Paused'
  | 'Completed'
  | 'Failed'
  | 'Cancelled';

export type ThumbTheme = 'synth' | 'tech' | 'music' | 'podcast' | 'cinema' | 'nature';

export interface VideoQualityOption {
  format: VideoFormat;
  quality: VideoQualityPreset;
  label: string;
  fps60Available: boolean;
}

export interface AudioLanguageOption {
  code: string;
  displayName: string;
  isDefault?: boolean;
}

export interface SubtitleTrackOption {
  languageCode: string;
  displayName: string;
}

export interface VideoPreview {
  videoId: string;
  url: string;
  title: string;
  channelName: string;
  uploadDateText: string;
  durationSeconds: number;
  descriptionPreview: string;
  thumbTheme: ThumbTheme;
  highestSourceAudioKbps: number;
  sourceAudioSummary: string;
  availableVideoOptions: VideoQualityOption[];
  availableAudioLanguages: AudioLanguageOption[];
  availableSubtitles: SubtitleTrackOption[];
  parsedArtist?: string;
  parsedSongTitle?: string;
  parsedGenre?: string;
  parsedYear?: string;
}

export interface PlaylistVideoEntry {
  videoId: string;
  url: string;
  index: number;
  title: string;
  channelName: string;
  durationSeconds: number;
  thumbTheme: ThumbTheme;
  isSelected: boolean;
}

export interface PlaylistPreview {
  playlistId: string;
  url: string;
  title: string;
  channelName: string;
  thumbTheme: ThumbTheme;
  isChannel?: boolean;
  videos: PlaylistVideoEntry[];
}

export interface DownloadTaskItem {
  id: string;
  videoId: string;
  sourceUrl: string;
  title: string;
  channelName: string;
  thumbTheme: ThumbTheme;
  formatLabel: string;
  qualityLabel: string;
  status: DownloadStatus;
  statusDetail: string;
  progressPercentage: number;
  downloadedBytes: number;
  totalBytes: number;
  bytesPerSecond: number;
  estimatedRemainingSeconds: number;
  errorMessage?: string;
  outputPath: string;
  mode: MediaMode;
  category: 'Videos' | 'Audio' | 'Playlists';
}

export interface HistoryEntry {
  id: string;
  title: string;
  channelName: string;
  thumbTheme: ThumbTheme;
  format: string;
  quality: string;
  fileSizeBytes: number;
  status: 'Completed' | 'Failed' | 'Cancelled';
  timestamp: string;
  errorMessage?: string;
  sourceUrl: string;
}

export interface LibraryItem {
  id: string;
  fileName: string;
  category: 'Videos' | 'Audio' | 'Playlists';
  format: string;
  fileSizeBytes: number;
  downloadedAt: string;
  thumbTheme: ThumbTheme;
  isSquareArt?: boolean;
  durationSeconds: number;
}

export interface AppSettings {
  language: AppLanguage;
  launchAtStartup: boolean;
  minimizeToTray: boolean;
  enableNotifications: boolean;
  confirmBeforeDelete: boolean;
  confirmBeforeExit: boolean;
  openDestinationFolderOnFinish: boolean;
  defaultDownloadDirectory: string;
  defaultMediaMode: MediaMode;
  defaultVideoFormat: VideoFormat;
  defaultVideoQuality: VideoQualityPreset;
  preferHighestFps: boolean;
  maxSimultaneousDownloads: number;
  maxConcurrentConversions: number;
  automaticRetryCount: number;
  fileNameTemplate: string;
  duplicateHandling: DuplicateHandlingMode;
  preservePlaylistOrdering: boolean;
  squareAlbumArt: boolean;
  autoNewlineOnBulkPaste: boolean;
  theme: AppThemeMode;
  accentColorHex: string;
  density: LayoutDensity;
  ffmpegPath: string;
  downloadEngineLocation: string;
  networkTimeoutSeconds: number;
  maxRetryAttempts: number;
  logDirectory: string;
}
