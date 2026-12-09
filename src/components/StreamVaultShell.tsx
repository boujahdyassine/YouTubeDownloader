import React from 'react';
import {
  LayoutDashboard,
  PlusCircle,
  ListOrdered,
  History,
  FolderOpen,
  Settings,
  Info,
  Sun,
  Moon,
  Minus,
  Square,
  Copy,
  X,
} from 'lucide-react';
import type { AppLanguage, AppPage, AppThemeMode, LayoutDensity } from '../types/streamvault';
import type { LocalizationStrings } from '../data/localization';
import { YouDMLogo } from './YouDMLogo';

interface StreamVaultShellProps {
  currentPage: AppPage;
  onNavigate: (page: AppPage) => void;
  theme: AppThemeMode;
  onToggleTheme: () => void;
  density: LayoutDensity;
  language: AppLanguage;
  strings: LocalizationStrings;
  activeDownloadsCount: number;
  totalSpeedBytes: number;
  queueCount: number;
  isMaximized: boolean;
  onToggleMaximize: () => void;
  onMinimize: () => void;
  onRequestClose: () => void;
  updateAvailableVersion?: string | null;
  children: React.ReactNode;
}

export const StreamVaultShell: React.FC<StreamVaultShellProps> = ({
  currentPage,
  onNavigate,
  theme,
  onToggleTheme,
  density,
  language,
  strings,
  activeDownloadsCount,
  totalSpeedBytes,
  queueCount,
  isMaximized,
  onToggleMaximize,
  onMinimize,
  onRequestClose,
  updateAvailableVersion,
  children,
}) => {
  const isRtl = language === 'Arabic';

  const navItems: { page: AppPage; label: string; icon: React.ReactNode; badge?: number }[] = [
    { page: 'Dashboard', label: strings.Nav_Dashboard, icon: <LayoutDashboard className="w-4 h-4 shrink-0" /> },
    { page: 'NewDownload', label: strings.Nav_NewDownload, icon: <PlusCircle className="w-4 h-4 shrink-0" /> },
    {
      page: 'DownloadQueue',
      label: strings.Nav_Queue,
      icon: <ListOrdered className="w-4 h-4 shrink-0" />,
      badge: queueCount > 0 ? queueCount : undefined,
    },
    { page: 'DownloadHistory', label: strings.Nav_History, icon: <History className="w-4 h-4 shrink-0" /> },
    { page: 'Library', label: strings.Nav_Library, icon: <FolderOpen className="w-4 h-4 shrink-0" /> },
    { page: 'Settings', label: strings.Nav_Settings, icon: <Settings className="w-4 h-4 shrink-0" /> },
    { page: 'About', label: strings.Nav_About, icon: <Info className="w-4 h-4 shrink-0" /> },
  ];

  const currentPageTitle =
    navItems.find((item) => item.page === currentPage)?.label ?? strings.Nav_Dashboard;

  const formatSpeedCompact = (bps: number) => {
    if (bps <= 0) return '0 KB/s';
    const mb = bps / (1024 * 1024);
    if (mb >= 1) return `${mb.toFixed(1)} MB/s`;
    return `${(bps / 1024).toFixed(0)} KB/s`;
  };

  return (
    <div
      dir={isRtl ? 'rtl' : 'ltr'}
      className={`min-h-screen w-full flex items-center justify-center transition-colors duration-200 ${
        isMaximized ? 'p-0' : 'p-2 sm:p-4 lg:p-6'
      }`}
      style={{
        backgroundColor: theme === 'Dark' ? '#090a0d' : '#dfe3ea',
        color: 'var(--sv-text-primary)',
      }}
    >
      {/* Desktop Window Frame matching MainWindow.xaml (1260x790 default, expandable) */}
      <div
        className={`flex overflow-hidden border transition-all duration-200 ${
          isMaximized
            ? 'w-screen h-screen rounded-none'
            : 'w-full max-w-[1320px] h-[min(820px,calc(100vh-2rem))] rounded-[10px] shadow-2xl'
        }`}
        style={{
          backgroundColor: 'var(--sv-app-bg)',
          borderColor: 'var(--sv-border)',
        }}
      >
        {/* Fixed Left Sidebar (244px matching MainWindow.xaml) */}
        <aside
          className={`w-[228px] lg:w-[244px] shrink-0 flex flex-col ${
            isRtl ? 'border-l' : 'border-r'
          }`}
          style={{
            backgroundColor: 'var(--sv-sidebar-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          {/* Brand Header */}
          <div className="flex items-center gap-2.5 px-[18px] pt-[18px] pb-[22px]">
            <div
              className="w-8 h-8 rounded-[8px] flex items-center justify-center shrink-0"
              style={{ backgroundColor: 'var(--sv-accent)' }}
            >
              <YouDMLogo className="w-[21px] h-[21px] text-white" />
            </div>
            <div className="min-w-0">
              <div className="text-[15px] font-bold leading-tight truncate">YouDM</div>
              <div
                className="text-[11px] leading-tight truncate"
                style={{ color: 'var(--sv-text-secondary)' }}
              >
                YouTube Downloader
              </div>
            </div>
          </div>

          {/* Navigation Items */}
          <nav className="flex-1 px-3 space-y-1 overflow-y-auto sv-scroll" aria-label="Primary Navigation">
            {navItems.map((item) => {
              const isActive = currentPage === item.page;
              return (
                <button
                  key={item.page}
                  type="button"
                  onClick={() => onNavigate(item.page)}
                  className={`w-full flex items-center justify-between rounded-[8px] text-[13.5px] transition-colors duration-150 cursor-pointer whitespace-nowrap ${
                    density === 'Compact' ? 'px-3 py-2' : 'px-3.5 py-2.5'
                  }`}
                  style={{
                    backgroundColor: isActive ? 'var(--sv-accent-soft)' : 'transparent',
                    color: isActive ? 'var(--sv-accent-secondary)' : 'var(--sv-text-secondary)',
                    fontWeight: isActive ? 600 : 500,
                  }}
                >
                  <span className="flex items-center gap-[11px] min-w-0">
                    {item.icon}
                    <span className="truncate">{item.label}</span>
                  </span>
                  {item.badge !== undefined && (
                    <span
                      className="text-[11px] font-semibold tabular-nums px-1.5 py-0.5 rounded"
                      style={{
                        backgroundColor: 'var(--sv-card-elevated)',
                        color: isActive ? 'var(--sv-accent-secondary)' : 'var(--sv-text-secondary)',
                      }}
                    >
                      {item.badge}
                    </span>
                  )}
                </button>
              );
            })}
          </nav>

          {/* Bottom Sidebar: Version, Update Status & Theme Selector */}
          <div
            className="px-3.5 py-3 border-t flex items-center justify-between gap-2"
            style={{ borderColor: 'var(--sv-border)' }}
          >
            <div className="min-w-0">
              <div className="text-[12px] font-semibold tabular-nums">v1.4.0</div>
              <button
                type="button"
                onClick={() => onNavigate('About')}
                className="text-[11px] truncate block text-start hover:underline cursor-pointer"
                style={{
                  color: updateAvailableVersion ? 'var(--sv-accent-secondary)' : 'var(--sv-text-secondary)',
                }}
              >
                {updateAvailableVersion ? `Update ${updateAvailableVersion} ready` : 'Up to date'}
              </button>
            </div>
            <button
              type="button"
              onClick={onToggleTheme}
              title="Switch Dark / Light theme"
              aria-label="Switch Dark or Light theme"
              className="w-8 h-8 rounded-[7px] flex items-center justify-center transition-colors cursor-pointer hover:opacity-80"
              style={{
                backgroundColor: 'var(--sv-card-elevated)',
                color: 'var(--sv-text-secondary)',
              }}
            >
              {theme === 'Dark' ? <Sun className="w-4 h-4" /> : <Moon className="w-4 h-4" />}
            </button>
          </div>
        </aside>

        {/* Main Content Area */}
        <div className="flex-1 min-w-0 flex flex-col">
          {/* 54px Top Bar matching MainWindow.xaml */}
          <header
            className="h-[54px] shrink-0 border-b flex items-center justify-between gap-4 px-6 pr-3"
            style={{ borderColor: 'var(--sv-border)' }}
          >
            <h1 className="text-[17px] font-semibold truncate">{currentPageTitle}</h1>

            <div className="flex items-center gap-1.5 shrink-0">
              {/* Global Activity Indicator */}
              <button
                type="button"
                onClick={() => onNavigate('DownloadQueue')}
                className="flex items-center gap-2 rounded-[7px] border px-2.5 py-1.5 text-[12px] mr-1 cursor-pointer transition-colors"
                style={{
                  backgroundColor: 'var(--sv-card-elevated)',
                  borderColor: 'var(--sv-border)',
                  color: 'var(--sv-text-secondary)',
                }}
              >
                {activeDownloadsCount > 0 && (
                  <span
                    className="w-[7px] h-[7px] rounded-full shrink-0"
                    style={{ backgroundColor: 'var(--sv-accent)' }}
                  />
                )}
                <span className="tabular-nums whitespace-nowrap">
                  {activeDownloadsCount > 0
                    ? `${activeDownloadsCount} ${strings.Global_Active} · ${formatSpeedCompact(totalSpeedBytes)}`
                    : strings.Global_Idle}
                </span>
              </button>

              {/* Settings Shortcut */}
              <button
                type="button"
                onClick={() => onNavigate('Settings')}
                title="Settings"
                aria-label="Open Settings"
                className="w-8 h-8 rounded-[6px] flex items-center justify-center cursor-pointer transition-colors hover:opacity-80"
                style={{ color: 'var(--sv-text-secondary)' }}
              >
                <Settings className="w-[15px] h-[15px]" />
              </button>

              {/* Window Controls */}
              <button
                type="button"
                onClick={onMinimize}
                title="Minimize"
                aria-label="Minimize window"
                className="w-8 h-8 rounded-[6px] flex items-center justify-center cursor-pointer transition-colors hover:opacity-80"
                style={{ color: 'var(--sv-text-secondary)' }}
              >
                <Minus className="w-3.5 h-3.5" />
              </button>

              <button
                type="button"
                onClick={onToggleMaximize}
                title={isMaximized ? 'Restore window size' : 'Maximize to fill screen'}
                aria-label="Maximize or Restore window"
                className="w-8 h-8 rounded-[6px] flex items-center justify-center cursor-pointer transition-colors hover:opacity-80"
                style={{ color: 'var(--sv-text-secondary)' }}
              >
                {isMaximized ? <Copy className="w-3 h-3" /> : <Square className="w-3 h-3" />}
              </button>

              <button
                type="button"
                onClick={onRequestClose}
                title="Close"
                aria-label="Close application"
                className="w-8 h-8 rounded-[6px] flex items-center justify-center cursor-pointer transition-colors hover:bg-red-500/20 hover:text-red-400"
                style={{ color: 'var(--sv-text-secondary)' }}
              >
                <X className="w-3.5 h-3.5" />
              </button>
            </div>
          </header>

          {/* Active Page Viewport */}
          <main className="flex-1 min-h-0 overflow-hidden flex flex-col">
            {children}
          </main>
        </div>
      </div>
    </div>
  );
};
