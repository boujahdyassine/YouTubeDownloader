import React, { useEffect, useState } from 'react';
import { Check } from 'lucide-react';
import type {
  AppLanguage,
  AppSettings,
  AppThemeMode,
  DuplicateHandlingMode,
  LayoutDensity,
  VideoFormat,
  VideoQualityPreset,
} from '../../types/streamvault';
import type { LocalizationStrings } from '../../data/localization';
import { ACCENT_PALETTE } from '../../data/mockCatalog';

interface SettingsPageProps {
  strings: LocalizationStrings;
  settings: AppSettings;
  onSaveSettings: (updated: AppSettings) => void;
  onLiveAppearanceChange: (patch: Partial<Pick<AppSettings, 'theme' | 'accentColorHex' | 'density' | 'language'>>) => void;
  onToast: (message: string) => void;
}

export const SettingsPage: React.FC<SettingsPageProps> = ({
  strings,
  settings,
  onSaveSettings,
  onLiveAppearanceChange,
  onToast,
}) => {
  const [draft, setDraft] = useState<AppSettings>(settings);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    setDraft((prev) => ({
      ...prev,
      theme: settings.theme,
      accentColorHex: settings.accentColorHex,
      density: settings.density,
      language: settings.language,
    }));
  }, [settings.theme, settings.accentColorHex, settings.density, settings.language]);

  const padClass = draft.density === 'Compact' ? 'p-4' : 'p-6';
  const cardPad = draft.density === 'Compact' ? 'p-4' : 'p-5';

  const handleSave = () => {
    setErrorMessage(null);
    setStatusMessage(null);
    if (!draft.defaultDownloadDirectory.trim()) {
      setErrorMessage('Default download directory cannot be empty.');
      return;
    }
    const normalized: AppSettings = {
      ...draft,
      maxSimultaneousDownloads: Math.min(8, Math.max(1, draft.maxSimultaneousDownloads)),
      maxConcurrentConversions: Math.min(8, Math.max(1, draft.maxConcurrentConversions)),
      automaticRetryCount: Math.min(10, Math.max(0, draft.automaticRetryCount)),
      fileNameTemplate: draft.fileNameTemplate.trim() || '{title}',
    };
    setDraft(normalized);
    onSaveSettings(normalized);
    setStatusMessage('Settings saved successfully.');
  };

  return (
    <div className={`flex-1 overflow-y-auto sv-scroll ${padClass}`}>
      <div className="max-w-[860px] space-y-4">
        {/* General */}
        <section
          className={`rounded-[10px] border ${cardPad} space-y-3`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <h2 className="text-[15.5px] font-semibold">{strings.Settings_General}</h2>

          <div>
            <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
              Application Language
            </label>
            <select
              value={draft.language}
              onChange={(e) => {
                const lang = e.target.value as AppLanguage;
                setDraft({ ...draft, language: lang });
                onLiveAppearanceChange({ language: lang });
              }}
              className="w-[240px] px-3 py-2 rounded-[8px] border text-[13px]"
              style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
            >
              <option value="English">English</option>
              <option value="French">French (Français)</option>
              <option value="Arabic">Arabic (العربية — RTL)</option>
            </select>
          </div>

          <div className="space-y-2 text-[13px]">
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.launchAtStartup}
                onChange={(e) => setDraft({ ...draft, launchAtStartup: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Launch automatically on Windows startup</span>
            </label>
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.minimizeToTray}
                onChange={(e) => setDraft({ ...draft, minimizeToTray: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Minimize to system tray when closed</span>
            </label>
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.enableNotifications}
                onChange={(e) => setDraft({ ...draft, enableNotifications: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Enable desktop notifications</span>
            </label>
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.confirmBeforeDelete}
                onChange={(e) => setDraft({ ...draft, confirmBeforeDelete: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Ask confirmation before deleting files</span>
            </label>
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.confirmBeforeExit}
                onChange={(e) => setDraft({ ...draft, confirmBeforeExit: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Ask confirmation before exiting application</span>
            </label>
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.openDestinationFolderOnFinish}
                onChange={(e) => setDraft({ ...draft, openDestinationFolderOnFinish: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Open destination folder automatically when queue finishes</span>
            </label>
          </div>
        </section>

        {/* Downloads */}
        <section
          className={`rounded-[10px] border ${cardPad} space-y-3`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <h2 className="text-[15.5px] font-semibold">{strings.Settings_Downloads}</h2>

          <div>
            <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
              Default Download Directory
            </label>
            <div className="flex items-center gap-2">
              <input
                type="text"
                value={draft.defaultDownloadDirectory}
                onChange={(e) => setDraft({ ...draft, defaultDownloadDirectory: e.target.value })}
                className="flex-1 px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
              <button
                type="button"
                onClick={() => onToast(`Browse dialog opens at ${draft.defaultDownloadDirectory}`)}
                className="px-3.5 py-2 rounded-[8px] border text-[12.5px] font-medium cursor-pointer"
                style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
              >
                Browse
              </button>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Default Video Format
              </label>
              <select
                value={draft.defaultVideoFormat}
                onChange={(e) => setDraft({ ...draft, defaultVideoFormat: e.target.value as VideoFormat })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              >
                <option value="Mp4">MP4</option>
                <option value="Mkv">MKV</option>
                <option value="WebM">WebM</option>
              </select>
            </div>
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Default Video Quality
              </label>
              <select
                value={draft.defaultVideoQuality}
                onChange={(e) => setDraft({ ...draft, defaultVideoQuality: e.target.value as VideoQualityPreset })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              >
                <option value="BestAvailable">Best Available</option>
                <option value="P2160">2160p (4K)</option>
                <option value="P1440">1440p (2K)</option>
                <option value="P1080">1080p (Full HD)</option>
                <option value="P720">720p (HD)</option>
                <option value="P480">480p</option>
                <option value="P360">360p</option>
              </select>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Simultaneous Downloads (1 - 8)
              </label>
              <input
                type="number"
                min={1}
                max={8}
                value={draft.maxSimultaneousDownloads}
                onChange={(e) => setDraft({ ...draft, maxSimultaneousDownloads: Number(e.target.value) || 1 })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px] tabular-nums"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
            </div>
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                FFmpeg Conversions (1 - 8)
              </label>
              <input
                type="number"
                min={1}
                max={8}
                value={draft.maxConcurrentConversions}
                onChange={(e) => setDraft({ ...draft, maxConcurrentConversions: Number(e.target.value) || 1 })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px] tabular-nums"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
            </div>
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Automatic Retry Count
              </label>
              <input
                type="number"
                min={0}
                max={10}
                value={draft.automaticRetryCount}
                onChange={(e) => setDraft({ ...draft, automaticRetryCount: Number(e.target.value) || 0 })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px] tabular-nums"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                File Naming Template
              </label>
              <input
                type="text"
                value={draft.fileNameTemplate}
                onChange={(e) => setDraft({ ...draft, fileNameTemplate: e.target.value })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px] font-mono-tabular"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
            </div>
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                When Output File Exists
              </label>
              <select
                value={draft.duplicateHandling}
                onChange={(e) => setDraft({ ...draft, duplicateHandling: e.target.value as DuplicateHandlingMode })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              >
                <option value="Rename">Rename</option>
                <option value="Skip">Skip</option>
                <option value="Overwrite">Overwrite</option>
              </select>
            </div>
          </div>

          <div className="space-y-2 text-[13px]">
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.preferHighestFps}
                onChange={(e) => setDraft({ ...draft, preferHighestFps: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Prefer highest frame rate streams (60fps when available)</span>
            </label>
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.preservePlaylistOrdering}
                onChange={(e) => setDraft({ ...draft, preservePlaylistOrdering: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Preserve playlist ordering prefix (001 - Title)</span>
            </label>
            <label className="flex items-center gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={draft.squareAlbumArt}
                onChange={(e) => setDraft({ ...draft, squareAlbumArt: e.target.checked })}
                className="w-4 h-4 accent-[var(--sv-accent)]"
              />
              <span>Crop audio cover art to 1:1 square automatically</span>
            </label>
          </div>
        </section>

        {/* Appearance */}
        <section
          className={`rounded-[10px] border ${cardPad} space-y-3`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <h2 className="text-[15.5px] font-semibold">{strings.Settings_Appearance}</h2>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Theme
              </label>
              <select
                value={draft.theme}
                onChange={(e) => {
                  const theme = e.target.value as AppThemeMode;
                  setDraft({ ...draft, theme });
                  onLiveAppearanceChange({ theme });
                }}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              >
                <option value="Dark">Dark</option>
                <option value="Light">Light</option>
              </select>
            </div>
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Layout Density
              </label>
              <select
                value={draft.density}
                onChange={(e) => {
                  const density = e.target.value as LayoutDensity;
                  setDraft({ ...draft, density });
                  onLiveAppearanceChange({ density });
                }}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              >
                <option value="Comfortable">Comfortable</option>
                <option value="Compact">Compact</option>
              </select>
            </div>
          </div>

          <div>
            <label className="block text-[12px] mb-2" style={{ color: 'var(--sv-text-secondary)' }}>
              Accent Color
            </label>
            <div className="flex items-center gap-2.5">
              {ACCENT_PALETTE.map((swatch) => {
                const selected = draft.accentColorHex.toUpperCase() === swatch.hex.toUpperCase();
                return (
                  <button
                    key={swatch.hex}
                    type="button"
                    title={swatch.name}
                    aria-label={`Select ${swatch.name} accent color`}
                    onClick={() => {
                      setDraft({ ...draft, accentColorHex: swatch.hex });
                      onLiveAppearanceChange({ accentColorHex: swatch.hex });
                    }}
                    className="w-[30px] h-[30px] rounded-[8px] border flex items-center justify-center cursor-pointer transition-transform hover:scale-105"
                    style={{
                      backgroundColor: swatch.hex,
                      borderColor: selected ? 'var(--sv-text-primary)' : 'var(--sv-border)',
                    }}
                  >
                    {selected && <Check className="w-4 h-4 text-white stroke-[2.5]" />}
                  </button>
                );
              })}
            </div>
          </div>
        </section>

        {/* Advanced */}
        <section
          className={`rounded-[10px] border ${cardPad} space-y-3`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <h2 className="text-[15.5px] font-semibold">{strings.Settings_Advanced}</h2>

          <div>
            <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
              FFmpeg Executable Path (leave blank for auto-detection)
            </label>
            <div className="flex items-center gap-2">
              <input
                type="text"
                value={draft.ffmpegPath}
                onChange={(e) => setDraft({ ...draft, ffmpegPath: e.target.value })}
                placeholder="Auto-detected (bundled ffmpeg.exe)"
                className="flex-1 px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
              <button
                type="button"
                onClick={() => onToast('Executable picker opens for ffmpeg.exe')}
                className="px-3.5 py-2 rounded-[8px] border text-[12.5px] font-medium cursor-pointer"
                style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
              >
                Browse
              </button>
            </div>
            <div className="text-[11.5px] mt-1" style={{ color: 'var(--sv-text-secondary)' }}>
              Detected: ffmpeg version 7.1-essentials_build (Built-in x64)
            </div>
          </div>

          <div>
            <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
              Download Engine
            </label>
            <input
              type="text"
              readOnly
              value={draft.downloadEngineLocation}
              className="w-full px-3 py-2 rounded-[8px] border text-[13px] opacity-85"
              style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
            />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Network Timeout (seconds)
              </label>
              <input
                type="number"
                min={10}
                max={600}
                value={draft.networkTimeoutSeconds}
                onChange={(e) => setDraft({ ...draft, networkTimeoutSeconds: Number(e.target.value) || 90 })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px] tabular-nums"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
            </div>
            <div>
              <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
                Max Retry Attempts
              </label>
              <input
                type="number"
                min={0}
                max={15}
                value={draft.maxRetryAttempts}
                onChange={(e) => setDraft({ ...draft, maxRetryAttempts: Number(e.target.value) || 3 })}
                className="w-full px-3 py-2 rounded-[8px] border text-[13px] tabular-nums"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
            </div>
          </div>

          <div>
            <label className="block text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
              Log Directory
            </label>
            <div className="flex items-center gap-2">
              <input
                type="text"
                value={draft.logDirectory}
                onChange={(e) => setDraft({ ...draft, logDirectory: e.target.value })}
                className="flex-1 px-3 py-2 rounded-[8px] border text-[13px]"
                style={{ backgroundColor: 'var(--sv-input-bg)', borderColor: 'var(--sv-border)' }}
              />
              <button
                type="button"
                onClick={() => onToast(`Log folder: ${draft.logDirectory}`)}
                className="px-3.5 py-2 rounded-[8px] border text-[12.5px] font-medium cursor-pointer"
                style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
              >
                Browse
              </button>
            </div>
          </div>
        </section>

        {errorMessage && (
          <div
            className="rounded-[8px] border px-3 py-2 text-[13px]"
            style={{
              backgroundColor: 'rgba(239, 68, 68, 0.13)',
              borderColor: 'var(--sv-danger)',
              color: 'var(--sv-danger)',
            }}
          >
            {errorMessage}
          </div>
        )}

        {statusMessage && (
          <div
            className="rounded-[8px] border px-3 py-2 text-[13px]"
            style={{
              backgroundColor: 'rgba(16, 185, 129, 0.13)',
              borderColor: 'var(--sv-success)',
              color: 'var(--sv-success)',
            }}
          >
            {statusMessage}
          </div>
        )}

        <div>
          <button
            type="button"
            onClick={handleSave}
            className="min-w-[160px] px-5 py-2.5 rounded-[8px] text-[13.5px] font-semibold text-white cursor-pointer hover:opacity-90"
            style={{ backgroundColor: 'var(--sv-accent)' }}
          >
            {strings.Action_SaveSettings}
          </button>
        </div>
      </div>
    </div>
  );
};
