import React, { useMemo, useState } from 'react';
import { History, Play, Folder, RefreshCw, Trash2 } from 'lucide-react';
import type { HistoryEntry, LayoutDensity } from '../../types/streamvault';
import type { LocalizationStrings } from '../../data/localization';
import { formatBytes, getStatusColor } from '../../utils/formatters';
import { MediaThumb } from '../MediaThumb';

interface DownloadHistoryPageProps {
  strings: LocalizationStrings;
  density: LayoutDensity;
  entries: HistoryEntry[];
  onPlayEntry: (entry: HistoryEntry) => void;
  onOpenFolder: (entry: HistoryEntry) => void;
  onRetryEntry: (entry: HistoryEntry) => void;
  onDeleteEntry: (id: string) => void;
  onClearAll: () => void;
}

export const DownloadHistoryPage: React.FC<DownloadHistoryPageProps> = ({
  strings,
  density,
  entries,
  onPlayEntry,
  onOpenFolder,
  onRetryEntry,
  onDeleteEntry,
  onClearAll,
}) => {
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState<'All' | 'Completed' | 'Failed' | 'Cancelled'>('All');
  const [sortOrder, setSortOrder] = useState<'Newest' | 'Oldest' | 'Title' | 'Size'>('Newest');

  const padClass = density === 'Compact' ? 'p-4' : 'p-6';
  const cardPad = density === 'Compact' ? 'p-3' : 'p-3.5';

  const filteredEntries = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    const list = entries.filter((item) => {
      const matchesStatus = statusFilter === 'All' || item.status === statusFilter;
      const matchesQuery =
        !q ||
        item.title.toLowerCase().includes(q) ||
        item.channelName.toLowerCase().includes(q) ||
        item.format.toLowerCase().includes(q);
      return matchesStatus && matchesQuery;
    });

    if (sortOrder === 'Oldest') return [...list].reverse();
    if (sortOrder === 'Title') return [...list].sort((a, b) => a.title.localeCompare(b.title));
    if (sortOrder === 'Size') return [...list].sort((a, b) => b.fileSizeBytes - a.fileSizeBytes);
    return list;
  }, [entries, searchQuery, statusFilter, sortOrder]);

  return (
    <div className={`flex-1 flex flex-col min-h-0 ${padClass}`}>
      {/* Search & Filter Bar */}
      <div className="flex flex-wrap items-center gap-2.5 mb-4 shrink-0">
        <input
          type="text"
          value={searchQuery}
          onChange={(e) => setSearchQuery(e.target.value)}
          placeholder="Search by title, channel, or format..."
          className="flex-1 min-w-[200px] h-[38px] px-3 rounded-[8px] border text-[13px] outline-none"
          style={{
            backgroundColor: 'var(--sv-input-bg)',
            borderColor: 'var(--sv-border)',
          }}
        />
        <select
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value as 'All' | 'Completed' | 'Failed' | 'Cancelled')}
          className="w-[130px] h-[38px] px-2.5 rounded-[8px] border text-[13px]"
          style={{
            backgroundColor: 'var(--sv-input-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <option value="All">All Statuses</option>
          <option value="Completed">Completed</option>
          <option value="Failed">Failed</option>
          <option value="Cancelled">Cancelled</option>
        </select>
        <select
          value={sortOrder}
          onChange={(e) => setSortOrder(e.target.value as 'Newest' | 'Oldest' | 'Title' | 'Size')}
          className="w-[125px] h-[38px] px-2.5 rounded-[8px] border text-[13px]"
          style={{
            backgroundColor: 'var(--sv-input-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <option value="Newest">Newest</option>
          <option value="Oldest">Oldest</option>
          <option value="Title">Title</option>
          <option value="Size">Size</option>
        </select>
        <button
          type="button"
          onClick={onClearAll}
          className="h-[38px] px-3.5 rounded-[8px] border text-[12.5px] font-medium cursor-pointer hover:opacity-85 whitespace-nowrap"
          style={{
            backgroundColor: 'var(--sv-card-elevated)',
            borderColor: 'var(--sv-border)',
          }}
        >
          Clear History
        </button>
      </div>

      {filteredEntries.length === 0 ? (
        <div
          className="flex-1 rounded-[10px] border flex flex-col items-center justify-center text-center p-8"
          style={{
            backgroundColor: 'var(--sv-card-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <History className="w-9 h-9 mb-3 opacity-60" style={{ color: 'var(--sv-text-secondary)' }} />
          <div className="text-[15px] font-semibold">{strings.Empty_HistoryTitle}</div>
          <p className="text-[13px] mt-1.5 max-w-md" style={{ color: 'var(--sv-text-secondary)' }}>
            {strings.Empty_HistoryDesc}
          </p>
        </div>
      ) : (
        <div className="flex-1 overflow-y-auto sv-scroll space-y-2.5 pr-1">
          {filteredEntries.map((item) => (
            <div
              key={item.id}
              className={`rounded-[10px] border ${cardPad} flex items-center gap-3`}
              style={{
                backgroundColor: 'var(--sv-card-bg)',
                borderColor: 'var(--sv-border)',
              }}
            >
              <div className="w-[80px] h-[46px] rounded-[6px] overflow-hidden shrink-0">
                <MediaThumb theme={item.thumbTheme} className="w-full h-full" />
              </div>

              <div className="flex-1 min-w-0">
                <div className="text-[13.5px] font-semibold truncate">{item.title}</div>
                <div className="text-[12px] truncate mt-0.5" style={{ color: 'var(--sv-text-secondary)' }}>
                  {item.channelName}
                </div>
                {item.errorMessage && (
                  <div className="text-[11.5px] truncate mt-0.5" style={{ color: 'var(--sv-danger)' }}>
                    {item.errorMessage}
                  </div>
                )}
              </div>

              <div
                className="hidden sm:block w-[110px] text-[12.5px] tabular-nums"
                style={{ color: 'var(--sv-text-secondary)' }}
              >
                {item.format} · {item.quality}
              </div>

              <div
                className="hidden md:block w-[86px] text-[12.5px] tabular-nums"
                style={{ color: 'var(--sv-text-secondary)' }}
              >
                {formatBytes(item.fileSizeBytes)}
              </div>

              <div className="w-[100px] shrink-0">
                <div className="text-[12.5px] font-semibold" style={{ color: getStatusColor(item.status) }}>
                  {item.status}
                </div>
                <div className="text-[11px] tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                  {item.timestamp}
                </div>
              </div>

              <div className="flex items-center gap-1 shrink-0">
                <button
                  type="button"
                  onClick={() => onPlayEntry(item)}
                  title="Open file"
                  className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                  style={{ color: 'var(--sv-text-primary)' }}
                >
                  <Play className="w-3.5 h-3.5" />
                </button>
                <button
                  type="button"
                  onClick={() => onOpenFolder(item)}
                  title="Open folder"
                  className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                  style={{ color: 'var(--sv-text-secondary)' }}
                >
                  <Folder className="w-3.5 h-3.5" />
                </button>
                <button
                  type="button"
                  onClick={() => onRetryEntry(item)}
                  title="Retry download"
                  className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                  style={{ color: 'var(--sv-accent-secondary)' }}
                >
                  <RefreshCw className="w-3.5 h-3.5" />
                </button>
                <button
                  type="button"
                  onClick={() => onDeleteEntry(item.id)}
                  title="Remove from history"
                  className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                  style={{ color: 'var(--sv-danger)' }}
                >
                  <Trash2 className="w-3.5 h-3.5" />
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
};
