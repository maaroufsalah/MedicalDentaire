'use client';

import { useEffect, useRef } from 'react';
import { interpretScan, type ScanResult } from './gs1';

/**
 * Global listener for USB/Bluetooth scanners in keyboard (HID) mode. A scanner "types" a burst of
 * characters a few milliseconds apart and ends with Enter; a human never types that fast. Bursts
 * typed into a regular text field are left alone, except in fields marked `data-scan-target`.
 */
export function useScanner(onScan: (result: ScanResult) => void, { enabled = true, minLength = 4, maxGapMs = 35 } = {}) {
  const buffer = useRef('');
  const last = useRef(0);
  const handler = useRef(onScan);
  useEffect(() => {
    handler.current = onScan;
  }, [onScan]);

  useEffect(() => {
    if (!enabled) return;
    const onKey = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement | null;
      const typing = target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.isContentEditable);
      if (typing && !target.hasAttribute('data-scan-target')) return;

      const now = performance.now();
      if (now - last.current > maxGapMs) buffer.current = '';
      last.current = now;

      if (e.key === 'Enter') {
        if (buffer.current.length >= minLength) {
          e.preventDefault();
          const raw = buffer.current;
          buffer.current = '';
          handler.current(interpretScan(raw));
        }
        buffer.current = '';
        return;
      }
      // Scanners send the GS1 separator as Ctrl+] or as the raw character; keep it.
      if (e.key.length === 1) buffer.current += e.key;
      else if (e.key === 'GroupSeparator' || (e.ctrlKey && e.key === ']')) buffer.current += String.fromCharCode(29);
    };
    window.addEventListener('keydown', onKey, true);
    return () => window.removeEventListener('keydown', onKey, true);
  }, [enabled, minLength, maxGapMs]);
}
