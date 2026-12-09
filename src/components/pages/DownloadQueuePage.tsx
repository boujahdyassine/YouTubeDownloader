import React from 'react';
import { Pause, Play, RefreshCw, Folder, X, Trash2, ListOrdered } from 'lucide-react';
import type { DownloadTaskItem, LayoutDensity } from '../../types/streamvault';
import type { LocalizationStrings } from '../../data/localization';
import { formatBytes, formatEta, formatSpeed, getStatusColor } from '../../utils/formatters';
import { MediaThumb } from '../MediaThumb';

interface DownloadQueuePageProps {
  strings: LocalizationStrings;
  density: LayoutDensity;
  tasks: DownloadTaskItem[];
  onPause: (id: string) => void;
  onResume: (id: string) => void;
  onRetry: (id: string) => void;
  onRetryAllFailed: () => void;
  onCancel: (id: string) => void;
  onRemove: (id: string) => void;
  onClearCompleted: () => void;
  onOpenFolder: (task: DownloadTaskItem) => void;
  onCopyErrorReport: () => void;
  onSaveErrorReport: () => void;
}

export const DownloadQueuePage: React.FC<DownloadQueuePageProps> = ({
  strings,
  density,
  tasks,
  onPause,
  onResume,
  onRetry,
  onRetryAllFailed,
  onCancel,
  onRemove,
  onClearCompleted,
  onOpenFolder,
  onCopyErrorReport,
  onSaveErrorReport,
}) => {
  const padClass = density === 'Compact' ? 'p-4' : 'p-6';
  const cardPad = density === 'Compact' ? 'p-3.5' : 'p-4';
  const hasFailedTasks = tasks.some((t) => t.status === 'Failed');

  return (
    <div className={`flex-1 flex flex-col min-h-0 ${padClass}`}>
      <div className="flex flex-wrap items-center justify-between gap-3 mb-4 shrink-0">
        <p className="text-[13.5px]" style={{ color: 'var(--sv-text-secondary)' }}>
          {strings.Queue_Subtitle}
        </p>

        <div className="flex flex-wrap items-center gap-2">
          {hasFailedTasks && (
            <>
              <button
                type="button"
                onClick={onRetryAllFailed}
                className="px-3 py-1.5 rounded-[7px] border text-[12.5px] font-medium cursor-pointer hover:opacity-85 whitespace-nowrap"
                style={{
                  backgroundColor: 'var(--sv-card-elevated)',
                  borderColor: 'var(--sv-border)',
                }}
              >
                Retry Failed
              </button>
              <button
                type="button"
                onClick={onCopyErrorReport}
                className="px-3 py-1.5 rounded-[7px] border text-[12.5px] font-medium cursor-pointer hover:opacity-85 whitespace-nowrap"
                style={{
                  backgroundColor: 'var(--sv-card-elevated)',
                  borderColor: 'var(--sv-border)',
                }}
              >
                Copy Error Report
              </button>
              <button
                type="button"
                onClick={onSaveErrorReport}
                className="px-3 py-1.5 rounded-[7px] border text-[12.5px] font-medium cursor-pointer hover:opacity-85 whitespace-nowrap"
                style={{
                  backgroundColor: 'var(--sv-card-elevated)',
                  borderColor: 'var(--sv-border)',
                }}
              >
                Save Error Report
              </button>
            </>
          )}
          <button
            type="button"
            onClick={onClearCompleted}
            className="px-3 py-1.5 rounded-[7px] border text-[12.5px] font-medium cursor-pointer hover:opacity-85 whitespace-nowrap"
            style={{
              backgroundColor: 'var(--sv-card-elevated)',
              borderColor: 'var(--sv-border)',
            }}
          >
            Clear Completed
          </button>
        </div>
      </div>

      {tasks.length === 0 ? (
        <div
          className="flex-1 rounded-[10px] border flex flex-col items-center justify-center text-center p-8"
          style={{
            backgroundColor: 'var(--sv-card-bg)',
            borderColor: 'var(--sv-border)',
          }}
        >
          <ListOrdered className="w-9 h-9 mb-3 opacity-60" style={{ color: 'var(--sv-text-secondary)' }} />
          <div className="text-[15px] font-semibold">{strings.Empty_QueueTitle}</div>
          <p className="text-[13px] mt-1.5 max-w-md" style={{ color: 'var(--sv-text-secondary)' }}>
            {strings.Empty_QueueDesc}
          </p>
        </div>
      ) : (
        <div className="flex-1 overflow-y-auto sv-scroll space-y-3 pr-1">
          {tasks.map((task) => {
            const isActive =
              task.status === 'Fetching' ||
              task.status === 'Downloading' ||
              task.status === 'Converting' ||
              task.status === 'Tagging';
            const canPause = isActive || task.status === 'Queued';
            const canResume = task.status === 'Paused';
            const canRetry = task.status === 'Failed' || task.status === 'Cancelled';
            const canOpenFolder = task.status === 'Completed';
            const canCancel = isActive || task.status === 'Queued' || task.status === 'Paused';

            return (
              <div
                key={task.id}
                className={`rounded-[10px] border ${cardPad} flex flex-col sm:flex-row sm:items-center gap-3.5`}
                style={{
                  backgroundColor: 'var(--sv-card-bg)',
                  borderColor: 'var(--sv-border)',
                }}
              >
                <div className="w-[96px] h-[54px] rounded-[7px] overflow-hidden shrink-0">
                  <MediaThumb theme={task.thumbTheme} className="w-full h-full" />
                </div>

                <div className="flex-1 min-w-0">
                  <div className="flex items-center justify-between gap-2">
                    <div className="text-[14px] font-semibold truncate">{task.title}</div>
                    <span
                      className="text-[12.5px] font-semibold shrink-0"
                      style={{ color: getStatusColor(task.status) }}
                    >
                      {task.status}
                    </span>
                  </div>

                  <div className="text-[12px] mt-0.5 mb-2" style={{ color: 'var(--sv-text-secondary)' }}>
                    {task.channelName} · {task.formatLabel} · {task.qualityLabel}
                  </div>

                  {/* Progress Bar */}
                  <div
                    className="h-1.5 w-full rounded-full overflow-hidden mb-1.5"
                    style={{ backgroundColor: 'var(--sv-card-elevated)' }}
                  >
                    <div
                      className="h-full rounded-full transition-all duration-300"
                      style={{
                        width: `${Math.min(100, Math.max(0, task.progressPercentage))}%`,
                        backgroundColor:
                          task.status === 'Failed'
                            ? 'var(--sv-danger)'
                            : task.status === 'Completed'
                            ? 'var(--sv-success)'
                            : task.status === 'Paused'
                            ? 'var(--sv-warning)'
                            : 'var(--sv-accent)',
                      }}
                    />
                  </div>

                  <div
                    className="flex flex-wrap items-center justify-between gap-2 text-[11.5px] tabular-nums"
                    style={{ color: 'var(--sv-text-secondary)' }}
                  >
                    <span>
                      {task.progressPercentage.toFixed(1)}% · {formatBytes(task.downloadedBytes)} /{' '}
                      {formatBytes(task.totalBytes)} · {formatSpeed(task.bytesPerSecond)} · ETA:{' '}
                      {formatEta(task.estimatedRemainingSeconds)}
                    </span>
                    <span>{task.statusDetail}</span>
                  </div>

                  {task.errorMessage && (
                    <div className="text-[12px] mt-1.5" style={{ color: 'var(--sv-danger)' }}>
                      {task.errorMessage}
                    </div>
                  )}
                </div>

                {/* Row Action Buttons */}
                <div className="flex items-center gap-1 shrink-0">
                  {canPause && (
                    <button
                      type="button"
                      onClick={() => onPause(task.id)}
                      title="Pause"
                      aria-label={`Pause ${task.title}`}
                      className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                      style={{ color: 'var(--sv-text-primary)' }}
                    >
                      <Pause className="w-3.5 h-3.5" />
                    </button>
                  )}
                  {canResume && (
                    <button
                      type="button"
                      onClick={() => onResume(task.id)}
                      title="Resume"
                      aria-label={`Resume ${task.title}`}
                      className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                      style={{ color: 'var(--sv-accent-secondary)' }}
                    >
                      <Play className="w-3.5 h-3.5" />
                    </button>
                  )}
                  {canRetry && (
                    <button
                      type="button"
                      onClick={() => onRetry(task.id)}
                      title="Retry"
                      aria-label={`Retry ${task.title}`}
                      className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                      style={{ color: 'var(--sv-accent-secondary)' }}
                    >
                      <RefreshCw className="w-3.5 h-3.5" />
                    </button>
                  )}
                  {canOpenFolder && (
                    <button
                      type="button"
                      onClick={() => onOpenFolder(task)}
                      title="Open output folder"
                      aria-label={`Open folder for ${task.title}`}
                      className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                      style={{ color: 'var(--sv-success)' }}
                    >
                      <Folder className="w-3.5 h-3.5" />
                    </button>
                  )}
                  {canCancel && (
                    <button
                      type="button"
                      onClick={() => onCancel(task.id)}
                      title="Cancel"
                      aria-label={`Cancel ${task.title}`}
                      className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                      style={{ color: 'var(--sv-danger)' }}
                    >
                      <X className="w-3.5 h-3.5" />
                    </button>
                  )}
                  <button
                    type="button"
                    onClick={() => onRemove(task.id)}
                    title="Remove from queue"
                    aria-label={`Remove ${task.title}`}
                    className="w-8 h-8 rounded-[7px] flex items-center justify-center cursor-pointer hover:opacity-80"
                    style={{ color: 'var(--sv-text-secondary)' }}
                  >
                    <Trash2 className="w-3.5 h-3.5" />
                  </button>
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
};
