'use client';

import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { applyKey, Keypad } from './keypad';
import { parseAmount } from './types';

export type DiscountScope = 'line' | 'ticket';

/**
 * Number entry on the keypad (quantity of a line, discount in %). The discount can target the selected line
 * or every line of the ticket; physical keyboard digits work too.
 */
export function KeypadDialog({ title, description, initial, suffix, max, scopes, onConfirm, onClose }: {
  title: string; description?: string; initial: number; suffix?: string; max?: number;
  scopes?: { value: DiscountScope; label: string }[];
  onConfirm: (value: number, scope?: DiscountScope) => void; onClose: () => void;
}) {
  const t = useTranslations('common');
  const [value, setValue] = useState(initial > 0 ? String(initial) : '');
  const [scope, setScope] = useState<DiscountScope | undefined>(scopes?.[0]?.value);
  const number = parseAmount(value);
  const invalid = max != null && number > max;

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-sm">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          {description && <DialogDescription>{description}</DialogDescription>}
        </DialogHeader>
        <form className="flex flex-col gap-3" onSubmit={(e) => { e.preventDefault(); if (!invalid) onConfirm(number, scope); }}>
          {scopes && scopes.length > 1 && (
            <div className="grid grid-cols-2 gap-2" role="radiogroup">
              {scopes.map((s) => (
                <Button key={s.value} type="button" role="radio" aria-checked={scope === s.value} variant={scope === s.value ? 'default' : 'outline'} onClick={() => setScope(s.value)}>
                  {s.label}
                </Button>
              ))}
            </div>
          )}
          <div className="relative">
            <Input autoFocus dir="ltr" inputMode="decimal" aria-label={title} value={value} onChange={(e) => setValue(e.target.value.replace(/[^\d.,]/g, ''))}
              className={cn('tabular h-14 text-end text-3xl font-semibold', suffix && 'pe-10', invalid && 'border-destructive')} />
            {suffix && <span className="text-muted-foreground pointer-events-none absolute end-3 top-1/2 -translate-y-1/2 text-lg">{suffix}</span>}
          </div>
          <Keypad onKey={(k) => setValue((v) => applyKey(v.replace(',', '.'), k))} />
          <DialogFooter>
            <Button type="button" variant="outline" onClick={onClose}>{t('cancel')}</Button>
            <Button type="submit" disabled={invalid}>{t('confirm')}</Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
