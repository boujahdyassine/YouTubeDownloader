import React, { useMemo, useState } from 'react';
import { FolderOpen, RefreshCw, Play, Folder, Trash2, LayoutGrid, List } from 'lucide-react';
import type { LayoutDensity, LibraryItem } from '../../types/streamvault';
import type { LocalizationStrings } from '../../data/localization';
import { formatBytes } from '../../utils/formatters';
import { MediaThumb } from '../MediaThumb';

interface LibraryPageProps {
  strings: LocalizationStrings;
  density: LayoutDensity;
  items: LibraryItem[];
  onOpenFile: (item: LibraryItem) => void;
  onOpenFolder: (item: LibraryItem) => void;
  onDeleteItem: (item: LibraryItem) => void;
  onRescan: () => void;
}

export const LibraryPage: React.FC<LibraryPageProps> = ({
  strings,
  density,
  items,
  onOpenFile,
  onOpenFolder,
  onDeleteItem,
  onRescan,
}) => {
  const [searchQuery, setSearchQuery] = useState('');
  const [selectedCategory, setSelectedCategory] = useState<'All' | 'Videos' | 'Audio' | 'Playlists'>('All');
  const [selectedSort, setSelectedSort] = useState<'Newest' | 'Name' | 'Size'>('Newest');
  const [isGridView, setIsGridView] = useState(true);

  const padClass = density === 'Compact' ? 'p-4' : 'p-6';

  const filteredItems = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    const list = items.filter((item) => {
      const catOk = selectedCategory === 'All' || item.category === selectedCategory;
      const queryOk =
        !q ||
        item.fileName.toLowerCase().includes(q) ||
        item.format.toLowerCase().includes(q) ||
        item.category.toLowerCase().includes(q);
      return catOk && queryOk;
    });

    if (selectedSort === 'Name') return [...list].sort((a, b) => a.fileName.localeCompare(b.fileName));
    if (selectedSort === 'Size') return [...list].sort((a, b) => b.fileSizeBytes - a.fileSizeBytes);
    return [...list].sort((a, b) => b.downloadedAt.localeCompare(a.downloadedAt));
  }, [items, searchQuery, selectedCategory, selectedSort]);

  return (
    <div className={`flex-1 flex flex-col min-h-0 ${padClass}`}>
      {/* Library Toolbar */}
      <div className="flex flex-wrap items-center gap-2.5 mb-4 shrink-0">
        <input
          type="text"
          value={searchQuery}
          onChange={(e) => setSearchQuery(e.target.value)}
          placeholder="Search downloaded files..."
          className="flex-1 min-w-[190px] h-[38px] px-3 rounded-[8px] border text-[13px] outline-none"
          style={{
            backgroundColor: 'var(--sv-input-bg)',
            borderColor: 'var(--sv-border)',
          }}
        />
        <select
          value={selectedCategory}
          onChange={(e) => setSelectedCategory(e.target.value as 'All' | 'Videos' | 'Audio' | 'Playlists')}
          className="w-[130px] h-[38px] px-2.5 rounded-[8px] border text-[13px]"
          style={{
            backgroundColor: 'var(--sv-input-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <option value="All">All Media</option>
          <option value="Videos">Videos</option>
          <option value="Audio">Audio</option>
          <option value="Playlists">Playlists</option>
        </select>
        <select
          value={selectedSort}
          onChange={(e) => setSelectedSort(e.target.value as 'Newest' | 'Name' | 'Size')}
          className="w-[120px] h-[38px] px-2.5 rounded-[8px] border text-[13px]"
          style={{
            backgroundColor: 'var(--sv-input-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <option value="Newest">Newest</option>
          <option value="Name">Name</option>
          <option value="Size">Size</option>
        </select>
        <button
          type="button"
          onClick={() => setIsGridView((prev) => !prev)}
          className="h-[38px] px-3.5 rounded-[8px] border text-[12.5px] font-medium inline-flex items-center gap-1.5 cursor-pointer hover:opacity-85 whitespace-nowrap"
          style={{
            backgroundColor: 'var(--sv-card-elevated)',
            borderColor: 'var(--sv-border)',
          }}
        >
          {isGridView ? <List className="w-3.5 h-3.5" /> : <LayoutGrid className="w-3.5 h-3.5" />}
          <span>Toggle Grid/List</span>
        </button>
        <button
          type="button"
          onClick={onRescan}
          title="Rescan folder"
          aria-label="Rescan output folder"
          className="w-[38px] h-[38px] rounded-[8px] border flex items-center justify-center cursor-pointer hover:opacity-80"
          style={{
            backgroundColor: 'var(--sv-card-elevated)',
            borderColor: 'var(--sv-border)',
            color: 'var(--sv-text-secondary)',
          }}
        >
          <RefreshCw className="w-4 h-4" />
        </button>
      </div>

      {filteredItems.length === 0 ? (
        <div
          className="flex-1 rounded-[10px] border flex flex-col items-center justify-center text-center p-8"
          style={{
            backgroundColor: 'var(--sv-card-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <FolderOpen className="w-9 h-9 mb-3 opacity-60" style={{ color: 'var(--sv-text-secondary)' }} />
          <div className="text-[15px] font-semibold">{strings.Empty_LibraryTitle}</div>
          <p className="text-[13px] mt-1.5 max-w-md" style={{ color: 'var(--sv-text-secondary)' }}>
            {strings.Empty_LibraryDesc}
          </p>
        </div>
      ) : isGridView ? (
        <div className="flex-1 overflow-y-auto sv-scroll pr-1">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-3.5">
            {filteredItems.map((item) => (
              <div
                key={item.id}
                className="rounded-[10px] border p-3 flex flex-col"
                style={{
                  backgroundColor: 'var(--sv-card-bg)',
                  borderColor: 'var(--sv-border)',
                }}
              >
                <div className="relative h-[124px] rounded-[7px] overflow-hidden mb-2.5">
                  <MediaThumb theme={item.thumbTheme} squareArt={item.isSquareArt} className="w-full h-full" />
                  <span
                    className="absolute bottom-1.5 right-1.5 px-1.5 py-0.5 rounded-[5px] text-[11px] font-semibold text-white"
                    style={{ backgroundColor: 'rgba(16, 17, 20, 0.85)' }}
                  >
                    {item.format}
                  </span>
                </div>

                <div className="text-[13px] font-semibold truncate" title={item.fileName}>
                  {item.fileName}
                </div>
                <div className="text-[11.5px] mt-0.5 mb-2.5 tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                  {item.category} · {formatBytes(item.fileSizeBytes)}
                </div>

                <div className="flex items-center gap-1.5 mt-auto">
                  <button
                    type="button"
                    onClick={() => onOpenFile(item)}
                    className="px-3 py-1 rounded-[7px] border text-[12px] font-medium cursor-pointer hover:opacity-85"
                    style={{
                      backgroundColor: 'var(--sv-card-elevated)',
                      borderColor: 'var(--sv-border)',
                    }}
                  >
                    Open
                  </button>
                  <button
                    type="button"
                    onClick={() => onOpenFolder(item)}
                    title="Open folder"
                    className="w-7 h-7 rounded-[6px] flex items-center justify-center cursor-pointer hover:opacity-80"
                    style={{ color: 'var(--sv-text-secondary)' }}
                  >
                    <Folder className="w-3.5 h-3.5" />
                  </button>
                  <button
                    type="button"
                    onClick={() => onDeleteItem(item)}
                    title="Delete file"
                    className="w-7 h-7 rounded-[6px] flex items-center justify-center cursor-pointer hover:opacity-80"
                    style={{ color: 'var(--sv-danger)' }}
                  >
                    <Trash2 className="w-3.5 h-3.5" />
                  </button>
                </div>
              </div>
            ))}
          </div>
        </div>
      ) : (
        <div className="flex-1 overflow-y-auto sv-scroll space-y-2 pr-1">
          {filteredItems.map((item) => (
            <div
              key={item.id}
              className="rounded-[10px] border p-3 flex items-center gap-3"
              style={{
                backgroundColor: 'var(--sv-card-bg)',
                borderColor: 'var(--sv-border)',
              }}
            >
              <div className="flex-1 min-w-0 text-[13px] font-semibold truncate">{item.fileName}</div>
              <div className="hidden sm:block w-[85px] text-[12.5px]" style={{ color: 'var(--sv-text-secondary)' }}>
                {item.category}
              </div>
              <div className="w-[65px] text-[12.5px] font-semibold" style={{ color: 'var(--sv-accent-secondary)' }}>
                {item.format}
              </div>
              <div className="w-[82px] text-[12.5px] tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                {formatBytes(item.fileSizeBytes)}
              </div>
              <div className="hidden md:block w-[122px] text-[12px] tabular-nums" style={{ color: 'var(--sv-text-secondary)' }}>
                {item.downloadedAt}
              </div>
              <div className="flex items-center gap-1 shrink-0">
                <button
                  type="button"
                  onClick={() => onOpenFile(item)}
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
                  onClick={() => onDeleteItem(item)}
                  title="Delete file"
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
