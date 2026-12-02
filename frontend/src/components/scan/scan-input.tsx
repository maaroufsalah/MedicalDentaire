'use client';

import { ScanLine } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Input } from '@/components/ui/input';
import { interpretScan, type ScanResult } from '@/lib/scan/gs1';
import { cn } from '@/lib/utils';
import { CameraScanner } from './camera-scanner';

/**
 * Large, always-focused scan field for scan-driven screens (receipt, picking, inventory, POS).
 * A scanner types the code and Enter; manual typing + Enter works the same. The field flashes
 * green or red depending on what `onScan` reports, then clears itself for the next scan.
 */
export function ScanInput({ onScan, placeholder, autoFocus = true, className }: {
  onScan: (result: ScanResult) => Promise<boolean> | boolean; placeholder?: string; autoFocus?: boolean; className?: string;
}) {
  const [value, setValue] = useState('');
  const [flash, setFlash] = useState<'ok' | 'error' | null>(null);
  const ref = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (!autoFocus) return;
    ref.current?.focus();
    // Refocus after clicks elsewhere so the next scan always lands here (zero click).
    const refocus = () => setTimeout(() => {
      const active = document.activeElement;
      if (!active || active === document.body) ref.current?.focus();
    }, 50);
    window.addEventListener('click', refocus);
    return () => window.removeEventListener('click', refocus);
  }, [autoFocus]);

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
