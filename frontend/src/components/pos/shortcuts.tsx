'use client';

import { useTranslations } from 'next-intl';
import { useEffect, useRef } from 'react';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';

/** Function keys of the till, in the order of the help overlay. */
export const SHORTCUTS = ['F1', 'F2', 'F3', 'F4', 'F5', 'F6', 'F7', 'F8', 'F9', 'F10', 'F11', 'F12'] as const;
export type ShortcutKey = (typeof SHORTCUTS)[number];

/** Overlays that own the keyboard while open (the till's shortcuts pause). */
const OVERLAY = '[role="dialog"], [role="alertdialog"], [role="menu"], [role="listbox"]';

/**
 * F1–F12 on the main till screen. The browser meaning of these keys (help, search, reload, full screen…) is
 * cancelled so a keyboard till behaves the same in every browser; nothing fires while a dialog is open.
 */
export function useShortcuts(handlers: Partial<Record<ShortcutKey, () => void>>, enabled = true) {
  const ref = useRef(handlers);
  useEffect(() => {
    ref.current = handlers;
  });
  useEffect(() => {
    if (!enabled) return;
    const onKey = (e: KeyboardEvent) => {
      if (!(SHORTCUTS as readonly string[]).includes(e.key)) return;
      if (document.querySelector(OVERLAY)) return;
      const run = ref.current[e.key as ShortcutKey];
      if (!run) return;
      e.preventDefault();
      run();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [enabled]);
}

/** Help overlay (F1): every function key with what it does on this screen. */
export function ShortcutsHelp({ onClose }: { onClose: () => void }) {
  const t = useTranslations('pos.shortcuts');
  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{t('title')}</DialogTitle>
          <DialogDescription>{t('hint')}</DialogDescription>
        </DialogHeader>
        <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
          {SHORTCUTS.map((k) => (
            <div key={k} className="contents">
              <dt><kbd dir="ltr" className="bg-muted rounded-md border px-2 py-0.5 font-mono text-xs">{k}</kbd></dt>
              <dd>{t(k)}</dd>
            </div>
          ))}
          <div className="contents">
            <dt><kbd dir="ltr" className="bg-muted rounded-md border px-2 py-0.5 font-mono text-xs">Esc</kbd></dt>
            <dd>{t('Escape')}</dd>
          </div>
        </dl>
        <p className="text-muted-foreground text-xs">{t('scanAlways')}</p>
      </DialogContent>
    </Dialog>
  );
}
