'use client';

import { ScanLine } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Input } from '@/components/ui/input';
import { interpretScan, type ScanResult } from '@/lib/scan/gs1';
import { cn } from '@/lib/utils';
import { CameraScanner } from './camera-scanner';

/** Overlays that own the focus while open: dialogs, sheets, menus, popovers, select lists. */
const OVERLAY = '[role="dialog"], [role="alertdialog"], [role="menu"], [role="listbox"]';

/** Fields the user types or picks a value in: focus must never be taken from them. */
function isEditable(el: Element | null): boolean {
  if (!el || !(el instanceof HTMLElement)) return false;
  if (el.isContentEditable) return true;
  if (el instanceof HTMLTextAreaElement || el instanceof HTMLSelectElement) return true;
  if (el instanceof HTMLInputElement) return !['button', 'submit', 'reset', 'checkbox', 'radio', 'file', 'image', 'color', 'range'].includes(el.type);
  return el.matches('[role="combobox"], [role="spinbutton"], [role="textbox"], [role="slider"]');
}

/**
 * Large, always-focused scan field for scan-driven screens (receipt, picking, inventory, POS).
 * A scanner types the code and Enter; manual typing + Enter works the same. The field flashes
 * green or red depending on what `onScan` reports, then clears itself for the next scan.
 *
 * `sticky` (tablets at the dock or the counter): the field also takes the focus back after a dialog
 * closes and after a click anywhere that is not a field, so a scan never lands on a button. It never
 * takes it from another input, nor while an overlay is open.
 */
export function ScanInput({ onScan, placeholder, autoFocus = true, sticky = false, className }: {
  onScan: (result: ScanResult) => Promise<boolean> | boolean; placeholder?: string; autoFocus?: boolean; sticky?: boolean; className?: string;
}) {
  const [value, setValue] = useState('');
  const [flash, setFlash] = useState<'ok' | 'error' | null>(null);
  const ref = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (!autoFocus && !sticky) return;
    if (autoFocus) ref.current?.focus();
    const canTake = () => {
      const input = ref.current;
      if (!input || input.disabled || !input.isConnected || input.offsetParent === null) return false;
      if (document.querySelector(OVERLAY)) return false;
      const active = document.activeElement;
      if (active === input) return false;
      if (!sticky) return !active || active === document.body;
      return !isEditable(active);
    };
    const refocus = () => setTimeout(() => { if (canTake()) ref.current?.focus({ preventScroll: true }); }, 50);

    // Refocus after clicks elsewhere so the next scan always lands here (zero click).
    window.addEventListener('click', refocus);
    if (!sticky) return () => window.removeEventListener('click', refocus);

    // A dialog closing hands the focus back to its trigger: take it once the last overlay is gone.
    let open = Boolean(document.querySelector(OVERLAY));
    const observer = new MutationObserver(() => {
      const now = Boolean(document.querySelector(OVERLAY));
      if (open && !now) refocus();
      open = now;
    });
    observer.observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['role', 'data-state'] });
    window.addEventListener('focus', refocus);
    return () => {
      window.removeEventListener('click', refocus);
      window.removeEventListener('focus', refocus);
      observer.disconnect();
    };
  }, [autoFocus, sticky]);

  const submit = async (raw: string) => {
    if (!raw.trim()) return;
    setValue('');
    const ok = await onScan(interpretScan(raw));
    setFlash(ok ? 'ok' : 'error');
    setTimeout(() => setFlash(null), 600);
  };

  return (
    <div className={cn('flex items-center gap-2', className)}>
      <div className="relative flex-1">
        <ScanLine className="text-muted-foreground pointer-events-none absolute start-3 top-1/2 size-5 -translate-y-1/2" />
        <Input
          ref={ref}
          data-scan-target
          value={value}
          dir="ltr"
          inputMode="none"
          onChange={(e) => setValue(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter') {
              e.preventDefault();
              void submit(value);
            }
          }}
          placeholder={placeholder}
          className={cn('h-12 ps-11 font-mono text-base transition-colors',
            flash === 'ok' && 'border-success bg-success-subtle', flash === 'error' && 'border-destructive bg-destructive-subtle animate-[shake_0.3s]')}
        />
      </div>
      <CameraScanner onScan={(r) => void submit(r.raw)} />
    </div>
  );
}
