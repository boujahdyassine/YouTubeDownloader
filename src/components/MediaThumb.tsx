import React from 'react';
import type { ThumbTheme } from '../types/streamvault';

interface MediaThumbProps {
  theme: ThumbTheme;
  className?: string;
  squareArt?: boolean;
}

const THEME_CONFIG: Record<
  ThumbTheme,
  { bg1: string; bg2: string; accent: string; accent2: string; pattern: 'bars' | 'grid' | 'waves' | 'rings' | 'horizon' | 'peaks' }
> = {
  synth: {
    bg1: '#1a1033',
    bg2: '#3b155f',
    accent: '#a78bfa',
    accent2: '#f472b6',
    pattern: 'horizon',
  },
  tech: {
    bg1: '#0f172a',
    bg2: '#1e293b',
    accent: '#38bdf8',
    accent2: '#818cf8',
    pattern: 'grid',
  },
  music: {
    bg1: '#111827',
    bg2: '#312e81',
    accent: '#c084fc',
    accent2: '#34d399',
    pattern: 'bars',
  },
  podcast: {
    bg1: '#18181b',
    bg2: '#3f1d2b',
    accent: '#fb7185',
    accent2: '#f59e0b',
    pattern: 'rings',
  },
  cinema: {
    bg1: '#0c1220',
    bg2: '#1f2a44',
    accent: '#60a5fa',
    accent2: '#a78bfa',
    pattern: 'waves',
  },
  nature: {
    bg1: '#0b221e',
    bg2: '#143d35',
    accent: '#34d399',
    accent2: '#2dd4bf',
    pattern: 'peaks',
  },
};

export const MediaThumb: React.FC<MediaThumbProps> = ({ theme, className = '', squareArt = false }) => {
  const cfg = THEME_CONFIG[theme] ?? THEME_CONFIG.synth;
  const gradId = `sv-grad-${theme}-${squareArt ? 'sq' : 'wide'}`;

  return (
    <div
      className={`relative overflow-hidden select-none ${className}`}
      style={{ background: `linear-gradient(135deg, ${cfg.bg1}, ${cfg.bg2})` }}
    >
      <svg
        viewBox="0 0 320 180"
        preserveAspectRatio="xMidYMid slice"
        className="w-full h-full block"
        aria-hidden="true"
      >
        <defs>
          <linearGradient id={gradId} x1="0%" y1="0%" x2="100%" y2="100%">
            <stop offset="0%" stopColor={cfg.accent} stopOpacity="0.45" />
            <stop offset="100%" stopColor={cfg.accent2} stopOpacity="0.2" />
          </linearGradient>
        </defs>

        <circle cx="265" cy="40" r="68" fill={`url(#${gradId})`} />

        {cfg.pattern === 'horizon' && (
          <>
            <circle cx="160" cy="92" r="42" fill={cfg.accent2} fillOpacity="0.28" />
            <path d="M0 116 L320 116 M0 132 L320 132 M0 152 L320 152" stroke={cfg.accent} strokeOpacity="0.35" strokeWidth="1.5" />
            <path d="M40 180 L130 116 M160 180 L160 116 M280 180 L190 116" stroke={cfg.accent} strokeOpacity="0.25" strokeWidth="1.2" />
          </>
        )}

        {cfg.pattern === 'grid' && (
          <>
            <rect x="28" y="28" width="110" height="72" rx="8" fill="none" stroke={cfg.accent} strokeOpacity="0.4" strokeWidth="2" />
            <rect x="44" y="48" width="76" height="8" rx="4" fill={cfg.accent} fillOpacity="0.5" />
            <rect x="44" y="66" width="52" height="8" rx="4" fill={cfg.accent2} fillOpacity="0.45" />
            <circle cx="235" cy="110" r="32" fill="none" stroke={cfg.accent2} strokeOpacity="0.35" strokeWidth="2" />
          </>
        )}

        {cfg.pattern === 'bars' && (
          <g fill={cfg.accent} fillOpacity="0.55">
            <rect x="64" y="88" width="12" height="44" rx="6" />
            <rect x="88" y="54" width="12" height="78" rx="6" />
            <rect x="112" y="38" width="12" height="94" rx="6" fill={cfg.accent2} fillOpacity="0.7" />
            <rect x="136" y="66" width="12" height="66" rx="6" />
            <rect x="160" y="48" width="12" height="84" rx="6" />
            <rect x="184" y="76" width="12" height="56" rx="6" fill={cfg.accent2} fillOpacity="0.6" />
            <rect x="208" y="96" width="12" height="36" rx="6" />
          </g>
        )}

        {cfg.pattern === 'rings' && (
          <>
            <circle cx="160" cy="90" r="24" fill={cfg.accent} fillOpacity="0.35" />
            <circle cx="160" cy="90" r="44" fill="none" stroke={cfg.accent} strokeOpacity="0.35" strokeWidth="2" />
            <circle cx="160" cy="90" r="68" fill="none" stroke={cfg.accent2} strokeOpacity="0.24" strokeWidth="1.5" />
          </>
        )}

        {cfg.pattern === 'waves' && (
          <>
            <path d="M0 120 Q80 75 160 115 T320 100 L320 180 L0 180 Z" fill={cfg.accent} fillOpacity="0.22" />
            <path d="M0 140 Q95 95 190 135 T320 125 L320 180 L0 180 Z" fill={cfg.accent2} fillOpacity="0.2" />
          </>
        )}

        {cfg.pattern === 'peaks' && (
          <>
            <path d="M0 155 L75 82 L142 132 L212 68 L320 150 L320 180 L0 180 Z" fill={cfg.accent} fillOpacity="0.26" />
            <path d="M40 180 L145 102 L245 160 L320 120 L320 180 Z" fill={cfg.accent2} fillOpacity="0.22" />
          </>
        )}
      </svg>

      {squareArt && (
        <div
          className="absolute inset-y-0 left-1/2 -translate-x-1/2 aspect-square border border-white/25 pointer-events-none"
          title="1:1 square music cover crop"
        />
      )}
    </div>
  );
};
