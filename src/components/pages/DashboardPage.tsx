import React from 'react';
import { PlusCircle, RefreshCw, Download, Folder } from 'lucide-react';
import type { HistoryEntry, LayoutDensity } from '../../types/streamvault';
import type { LocalizationStrings } from '../../data/localization';
import { formatBytes, getStatusColor } from '../../utils/formatters';
import { MediaThumb } from '../MediaThumb';

interface DashboardPageProps {
  strings: LocalizationStrings;
  density: LayoutDensity;
  totalVideosDownloaded: number;
  totalPlaylistsDownloaded: number;
  totalStorageBytes: number;
  activeDownloadsCount: number;
  completedDownloadsCount: number;
  recentDownloads: HistoryEntry[];
  onStartNewDownload: () => void;
  onRefresh: () => void;
  onOpenFolder: (item: HistoryEntry) => void;
}

export const DashboardPage: React.FC<DashboardPageProps> = ({
  strings,
  density,
  totalVideosDownloaded,
  totalPlaylistsDownloaded,
  totalStorageBytes,
  activeDownloadsCount,
  completedDownloadsCount,
  recentDownloads,
  onStartNewDownload,
  onRefresh,
  onOpenFolder,
}) => {
  const padClass = density === 'Compact' ? 'p-4' : 'p-6';
  const cardPad = density === 'Compact' ? 'p-3.5' : 'p-4';

  const metrics = [
    { label: strings.Metric_TotalVideos, value: String(totalVideosDownloaded), color: 'var(--sv-text-primary)' },
    { label: strings.Metric_TotalPlaylists, value: String(totalPlaylistsDownloaded), color: 'var(--sv-text-primary)' },
    { label: strings.Metric_StorageUsed, value: formatBytes(totalStorageBytes), color: 'var(--sv-text-primary)' },
    { label: strings.Metric_ActiveDownloads, value: String(activeDownloadsCount), color: 'var(--sv-accent-secondary)' },
    { label: strings.Metric_Completed, value: String(completedDownloadsCount), color: 'var(--sv-success)' },
  ];

  return (
    <div className={`flex-1 overflow-y-auto sv-scroll ${padClass}`}>
      <div className="space-y-5">
        {/* Hero Header */}
        <div className="flex flex-wrap items-center justify-between gap-4">
          <p className="text-[13.5px]" style={{ color: 'var(--sv-text-secondary)' }}>
            {strings.Dashboard_Subtitle}
          </p>
          <button
            type="button"
            onClick={onStartNewDownload}
            className="inline-flex items-center gap-2 rounded-[8px] px-4 py-2.5 text-[13.5px] font-semibold text-white cursor-pointer transition-opacity hover:opacity-90 shrink-0 whitespace-nowrap"
            style={{ backgroundColor: 'var(--sv-accent)' }}
          >
            <PlusCircle className="w-4 h-4" />
            <span>{strings.Action_NewDownload}</span>
          </button>
        </div>

        {/* 5-Column Metrics Grid */}
        <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-3">
          {metrics.map((metric) => (
            <div
              key={metric.label}
              className={`rounded-[10px] border ${cardPad}`}
              style={{
                backgroundColor: 'var(--sv-card-bg)',
                borderColor: 'var(--sv-border)',
              }}
            >
              <div className="text-[12px]" style={{ color: 'var(--sv-text-secondary)' }}>
                {metric.label}
              </div>
              <div
                className="text-[24px] font-bold mt-1.5 tabular-nums leading-tight"
                style={{ color: metric.color }}
              >
                {metric.value}
              </div>
            </div>
          ))}
        </div>

        {/* Recent Downloads Card */}
        <div
          className={`rounded-[10px] border ${cardPad}`}
          style={{
            backgroundColor: 'var(--sv-card-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <div className="flex items-center justify-between mb-3.5">
            <h2 className="text-[16px] font-semibold">{strings.Dashboard_RecentDownloads}</h2>
            <button
              type="button"
              onClick={onRefresh}
              title="Refresh"
              aria-label="Refresh recent downloads"
              className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer transition-colors hover:opacity-80"
              style={{
                backgroundColor: 'var(--sv-card-elevated)',
                color: 'var(--sv-text-secondary)',
              }}
            >
              <RefreshCw className="w-3.5 h-3.5" />
            </button>
          </div>

          {recentDownloads.length === 0 ? (
            <div className="py-10 flex flex-col items-center text-center">
              <Download className="w-9 h-9 mb-3 opacity-60" style={{ color: 'var(--sv-text-secondary)' }} />
              <div className="text-[15px] font-semibold">{strings.Empty_RecentDownloadsTitle}</div>
              <p className="text-[13px] mt-1.5 mb-4 max-w-md" style={{ color: 'var(--sv-text-secondary)' }}>
                {strings.Empty_RecentDownloadsDesc}
              </p>
              <button
                type="button"
                onClick={onStartNewDownload}
                className="rounded-[8px] px-4 py-2 text-[13px] font-semibold text-white cursor-pointer"
                style={{ backgroundColor: 'var(--sv-accent)' }}
              >
                {strings.Action_NewDownload}
              </button>
            </div>
          ) : (
            <div className="divide-y" style={{ borderColor: 'var(--sv-border)' }}>
              {recentDownloads.slice(0, 5).map((item) => (
                <div
                  key={item.id}
                  className="py-2.5 flex items-center gap-3"
                  style={{ borderColor: 'var(--sv-border)' }}
                >
                  <div className="w-[76px] h-[44px] rounded-[6px] overflow-hidden shrink-0">
                    <MediaThumb theme={item.thumbTheme} className="w-full h-full" />
                  </div>

                  <div className="flex-1 min-w-0">
                    <div className="text-[13.5px] font-semibold truncate">{item.title}</div>
                    <div className="text-[12px] truncate mt-0.5" style={{ color: 'var(--sv-text-secondary)' }}>
                      {item.channelName}
                    </div>
                  </div>

                  <div
                    className="hidden sm:block w-[110px] text-[12.5px] truncate tabular-nums"
                    style={{ color: 'var(--sv-text-secondary)' }}
                  >
                    {item.format} · {item.quality}
                  </div>

                  <div
                    className="hidden md:block w-[82px] text-[12.5px] tabular-nums"
                    style={{ color: 'var(--sv-text-secondary)' }}
                  >
                    {formatBytes(item.fileSizeBytes)}
                  </div>

                  <div className="w-[105px] shrink-0">
                    <div
                      className="text-[12.5px] font-semibold"
                      style={{ color: getStatusColor(item.status) }}
                    >
                      {item.status}
                    </div>
                    <div className="text-[11px] tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                      {item.timestamp}
                    </div>
                  </div>

                  <button
                    type="button"
                    onClick={() => onOpenFolder(item)}
                    title="Open folder"
                    aria-label={`Open folder for ${item.title}`}
                    className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer transition-colors hover:opacity-80 shrink-0"
                    style={{ color: 'var(--sv-text-secondary)' }}
                  >
                    <Folder className="w-4 h-4" />
                  </button>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
