import { useEffect, useMemo, useState } from 'react';
import type {
  AppPage,
  AppSettings,
  DownloadTaskItem,
  HistoryEntry,
  LibraryItem,
} from './types/streamvault';
import { LOCALIZATIONS } from './data/localization';
import {
  ACCENT_PALETTE,
  DEFAULT_SETTINGS,
  INITIAL_HISTORY,
  INITIAL_LIBRARY,
  INITIAL_QUEUE_TASKS,
} from './data/mockCatalog';
import { StreamVaultShell } from './components/StreamVaultShell';
import { DashboardPage } from './components/pages/DashboardPage';
import { NewDownloadPage } from './components/pages/NewDownloadPage';
import { DownloadQueuePage } from './components/pages/DownloadQueuePage';
import { DownloadHistoryPage } from './components/pages/DownloadHistoryPage';
import { LibraryPage } from './components/pages/LibraryPage';
import { SettingsPage } from './components/pages/SettingsPage';
import { AboutPage } from './components/pages/AboutPage';

function hexToRgba(hex: string, alpha: number): string {
  const clean = hex.replace('#', '');
  if (clean.length !== 6) return `rgba(139, 92, 246, ${alpha})`;
  const r = parseInt(clean.slice(0, 2), 16);
  const g = parseInt(clean.slice(2, 4), 16);
  const b = parseInt(clean.slice(4, 6), 16);
  return `rgba(${r}, ${g}, ${b}, ${alpha})`;
}

export default function App() {
  const [currentPage, setCurrentPage] = useState<AppPage>('Dashboard');
  const [settings, setSettings] = useState<AppSettings>(DEFAULT_SETTINGS);
  const [tasks, setTasks] = useState<DownloadTaskItem[]>(INITIAL_QUEUE_TASKS);
  const [history, setHistory] = useState<HistoryEntry[]>(INITIAL_HISTORY);
  const [library, setLibrary] = useState<LibraryItem[]>(INITIAL_LIBRARY);
  const [isMaximized, setIsMaximized] = useState(false);
  const [isMinimized, setIsMinimized] = useState(false);
  const [updateAvailableVersion, setUpdateAvailableVersion] = useState<string | null>(null);

  const [toastMessage, setToastMessage] = useState<string | null>(null);
  const [errorReportModal, setErrorReportModal] = useState<string | null>(null);
  const [deleteConfirmItem, setDeleteConfirmItem] = useState<LibraryItem | null>(null);
  const [exitConfirmOpen, setExitConfirmOpen] = useState(false);

  const strings = LOCALIZATIONS[settings.language];

  const showToast = (msg: string) => {
    setToastMessage(msg);
  };

  useEffect(() => {
    if (!toastMessage) return;
    const t = window.setTimeout(() => setToastMessage(null), 3200);
    return () => window.clearTimeout(t);
  }, [toastMessage]);

  // Apply Dark/Light theme and Accent Color tokens to root document
  useEffect(() => {
    const root = document.documentElement;
    if (settings.theme === 'Dark') {
      root.classList.add('dark');
    } else {
      root.classList.remove('dark');
    }

    const swatch =
      ACCENT_PALETTE.find((s) => s.hex.toUpperCase() === settings.accentColorHex.toUpperCase()) ??
      ACCENT_PALETTE[0];

    root.style.setProperty('--sv-accent', swatch.hex);
    root.style.setProperty(
      '--sv-accent-secondary',
      settings.theme === 'Dark' ? swatch.secondaryDark : swatch.secondaryLight
    );
    root.style.setProperty(
      '--sv-accent-soft',
      hexToRgba(swatch.hex, settings.theme === 'Dark' ? 0.16 : 0.11)
    );
  }, [settings.theme, settings.accentColorHex]);

  // Simulate live queue download + muxing + tagging progression
  useEffect(() => {
    const interval = window.setInterval(() => {
      setTasks((prev) => {
        const activeStatuses = new Set(['Fetching', 'Downloading', 'Converting', 'Tagging']);
        let activeCount = prev.filter((t) => activeStatuses.has(t.status)).length;
        const maxSlots = settings.maxSimultaneousDownloads;

        const newlyCompleted: DownloadTaskItem[] = [];

        const next = prev.map((task) => {
          if (task.status === 'Queued' && activeCount < maxSlots) {
            activeCount += 1;
            return {
              ...task,
              status: 'Fetching' as const,
              statusDetail: 'Fetching media streams...',
              progressPercentage: 4,
              bytesPerSecond: 0,
            };
          }

          if (task.status === 'Fetching') {
            return {
              ...task,
              status: 'Downloading' as const,
              statusDetail: `Downloading ${task.mode.toLowerCase()} stream...`,
              progressPercentage: 12,
              downloadedBytes: Math.round(task.totalBytes * 0.12),
              bytesPerSecond: 3_200_000,
              estimatedRemainingSeconds: Math.max(1, Math.round((task.totalBytes * 0.88) / 3_200_000)),
            };
          }

          if (task.status === 'Downloading') {
            const nextPct = Math.min(88, task.progressPercentage + 6.5);
            const speed = 2_800_000 + Math.round(Math.random() * 1_100_000);
            const dlBytes = Math.round((task.totalBytes * nextPct) / 100);
            if (nextPct >= 88) {
              return {
                ...task,
                status: 'Converting' as const,
                statusDetail:
                  task.formatLabel === 'SOURCE'
                    ? 'Saving raw source stream...'
                    : `FFmpeg muxing / encoding (${task.formatLabel})...`,
                progressPercentage: 90,
                downloadedBytes: task.totalBytes,
                bytesPerSecond: 0,
                estimatedRemainingSeconds: 1,
              };
            }
            return {
              ...task,
              progressPercentage: nextPct,
              downloadedBytes: dlBytes,
              bytesPerSecond: speed,
              estimatedRemainingSeconds: Math.max(1, Math.round((task.totalBytes - dlBytes) / speed)),
            };
          }

          if (task.status === 'Converting') {
            return {
              ...task,
              status: 'Tagging' as const,
              statusDetail: settings.squareAlbumArt
                ? 'Embedding smart ID3 metadata & 1:1 cover...'
                : 'Embedding smart metadata & thumbnail...',
              progressPercentage: 96,
              bytesPerSecond: 0,
              estimatedRemainingSeconds: 1,
            };
          }

          if (task.status === 'Tagging') {
            const doneTask: DownloadTaskItem = {
              ...task,
              status: 'Completed',
              statusDetail: 'Saved with metadata & thumbnail',
              progressPercentage: 100,
              downloadedBytes: task.totalBytes,
              bytesPerSecond: 0,
              estimatedRemainingSeconds: 0,
            };
            newlyCompleted.push(doneTask);
            return doneTask;
          }

          return task;
        });

        if (newlyCompleted.length > 0) {
          setHistory((hPrev) => [
            ...newlyCompleted.map((done) => ({
              id: `hist-${done.id}-${Date.now()}`,
              title: done.title,
              channelName: done.channelName,
              thumbTheme: done.thumbTheme,
              format: done.formatLabel,
              quality: done.qualityLabel,
              fileSizeBytes: done.totalBytes,
              status: 'Completed' as const,
              timestamp: 'Just now',
              sourceUrl: done.sourceUrl,
            })),
            ...hPrev,
          ]);

          setLibrary((lPrev) => [
            ...newlyCompleted.map((done) => ({
              id: `lib-${done.id}-${Date.now()}`,
              fileName: done.outputPath.split('\\').pop() || `${done.title}.${done.formatLabel.toLowerCase()}`,
              category: done.category,
              format: done.formatLabel,
              fileSizeBytes: done.totalBytes,
              downloadedAt: '2026-12-09 11:25',
              thumbTheme: done.thumbTheme,
              isSquareArt: done.mode === 'Audio' && settings.squareAlbumArt,
              durationSeconds: 265,
            })),
            ...lPrev,
          ]);

          if (settings.enableNotifications) {
            showToast(`Download completed: ${newlyCompleted[0].title}`);
          }
          if (settings.openDestinationFolderOnFinish) {
            showToast(`Opening destination folder: ${settings.defaultDownloadDirectory}`);
          }
        }

        return next;
      });
    }, 900);

    return () => window.clearInterval(interval);
  }, [settings.maxSimultaneousDownloads, settings.squareAlbumArt, settings.enableNotifications, settings.openDestinationFolderOnFinish, settings.defaultDownloadDirectory]);

  const activeTasks = useMemo(
    () =>
      tasks.filter((t) =>
        ['Fetching', 'Downloading', 'Converting', 'Tagging'].includes(t.status)
      ),
    [tasks]
  );

  const totalSpeedBytes = useMemo(
    () => activeTasks.reduce((sum, t) => sum + t.bytesPerSecond, 0),
    [activeTasks]
  );

  const totalStorageBytes = useMemo(
    () => library.reduce((sum, item) => sum + item.fileSizeBytes, 0),
    [library]
  );

  const completedCount = useMemo(
    () => history.filter((h) => h.status === 'Completed').length,
    [history]
  );

  const buildErrorReport = () => {
    const failed = tasks.filter((t) => t.status === 'Failed');
    if (failed.length === 0) return 'No failed tasks in the current queue.';
    return [
      'YouDM YouTube Downloader — Error Report',
      `Generated: ${new Date().toISOString()}`,
      `Failed Tasks: ${failed.length}`,
      '----------------------------------------',
      ...failed.map(
        (t, idx) =>
          `#${idx + 1}: ${t.title}\nURL: ${t.sourceUrl}\nTarget: ${t.formatLabel} (${t.qualityLabel})\nError: ${t.errorMessage || 'Unknown error'}\n`
      ),
    ].join('\n');
  };

  const handleQueueTasks = (newTasks: DownloadTaskItem[], navigateToQueue: boolean) => {
    setTasks((prev) => [...newTasks, ...prev]);
    showToast(`Added ${newTasks.length} task${newTasks.length === 1 ? '' : 's'} to download queue.`);
    if (navigateToQueue) {
      setCurrentPage('DownloadQueue');
    }
  };

  const handleDeleteLibraryItem = (item: LibraryItem) => {
    if (settings.confirmBeforeDelete) {
      setDeleteConfirmItem(item);
      return;
    }
    setLibrary((prev) => prev.filter((x) => x.id !== item.id));
    showToast(`Deleted ${item.fileName}`);
  };

  const handleRequestClose = () => {
    if (settings.minimizeToTray) {
      setIsMinimized(true);
      showToast('Minimized to system tray (click YouDM below to restore)');
      return;
    }
    if (settings.confirmBeforeExit || activeTasks.length > 0) {
      setExitConfirmOpen(true);
      return;
    }
    setIsMinimized(true);
  };

  return (
    <>
      {isMinimized ? (
        <div
          className="min-h-screen w-full flex flex-col items-center justify-center p-6"
          style={{
            backgroundColor: settings.theme === 'Dark' ? '#090a0d' : '#dfe3ea',
            color: 'var(--sv-text-primary)',
          }}
        >
          <div
            className="rounded-[12px] border p-6 text-center max-w-sm space-y-3 shadow-xl"
            style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
          >
            <div className="text-[16px] font-bold">YouDM is minimized</div>
            <p className="text-[13px]" style={{ color: 'var(--sv-text-secondary)' }}>
              {activeTasks.length > 0
                ? `${activeTasks.length} download(s) continuing in the background.`
                : 'Running in system tray.'}
            </p>
            <button
              type="button"
              onClick={() => setIsMinimized(false)}
              className="px-5 py-2.5 rounded-[8px] text-[13.5px] font-semibold text-white cursor-pointer"
              style={{ backgroundColor: 'var(--sv-accent)' }}
            >
              Restore YouDM Window
            </button>
          </div>
        </div>
      ) : (
        <StreamVaultShell
          currentPage={currentPage}
          onNavigate={setCurrentPage}
          theme={settings.theme}
          onToggleTheme={() =>
            setSettings((prev) => ({
              ...prev,
              theme: prev.theme === 'Dark' ? 'Light' : 'Dark',
            }))
          }
          density={settings.density}
          language={settings.language}
          strings={strings}
          activeDownloadsCount={activeTasks.length}
          totalSpeedBytes={totalSpeedBytes}
          queueCount={tasks.filter((t) => t.status !== 'Completed').length}
          isMaximized={isMaximized}
          onToggleMaximize={() => setIsMaximized((prev) => !prev)}
          onMinimize={() => setIsMinimized(true)}
          onRequestClose={handleRequestClose}
          updateAvailableVersion={updateAvailableVersion}
        >
          {currentPage === 'Dashboard' && (
            <DashboardPage
              strings={strings}
              density={settings.density}
              totalVideosDownloaded={library.filter((l) => l.category === 'Videos').length + 14}
              totalPlaylistsDownloaded={library.filter((l) => l.category === 'Playlists').length + 3}
              totalStorageBytes={totalStorageBytes}
              activeDownloadsCount={activeTasks.length}
              completedDownloadsCount={completedCount}
              recentDownloads={history}
              onStartNewDownload={() => setCurrentPage('NewDownload')}
              onRefresh={() => showToast('Dashboard stats refreshed.')}
              onOpenFolder={(item) => showToast(`Opened folder for "${item.title}"`)}
            />
          )}

          {currentPage === 'NewDownload' && (
            <NewDownloadPage
              strings={strings}
              settings={settings}
              density={settings.density}
              onQueueTasks={handleQueueTasks}
              onToast={showToast}
            />
          )}

          {currentPage === 'DownloadQueue' && (
            <DownloadQueuePage
              strings={strings}
              density={settings.density}
              tasks={tasks}
              onPause={(id) =>
                setTasks((prev) =>
                  prev.map((t) =>
                    t.id === id
                      ? { ...t, status: 'Paused', statusDetail: 'Paused by user', bytesPerSecond: 0 }
                      : t
                  )
                )
              }
              onResume={(id) =>
                setTasks((prev) =>
                  prev.map((t) =>
                    t.id === id
                      ? { ...t, status: 'Queued', statusDetail: 'Resumed · waiting for slot...' }
                      : t
                  )
                )
              }
              onRetry={(id) =>
                setTasks((prev) =>
                  prev.map((t) =>
                    t.id === id
                      ? {
                          ...t,
                          status: 'Queued',
                          statusDetail: 'Retrying download...',
                          errorMessage: undefined,
                          progressPercentage: 0,
                          downloadedBytes: 0,
                        }
                      : t
                  )
                )
              }
              onRetryAllFailed={() => {
                setTasks((prev) =>
                  prev.map((t) =>
                    t.status === 'Failed'
                      ? {
                          ...t,
                          status: 'Queued',
                          statusDetail: 'Retrying failed task...',
                          errorMessage: undefined,
                          progressPercentage: 0,
                          downloadedBytes: 0,
                        }
                      : t
                  )
                );
                showToast('Re-queued all failed downloads.');
              }}
              onCancel={(id) =>
                setTasks((prev) =>
                  prev.map((t) =>
                    t.id === id
                      ? { ...t, status: 'Cancelled', statusDetail: 'Cancelled by user', bytesPerSecond: 0 }
                      : t
                  )
                )
              }
              onRemove={(id) => setTasks((prev) => prev.filter((t) => t.id !== id))}
              onClearCompleted={() =>
                setTasks((prev) =>
                  prev.filter((t) => t.status !== 'Completed' && t.status !== 'Cancelled')
                )
              }
              onOpenFolder={(task) => showToast(`Opened: ${task.outputPath}`)}
              onCopyErrorReport={() => {
                const report = buildErrorReport();
                navigator.clipboard?.writeText(report).catch(() => {});
                showToast('Error report copied to clipboard.');
              }}
              onSaveErrorReport={() => setErrorReportModal(buildErrorReport())}
            />
          )}

          {currentPage === 'DownloadHistory' && (
            <DownloadHistoryPage
              strings={strings}
              density={settings.density}
              entries={history}
              onPlayEntry={(entry) => showToast(`Playing "${entry.title}" in system media player`)}
              onOpenFolder={(entry) => showToast(`Opened output folder for "${entry.title}"`)}
              onRetryEntry={(entry) => {
                handleQueueTasks(
                  [
                    {
                      id: `retry-${Date.now()}`,
                      videoId: entry.id,
                      sourceUrl: entry.sourceUrl,
                      title: entry.title,
                      channelName: entry.channelName,
                      thumbTheme: entry.thumbTheme,
                      formatLabel: entry.format,
                      qualityLabel: entry.quality,
                      status: 'Queued',
                      statusDetail: 'Re-queued from history...',
                      progressPercentage: 0,
                      downloadedBytes: 0,
                      totalBytes: entry.fileSizeBytes || 120_000_000,
                      bytesPerSecond: 0,
                      estimatedRemainingSeconds: 0,
                      outputPath: `${settings.defaultDownloadDirectory}\\${entry.title}.${entry.format.toLowerCase()}`,
                      mode: ['MP3', 'FLAC', 'OPUS', 'M4A', 'SOURCE'].includes(entry.format)
                        ? 'Audio'
                        : 'Video',
                      category: 'Videos',
                    },
                  ],
                  true
                );
              }}
              onDeleteEntry={(id) => setHistory((prev) => prev.filter((x) => x.id !== id))}
              onClearAll={() => {
                setHistory([]);
                showToast('Download history cleared.');
              }}
            />
          )}

          {currentPage === 'Library' && (
            <LibraryPage
              strings={strings}
              density={settings.density}
              items={library}
              onOpenFile={(item) => showToast(`Playing ${item.fileName}`)}
              onOpenFolder={(item) => showToast(`Opened folder containing ${item.fileName}`)}
              onDeleteItem={handleDeleteLibraryItem}
              onRescan={() => showToast(`Rescanned ${settings.defaultDownloadDirectory} (${library.length} items)`)}
            />
          )}

          {currentPage === 'Settings' && (
            <SettingsPage
              strings={strings}
              settings={settings}
              onSaveSettings={(updated) => setSettings(updated)}
              onLiveAppearanceChange={(patch) => setSettings((prev) => ({ ...prev, ...patch }))}
              onToast={showToast}
            />
          )}

          {currentPage === 'About' && (
            <AboutPage
              density={settings.density}
              updateAvailableVersion={updateAvailableVersion}
              onUpdateChecked={(ver) => setUpdateAvailableVersion(ver)}
              onToast={showToast}
            />
          )}
        </StreamVaultShell>
      )}

      {/* Toast Notification */}
      {toastMessage && (
        <div
          role="status"
          className="fixed bottom-5 right-5 z-50 rounded-[8px] border px-4 py-2.5 text-[13px] font-medium shadow-lg"
          style={{
            backgroundColor: 'var(--sv-card-elevated)',
            borderColor: 'var(--sv-border)',
            color: 'var(--sv-text-primary)',
          }}
        >
          {toastMessage}
        </div>
      )}

      {/* Error Report Preview Modal */}
      {errorReportModal && (
        <div className="fixed inset-0 z-50 bg-black/60 flex items-center justify-center p-4">
          <div
            className="w-full max-w-lg rounded-[10px] border p-5 space-y-3 shadow-2xl"
            style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
          >
            <h3 className="text-[15.5px] font-semibold">Download Error Report</h3>
            <pre
              className="rounded-[8px] p-3 text-[12px] font-mono-tabular whitespace-pre-wrap max-h-64 overflow-y-auto sv-scroll"
              style={{ backgroundColor: 'var(--sv-input-bg)', color: 'var(--sv-text-secondary)' }}
            >
              {errorReportModal}
            </pre>
            <div className="flex items-center justify-end gap-2">
              <button
                type="button"
                onClick={() => {
                  const blob = new Blob([errorReportModal], { type: 'text/plain;charset=utf-8' });
                  const url = URL.createObjectURL(blob);
                  const a = document.createElement('a');
                  a.href = url;
                  a.download = 'youdm-error-report.txt';
                  a.click();
                  URL.revokeObjectURL(url);
                  setErrorReportModal(null);
                  showToast('Saved youdm-error-report.txt');
                }}
                className="px-4 py-2 rounded-[8px] text-[13px] font-semibold text-white cursor-pointer"
                style={{ backgroundColor: 'var(--sv-accent)' }}
              >
                Download .txt
              </button>
              <button
                type="button"
                onClick={() => setErrorReportModal(null)}
                className="px-4 py-2 rounded-[8px] border text-[13px] font-medium cursor-pointer"
                style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Delete File Confirmation Modal */}
      {deleteConfirmItem && (
        <div className="fixed inset-0 z-50 bg-black/60 flex items-center justify-center p-4">
          <div
            className="w-full max-w-md rounded-[10px] border p-5 space-y-3 shadow-2xl"
            style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
          >
            <h3 className="text-[15.5px] font-semibold">Confirm File Deletion</h3>
            <p className="text-[13px]" style={{ color: 'var(--sv-text-secondary)' }}>
              Delete <span className="font-semibold">{deleteConfirmItem.fileName}</span> from your library?
            </p>
            <div className="flex items-center justify-end gap-2 pt-1">
              <button
                type="button"
                onClick={() => setDeleteConfirmItem(null)}
                className="px-4 py-2 rounded-[8px] border text-[13px] font-medium cursor-pointer"
                style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={() => {
                  const target = deleteConfirmItem;
                  setLibrary((prev) => prev.filter((x) => x.id !== target.id));
                  setDeleteConfirmItem(null);
                  showToast(`Deleted ${target.fileName}`);
                }}
                className="px-4 py-2 rounded-[8px] text-[13px] font-semibold text-white cursor-pointer"
                style={{ backgroundColor: 'var(--sv-danger)' }}
              >
                Delete
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Exit Confirmation Modal */}
      {exitConfirmOpen && (
        <div className="fixed inset-0 z-50 bg-black/60 flex items-center justify-center p-4">
          <div
            className="w-full max-w-md rounded-[10px] border p-5 space-y-3 shadow-2xl"
            style={{ backgroundColor: 'var(--sv-card-bg)', borderColor: 'var(--sv-border)' }}
          >
            <h3 className="text-[15.5px] font-semibold">Confirm Exit</h3>
            <p className="text-[13px]" style={{ color: 'var(--sv-text-secondary)' }}>
              {activeTasks.length > 0
                ? `${activeTasks.length} download(s) are still active. Are you sure you want to close YouDM?`
                : 'Are you sure you want to close YouDM YouTube Downloader?'}
            </p>
            <div className="flex items-center justify-end gap-2 pt-1">
              <button
                type="button"
                onClick={() => setExitConfirmOpen(false)}
                className="px-4 py-2 rounded-[8px] border text-[13px] font-medium cursor-pointer"
                style={{ backgroundColor: 'var(--sv-card-elevated)', borderColor: 'var(--sv-border)' }}
              >
                Keep Running
              </button>
              <button
                type="button"
                onClick={() => {
                  setExitConfirmOpen(false);
                  setIsMinimized(true);
                }}
                className="px-4 py-2 rounded-[8px] text-[13px] font-semibold text-white cursor-pointer"
                style={{ backgroundColor: 'var(--sv-danger)' }}
              >
                Exit Preview
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
