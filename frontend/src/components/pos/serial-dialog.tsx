'use client';

import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { interpretScan } from '@/lib/scan/gs1';
import type { VariantInfo } from '@/lib/types';

/** Asks the serial of the unit being sold: scanner or keyboard, a GS1 code gives its AI (21) serial. */
export function SerialDialog({ variant, onSerial, onClose }: { variant: VariantInfo; onSerial: (serial: string) => Promise<boolean>; onClose: () => void }) {
  const t = useTranslations('pos');
  const tc = useTranslations('common');
  const [value, setValue] = useState('');

  const submit = async () => {
    const raw = value.trim();
    if (!raw) return;
    const serial = interpretScan(raw).gs1?.serial ?? raw;
    if (!(await onSerial(serial))) setValue('');
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-sm">
        <DialogHeader><DialogTitle>{t('serialTitle')}</DialogTitle></DialogHeader>
        <form className="flex flex-col gap-2" onSubmit={(e) => { e.preventDefault(); void submit(); }}>
          <p className="text-muted-foreground text-sm"><bdi>{variant.name}</bdi> · <span className="font-mono" dir="ltr">{variant.sku}</span></p>
          <Label htmlFor="pos-serial">{t('serialHint')}</Label>
          <Input id="pos-serial" autoFocus autoComplete="off" className="h-11 font-mono" dir="ltr" placeholder={t('serialPlaceholder')} value={value} onChange={(e) => setValue(e.target.value)} />
          <DialogFooter className="mt-2">
            <Button type="button" variant="outline" onClick={onClose}>{tc('cancel')}</Button>
            <Button type="submit" disabled={!value.trim()}>{tc('add')}</Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
