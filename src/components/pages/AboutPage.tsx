import React, { useState } from 'react';
import type { LayoutDensity } from '../../types/streamvault';
import { YouDMLogo } from '../YouDMLogo';

interface AboutPageProps {
  density: LayoutDensity;
  updateAvailableVersion: string | null;
  onUpdateChecked: (newVersion: string | null) => void;
  onToast: (message: string) => void;
}

export const AboutPage: React.FC<AboutPageProps> = ({
  density,
  updateAvailableVersion,
  onUpdateChecked,
  onToast,
}) => {
  const [checking, setChecking] = useState(false);
  const [showInstallerPreview, setShowInstallerPreview] = useState(false);
  const [installerStep, setInstallerStep] = useState<'welcome' | 'ready' | 'done'>('welcome');
  const [releaseNotes, setReleaseNotes] = useState<string | null>(
    updateAvailableVersion
      ? 'YouDM v1.5.0 Release Notes:\n• Added Bulk Multi-URL batch queue mode & drag-and-drop\n• Added Opus / AAC / OGG / SourceAudio direct download\n• Added 1:1 square music album cover cropper & smart ID3v2.3 tagging\n• Added Playlist Range (#From–To) and Duration filtering'
      : null
  );

  const padClass = density === 'Compact' ? 'p-4' : 'p-6';
  const cardPad = density === 'Compact' ? 'p-4' : 'p-5';

  const handleCheckUpdates = () => {
    setChecking(true);
    setTimeout(() => {
      setChecking(false);
      onUpdateChecked('v1.5.0');
      setReleaseNotes(
        'Latest GitHub Release (boujahdyassine/YouTubeDownloader v1.5.0):\n• Added Bulk Multi-URL batch queue mode & drag-and-drop\n• Added Opus / AAC / OGG / SourceAudio direct download\n• Added 1:1 square music album cover cropper & smart ID3v2.3 tagging\n• Added Playlist Range (#From–To) and Duration filtering'
      );
    }, 350);
  };

  return (
    <div className={`flex-1 overflow-y-auto sv-scroll ${padClass}`}>
      <div className="max-w-[760px] space-y-4">
        <div
          className={`rounded-[10px] border ${cardPad}`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <div className="flex items-center gap-3 mb-3">
            <div
              className="w-[42px] h-[42px] rounded-[10px] flex items-center justify-center shrink-0"
              style={{ backgroundColor: 'var(--sv-accent)' }}
            >
              <YouDMLogo className="w-7 h-7 text-white" />
            </div>
            <div>
              <h2 className="text-[20px] font-bold leading-tight">YouDM — YouTube Downloader</h2>
              <div className="text-[13.5px] mt-0.5 tabular-nums" style={{ color: 'var(--sv-accent-secondary)' }}>
                Version 1.4.0
              </div>
            </div>
          </div>
          <p className="text-[13.5px] leading-relaxed" style={{ color: 'var(--sv-text-secondary)' }}>
            Native C# (.NET 8 / WPF) desktop application for downloading and organizing permitted YouTube videos, playlists, and channels with FFmpeg muxing and smart metadata tagging.
          </p>
        </div>

        <div
          className={`rounded-[10px] border ${cardPad} flex flex-wrap items-center justify-between gap-4`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <div className="min-w-0">
            <div className="text-[12px] mb-1" style={{ color: 'var(--sv-text-secondary)' }}>
              Creator & Developer
            </div>
            <div className="text-[16px] font-bold">Yassine Boujahd</div>
            <div className="text-[12.5px] mt-0.5 truncate" style={{ color: 'var(--sv-accent-secondary)' }}>
              https://github.com/boujahdyassine
            </div>
          </div>
          <a
            href="https://github.com/boujahdyassine"
            target="_blank"
            rel="noopener noreferrer"
            className="px-4 py-2 rounded-[8px] border text-[13px] font-medium cursor-pointer hover:opacity-85 whitespace-nowrap"
            style={{
              backgroundColor: 'var(--sv-card-elevated)',
              borderColor: 'var(--sv-border)',
              color: 'var(--sv-text-primary)',
            }}
          >
            GitHub Profile
          </a>
        </div>

        <div
          className={`rounded-[10px] border ${cardPad} space-y-2.5`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <h3 className="text-[15.5px] font-semibold">Runtime & Dependencies</h3>
          <div className="flex items-center justify-between text-[13px]">
            <span style={{ color: 'var(--sv-text-secondary)' }}>Target Runtime</span>
            <span className="font-semibold tabular-nums">.NET 8.0 (Windows x64 WPF)</span>
          </div>
          <div className="flex items-center justify-between text-[13px]">
            <span style={{ color: 'var(--sv-text-secondary)' }}>FFmpeg Engine</span>
            <span className="font-semibold tabular-nums">ffmpeg 7.1-essentials_build (x64)</span>
          </div>
          <div className="flex items-center justify-between text-[13px]">
            <span style={{ color: 'var(--sv-text-secondary)' }}>Update Status</span>
            <span
              className="font-semibold"
              style={{ color: updateAvailableVersion ? 'var(--sv-accent-secondary)' : 'var(--sv-text-primary)' }}
            >
              {updateAvailableVersion
                ? `Update ${updateAvailableVersion} available on GitHub`
                : 'Up to date (boujahdyassine/YouTubeDownloader)'}
            </span>
          </div>

          {releaseNotes && (
            <pre
              className="rounded-[8px] p-3 text-[12px] whitespace-pre-wrap leading-relaxed mt-2"
              style={{
                backgroundColor: 'var(--sv-card-elevated)',
                color: 'var(--sv-text-secondary)',
              }}
            >
              {releaseNotes}
            </pre>
          )}

          <div className="flex flex-wrap items-center gap-2.5 pt-2">
            <button
              type="button"
              onClick={handleCheckUpdates}
              disabled={checking}
              className="px-4 py-2 rounded-[8px] text-[13px] font-semibold text-white cursor-pointer hover:opacity-90 disabled:opacity-60"
              style={{ backgroundColor: 'var(--sv-accent)' }}
            >
              {checking ? 'Checking...' : 'Check for Updates'}
            </button>
            {updateAvailableVersion && (
              <button
                type="button"
                onClick={() => onToast('Opens https://github.com/boujahdyassine/YouTubeDownloader/releases/latest')}
                className="px-4 py-2 rounded-[8px] border text-[13px] font-medium cursor-pointer"
                style={{
                  backgroundColor: 'var(--sv-card-elevated)',
                  borderColor: 'var(--sv-border)',
                }}
              >
                Download Latest Release
              </button>
            )}
            <button
              type="button"
              onClick={() => onToast('Opens C:\\Users\\Yassine\\AppData\\Local\\YouDM\\Logs')}
              className="px-4 py-2 rounded-[8px] border text-[13px] font-medium cursor-pointer"
              style={{
                backgroundColor: 'var(--sv-card-elevated)',
                borderColor: 'var(--sv-border)',
              }}
            >
              Open Logs Folder
            </button>
            <button
              type="button"
              onClick={() => {
                setInstallerStep('welcome');
                setShowInstallerPreview(true);
              }}
              className="px-4 py-2 rounded-[8px] border text-[13px] font-medium cursor-pointer"
              style={{
                backgroundColor: 'var(--sv-card-elevated)',
                borderColor: 'var(--sv-border)',
              }}
            >
              Preview Windows Installer
            </button>
          </div>
        </div>

        <div
          className={`rounded-[10px] border ${cardPad} space-y-2.5`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <h3 className="text-[15.5px] font-semibold">Quick Guide & Filename Template Variables</h3>
          <p className="text-[12.5px]" style={{ color: 'var(--sv-text-secondary)' }}>
            Use placeholders inside Filename Templates (Settings or New Download) to organize saved files automatically. Missing tags and extra dashes are cleaned automatically:
          </p>
          <div
            className="rounded-[8px] p-3 space-y-1 text-[12.5px]"
            style={{ backgroundColor: 'var(--sv-card-elevated)' }}
          >
            <div>
              <span className="font-mono-tabular font-semibold">{'{title}'}</span> — Full YouTube video title
            </div>
            <div>
              <span className="font-mono-tabular font-semibold">{'{artist}'} / {'{songtitle}'}</span> — Smart artist & song name (parsed from 'Artist - Song' or YouTube Music descriptions)
            </div>
            <div>
              <span className="font-mono-tabular font-semibold">{'{channel}'}</span> — Channel name
            </div>
            <div>
              <span className="font-mono-tabular font-semibold">{'{playlist}'}</span> — Playlist or channel uploads name
            </div>
            <div>
              <span className="font-mono-tabular font-semibold">{'{index}'}</span> — Padded playlist track number (e.g. 001)
            </div>
            <div>
              <span className="font-mono-tabular font-semibold">{'{genre}'} / {'{year}'}</span> — Detected [Genre] bracket tag or release year
            </div>
            <div>
              <span className="font-mono-tabular font-semibold">{'{quality}'} / {'{format}'} / {'{id}'} / {'{date}'}</span> — Resolution/bitrate, container format, YouTube ID, and download date
            </div>
          </div>
          <p className="text-[12.5px]" style={{ color: 'var(--sv-text-secondary)' }}>
            Tips: Switch to 'Bulk Multi-URL' in New Download to paste or drag-and-drop multiple links at once. Choose 'SourceAudio' format for untouched original audio with zero re-encoding, or lower 'FFmpeg Conversions' in Settings to keep CPU usage light during large batches.
          </p>
        </div>

        <div
          className={`rounded-[10px] border ${cardPad}`}
          style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
        >
          <h3 className="text-[15.5px] font-semibold mb-1.5">Compliance & Responsible Use</h3>
          <p className="text-[13px] leading-relaxed" style={{ color: 'var(--sv-text-secondary)' }}>
            This application does not implement DRM circumvention, authentication bypasses, or access-control bypasses. Use it only to download content when you have permission and applicable platform terms allow it.
          </p>
        </div>
      </div>

      {showInstallerPreview && (
        <div
          className="fixed inset-0 z-50 bg-black/65 flex items-center justify-center p-4"
          onClick={() => setShowInstallerPreview(false)}
        >
          <div
            className="w-full max-w-[530px] bg-white text-[#111827] border border-[#9ca3af] shadow-2xl overflow-hidden select-none"
            style={{ fontFamily: 'Segoe UI, sans-serif' }}
            onClick={(e) => e.stopPropagation()}
          >
            {/* Classic Windows Installer Title Bar */}
            <div className="h-[30px] bg-white border-b border-[#e5e7eb] px-2.5 flex items-center justify-between text-[12px]">
              <div className="flex items-center gap-2">
                <div className="w-4 h-4 rounded-[3px] bg-[#8B5CF6] flex items-center justify-center">
                  <YouDMLogo className="w-2.5 h-2.5 text-white" />
                </div>
                <span className="text-[#111827]">YouDM v1.0.0 Setup</span>
              </div>
              <div className="flex items-center gap-1 text-[#4b5563]">
                <span className="w-7 h-6 flex items-center justify-center text-[13px]">—</span>
                <span className="w-7 h-6 flex items-center justify-center text-[11px] opacity-40">□</span>
                <button
                  type="button"
                  onClick={() => setShowInstallerPreview(false)}
                  className="w-7 h-6 flex items-center justify-center hover:bg-[#e81123] hover:text-white cursor-pointer"
                  aria-label="Close installer preview"
                >
                  ✕
                </button>
              </div>
            </div>

            {/* Body */}
            {installerStep === 'ready' ? (
              <div className="h-[314px] flex flex-col bg-[#f0f0f0]">
                {/* Inner page header with top-right small logo */}
                <div className="h-[58px] bg-white border-b border-[#d1d5db] px-5 flex items-center justify-between">
                  <div>
                    <div className="text-[12.5px] font-semibold text-[#111827]">Ready to Install</div>
                    <div className="text-[11px] text-[#4b5563] pl-2">Setup is now ready to begin installing YouDM on your computer.</div>
                  </div>
                  <div className="w-[46px] h-[46px] rounded-[10px] bg-[#8B5CF6] flex items-center justify-center shrink-0">
                    <YouDMLogo className="w-7 h-7 text-white" />
                  </div>
                </div>
                <div className="flex-1 p-5 text-[12px] text-[#1f2937] space-y-2.5">
                  <p>Click Install to continue with the installation, or click Back if you want to review or change any settings.</p>
                  <div className="bg-white border border-[#d1d5db] p-3 text-[11.5px] space-y-1">
                    <div>Destination location:</div>
                    <div className="pl-3 text-[#374151]">C:\Users\Yassine\AppData\Local\Programs\YouDM</div>
                    <div className="pt-1">Additional tasks:</div>
                    <div className="pl-3 text-[#374151]">Create a desktop shortcut</div>
                  </div>
                </div>
              </div>
            ) : (
              <div className="h-[314px] flex bg-white">
                {/* Left Branded Banner (matches wizard-banner.bmp) */}
                <div
                  className="w-[164px] shrink-0 flex flex-col items-center justify-between py-4 px-3 text-center border-t-[3px] border-[#8B5CF6]"
                  style={{
                    background: 'radial-gradient(circle at 50% 42%, #251C46 0%, #120F1D 100%)',
                  }}
                >
                  <div className="pt-8 flex flex-col items-center">
                    <div className="w-[68px] h-[68px] rounded-[16px] bg-[#8B5CF6] flex items-center justify-center shadow-lg">
                      <YouDMLogo className="w-[44px] h-[44px] text-white" />
                    </div>
                    <div className="mt-4 text-[18px] font-bold text-white leading-tight">YouDM</div>
                    <div className="mt-1 text-[7.5px] font-bold tracking-[0.16em] text-[#C4B5FD]">
                      YOUTUBE DOWNLOADER
                    </div>
                  </div>
                  <div className="w-full pt-2.5 border-t border-[#2E264D]">
                    <div className="text-[8.5px] text-[#94A3B8]">Created by Yassine Boujahd</div>
                    <div className="text-[7.5px] text-[#7C6FA6]">github.com/boujahdyassine</div>
                  </div>
                </div>

                {/* Right English Content Area */}
                <div className="flex-1 px-6 py-5 text-[12px] text-[#1f2937] leading-relaxed">
                  {installerStep === 'welcome' ? (
                    <>
                      <h3 className="text-[17px] font-bold text-[#111827] mb-4">Welcome to YouDM</h3>
                      <p className="mb-3">
                        Independent YouTube desktop downloader created by Yassine Boujahd.
                      </p>
                      <p className="mb-3">
                        Download permitted YouTube videos, playlists, and channels with FFmpeg muxing and smart metadata tagging.
                      </p>
                      <p className="mb-3">GitHub: https://github.com/boujahdyassine</p>
                      <p>Click Next to begin installation.</p>
                    </>
                  ) : (
                    <>
                      <h3 className="text-[17px] font-bold text-[#111827] mb-4">Completing YouDM Setup</h3>
                      <p className="mb-4">
                        YouDM has been installed on your computer. You can launch it using the installed shortcuts.
                      </p>
                      <label className="flex items-center gap-2 text-[12px] cursor-pointer">
                        <input type="checkbox" defaultChecked className="accent-[#8B5CF6]" />
                        <span>Launch YouDM</span>
                      </label>
                    </>
                  )}
                </div>
              </div>
            )}

            {/* Classic Installer Footer Buttons */}
            <div className="h-[46px] bg-[#f0f0f0] border-t border-[#d1d5db] px-4 flex items-center justify-end gap-2">
              {installerStep === 'ready' && (
                <button
                  type="button"
                  onClick={() => setInstallerStep('welcome')}
                  className="min-w-[78px] h-[25px] px-3 text-[12px] bg-[#e1e1e1] border border-[#adadad] hover:border-[#0078d7] hover:bg-[#e5f1fb] cursor-pointer"
                >
                  &lt; Back
                </button>
              )}
              {installerStep === 'welcome' && (
                <button
                  type="button"
                  onClick={() => setInstallerStep('ready')}
                  className="min-w-[78px] h-[25px] px-3 text-[12px] bg-[#e1e1e1] border border-[#0078d7] hover:bg-[#e5f1fb] cursor-pointer"
                >
                  Next &gt;
                </button>
              )}
              {installerStep === 'ready' && (
                <button
                  type="button"
                  onClick={() => setInstallerStep('done')}
                  className="min-w-[78px] h-[25px] px-3 text-[12px] bg-[#e1e1e1] border border-[#0078d7] hover:bg-[#e5f1fb] cursor-pointer"
                >
                  Install
                </button>
              )}
              {installerStep === 'done' && (
                <button
                  type="button"
                  onClick={() => setShowInstallerPreview(false)}
                  className="min-w-[78px] h-[25px] px-3 text-[12px] bg-[#e1e1e1] border border-[#0078d7] hover:bg-[#e5f1fb] cursor-pointer"
                >
                  Finish
                </button>
              )}
              {installerStep !== 'done' && (
                <button
                  type="button"
                  onClick={() => setShowInstallerPreview(false)}
                  className="min-w-[78px] h-[25px] px-3 text-[12px] bg-[#e1e1e1] border border-[#adadad] hover:border-[#0078d7] hover:bg-[#e5f1fb] cursor-pointer"
                >
                  Cancel
                </button>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
