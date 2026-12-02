import { useSyncExternalStore } from 'react';

/**
 * Scan feedback without audio files: a short high beep for OK, a low double beep for errors,
 * plus a vibration on phones. Muted by a per-device preference (user menu → "Sons").
 */
let ctx: AudioContext | null = null;
const MUTE_KEY = 'md.scan.mute';
const listeners = new Set<() => void>();

export function isMuted() {
  try {
    return localStorage.getItem(MUTE_KEY) === '1';
  } catch {
    return false;
  }
}

export function setMuted(muted: boolean) {
  try {
    localStorage.setItem(MUTE_KEY, muted ? '1' : '0');
  } catch {
    /* ignore */
  }
  listeners.forEach((l) => l());
}

function subscribe(listener: () => void) {
  listeners.add(listener);
  // Another tab of the same device changing the preference.
  const onStorage = (e: StorageEvent) => { if (e.key === MUTE_KEY) listener(); };
  window.addEventListener('storage', onStorage);
  return () => {
    listeners.delete(listener);
    window.removeEventListener('storage', onStorage);
  };
}

/** Current mute preference, re-rendering when it changes; sounds are on during server rendering. */
export function useMuted() {
  return useSyncExternalStore(subscribe, isMuted, () => false);
}

function tone(frequency: number, start: number, duration: number) {
  if (!ctx) return;
  const osc = ctx.createOscillator();
  const gain = ctx.createGain();
  osc.frequency.value = frequency;
  osc.type = 'square';
  gain.gain.setValueAtTime(0.08, ctx.currentTime + start);
  gain.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + start + duration);
  osc.connect(gain).connect(ctx.destination);
  osc.start(ctx.currentTime + start);
  osc.stop(ctx.currentTime + start + duration + 0.02);
}

export function beep(kind: 'ok' | 'error') {
  if (typeof window === 'undefined') return;
  if (kind === 'error') navigator.vibrate?.(200);
  if (isMuted()) return;
  try {
    ctx ??= new AudioContext();
    if (kind === 'ok') tone(880, 0, 0.08);
    else {
      tone(220, 0, 0.12);
      tone(220, 0.18, 0.12);
    }
  } catch {
    /* audio unavailable */
  }
}
