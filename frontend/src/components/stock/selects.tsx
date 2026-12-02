'use client';

import { useTranslations } from 'next-intl';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { cn } from '@/lib/utils';
import { useWarehouses } from './use-warehouses';

export function WarehouseSelect({ value, onChange, allowAll, className, disabled }: { value?: string | null; onChange: (id: string | null) => void; allowAll?: boolean; className?: string; disabled?: boolean }) {
  const t = useTranslations('stock');
  const { warehouses } = useWarehouses();
  return (
    <Select value={value ?? 'all'} onValueChange={(v) => onChange(v === 'all' ? null : v)} disabled={disabled}>
      <SelectTrigger className={cn('h-9 w-56', className)}><SelectValue placeholder={t('warehouse')} /></SelectTrigger>
      <SelectContent>
        {allowAll && <SelectItem value="all">{t('allWarehouses')}</SelectItem>}
        {warehouses.map((w) => <SelectItem key={w.id} value={w.id}>{w.name}</SelectItem>)}
      </SelectContent>
    </Select>
  );
}

export function LocationSelect({ warehouseId, value, onChange, className, disabled }: { warehouseId?: string | null; value?: string | null; onChange: (id: string) => void; className?: string; disabled?: boolean }) {
  const t = useTranslations('stock');
  const { byId } = useWarehouses();
  const locations = byId(warehouseId)?.locations ?? [];
  return (
    <Select value={value ?? undefined} onValueChange={onChange} disabled={disabled || locations.length === 0}>
      <SelectTrigger className={cn('h-9 w-40', className)}><SelectValue placeholder={t('location')} /></SelectTrigger>
      <SelectContent>
        {locations.map((l) => <SelectItem key={l.id} value={l.id}><span className="font-mono" dir="ltr">{l.code}</span>{l.name && <span className="text-muted-foreground ms-2 text-xs">{l.name}</span>}</SelectItem>)}
      </SelectContent>
    </Select>
  );
}
