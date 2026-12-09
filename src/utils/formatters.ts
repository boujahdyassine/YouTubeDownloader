import type { DownloadStatus, VideoPreview } from '../types/streamvault';

export function formatBytes(bytes: number): string {
  if (!Number.isFinite(bytes) || bytes <= 0) return '0 B';
  const units = ['B', 'KB', 'MB', 'GB', 'TB'];
  const idx = Math.min(Math.floor(Math.log(bytes) / Math.log(1024)), units.length - 1);
  const val = bytes / Math.pow(1024, idx);
  return `${val >= 100 || idx === 0 ? val.toFixed(0) : val.toFixed(1)} ${units[idx]}`;
}

export function formatSpeed(bytesPerSec: number): string {
  if (!bytesPerSec || bytesPerSec <= 0) return '0 KB/s';
  return `${formatBytes(bytesPerSec)}/s`;
}

export function formatDuration(totalSeconds: number): string {
  if (!Number.isFinite(totalSeconds) || totalSeconds <= 0) return '0:00';
  const hrs = Math.floor(totalSeconds / 3600);
  const mins = Math.floor((totalSeconds % 3600) / 60);
  const secs = Math.floor(totalSeconds % 60);
  if (hrs > 0) {
    return `${hrs}:${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
  }
  return `${mins}:${String(secs).padStart(2, '0')}`;
}

export function formatEta(seconds: number): string {
  if (!seconds || seconds <= 0) return '--';
  if (seconds < 60) return `${Math.ceil(seconds)}s`;
  const mins = Math.floor(seconds / 60);
  const secs = Math.ceil(seconds % 60);
  return `${mins}m ${secs}s`;
}

export function getStatusColor(status: DownloadStatus | 'Completed' | 'Failed' | 'Cancelled'): string {
  switch (status) {
    case 'Completed':
      return 'var(--sv-success)';
    case 'Failed':
      return 'var(--sv-danger)';
    case 'Paused':
    case 'Cancelled':
      return 'var(--sv-warning)';
    case 'Downloading':
    case 'Converting':
    case 'Tagging':
    case 'Fetching':
      return 'var(--sv-accent-secondary)';
    default:
      return 'var(--sv-text-secondary)';
  }
}

export function previewRenderedFilename(params: {
  template: string;
  title: string;
  channel: string;
  artist?: string;
  songTitle?: string;
  genre?: string;
  year?: string;
  playlistTitle?: string;
  playlistIndex?: number;
  preservePlaylistOrdering: boolean;
  quality: string;
  format: string;
  videoId: string;
}): string {
  let tpl = params.template.trim() || '{title}';
  const indexStr = params.playlistIndex ? String(params.playlistIndex).padStart(3, '0') : '';

  const replacements: Record<string, string> = {
    '{title}': params.title,
    '{artist}': params.artist || params.channel,
    '{songtitle}': params.songTitle || params.title,
    '{channel}': params.channel,
    '{playlist}': params.playlistTitle || '',
    '{index}': indexStr,
    '{genre}': params.genre || '',
    '{year}': params.year || '2026',
    '{quality}': params.quality,
    '{format}': params.format.toLowerCase(),
    '{id}': params.videoId,
    '{date}': '2026-12-09',
  };

  for (const [token, value] of Object.entries(replacements)) {
    tpl = tpl.split(token).join(value);
  }

  // Collapse orphan dashes/whitespace like FileNameHelper.cs
  let cleaned = tpl
    .replace(/\s*[-–—]\s*[-–—]+\s*/g, ' - ')
    .replace(/^[\s\-–—_]+|[\s\-–—_]+$/g, '')
    .replace(/\s{2,}/g, ' ')
    .trim();

  if (!cleaned) cleaned = params.title;

  if (
    params.preservePlaylistOrdering &&
    params.playlistIndex &&
    !params.template.includes('{index}')
  ) {
    cleaned = `${indexStr} - ${cleaned}`;
  }

  return `${cleaned}.${params.format.toLowerCase()}`;
}

export function detectSampleFromVideoOrFallback(video: VideoPreview | null): {
  artist: string;
  songTitle: string;
  genre: string;
  year: string;
} {
  if (!video) {
    return {
      artist: 'Midnight FM',
      songTitle: 'Sample Track Title',
      genre: 'Synthwave',
      year: '2026',
    };
  }
  return {
    artist: video.parsedArtist || video.channelName,
    songTitle: video.parsedSongTitle || video.title,
    genre: video.parsedGenre || '',
    year: video.parsedYear || '2026',
  };
}
