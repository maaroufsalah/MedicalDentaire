'use client';

import { Delete } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

const KEYS = ['7', '8', '9', '4', '5', '6', '1', '2', '3', '00', '0', '.'] as const;

/** Applies one keypad key to a typed amount (Western digits, one decimal separator, two decimals at most). */
export function applyKey(value: string, key: string): string {
  if (key === 'back') return value.slice(0, -1);
  if (key === 'clear') return '';
  if (key === '.') return value.includes('.') ? value : (value || '0') + '.';
  const next = value === '0' ? key.replace(/^0+/, '') || '0' : value + key;
  const [, decimals] = next.split('.');
  return decimals && decimals.length > 2 ? value : next.slice(0, 12);
}

/** Touch numeric keypad of the till: always laid out left-to-right like a calculator, in every language. */
export function Keypad({ onKey, className }: { onKey: (key: string) => void; className?: string }) {
  const t = useTranslations('pos.keypad');
  return (
    <div dir="ltr" className={cn('grid grid-cols-3 gap-2', className)}>
      {KEYS.map((k) => (
        <Button key={k} type="button" variant="outline" className="tabular h-14 text-xl font-semibold" onClick={() => onKey(k)}>{k}</Button>
      ))}
      <Button type="button" variant="outline" className="h-12 text-base" onClick={() => onKey('clear')}>{t('clear')}</Button>
      <Button type="button" variant="outline" className="col-span-2 h-12" aria-label={t('back')} onClick={() => onKey('back')}><Delete className="size-5" /></Button>
    </div>
  );
}
