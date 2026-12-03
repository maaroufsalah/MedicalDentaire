'use client';

import { Download, FileSpreadsheet, Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import type { ListParams } from '@/hooks/use-list-params';
import { api, toSearch, type Paged, type Query } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { cn } from '@/lib/utils';

/** Paged rows plus whatever totals the accounting report returns next to them. */
export type ReportPage<T> = Paged<T>;

const iso = (d: Date) => d.toISOString().slice(0, 10);
const utc = (y: number, m: number, d: number) => new Date(Date.UTC(y, m, d));

/** Preset periods (calendar months and quarters, UTC so the dates are exact). */
export function presetRange(preset: 'month' | 'lastMonth' | 'quarter' | 'lastQuarter' | 'year', today = new Date()) {
  const y = today.getUTCFullYear();
  const m = today.getUTCMonth();
  const q = Math.floor(m / 3);
  switch (preset) {
    case 'month': return { from: iso(utc(y, m, 1)), to: iso(utc(y, m + 1, 0)) };
    case 'lastMonth': return { from: iso(utc(y, m - 1, 1)), to: iso(utc(y, m, 0)) };
    case 'quarter': return { from: iso(utc(y, q * 3, 1)), to: iso(utc(y, q * 3 + 3, 0)) };
    case 'lastQuarter': return { from: iso(utc(y, q * 3 - 3, 1)), to: iso(utc(y, q * 3, 0)) };
    default: return { from: iso(utc(y, 0, 1)), to: iso(utc(y, 11, 31)) };
  }
}

/** From / to dates kept in the URL, with month and quarter presets. */
export function PeriodFilter({ params, onParams }: { params: ListParams; onParams: (patch: Partial<ListParams>) => void }) {
  const t = useTranslations('accounting');
  return (
    <div className="flex flex-wrap items-center gap-2">
      <Select value="" onValueChange={(v) => onParams(presetRange(v as 'month'))}>
        <SelectTrigger className="h-9 w-40" aria-label={t('period.preset')}><SelectValue placeholder={t('period.preset')} /></SelectTrigger>
        <SelectContent>
          {(['month', 'lastMonth', 'quarter', 'lastQuarter', 'year'] as const).map((p) => <SelectItem key={p} value={p}>{t(`period.presets.${p}`)}</SelectItem>)}
        </SelectContent>
      </Select>
      <Input type="date" className="h-9 w-40" aria-label={t('period.from')} value={(params.from as string) ?? ''} onChange={(e) => onParams({ from: e.target.value })} />
      <span aria-hidden className="text-muted-foreground">→</span>
      <Input type="date" className="h-9 w-40" aria-label={t('period.to')} value={(params.to as string) ?? ''} onChange={(e) => onParams({ to: e.target.value })} />
    </div>
  );
}

/** Year + month (or quarter) selects for the monthly / quarterly statements. */
export function YearPartFilter({ year, part, kind, onChange }: { year: number; part: number; kind: 'month' | 'quarter'; onChange: (year: number, part: number) => void }) {
  const t = useTranslations('accounting');
  const current = new Date().getUTCFullYear();
  const years = Array.from({ length: 6 }, (_, i) => current - i);
  const parts = kind === 'month' ? Array.from({ length: 12 }, (_, i) => i + 1) : [1, 2, 3, 4];
  return (
    <div className="flex flex-wrap gap-2">
      <Select value={String(part)} onValueChange={(v) => onChange(year, Number(v))}>
        <SelectTrigger className="h-9 w-40" aria-label={kind === 'month' ? t('period.month') : t('period.quarter')}><SelectValue /></SelectTrigger>
        <SelectContent>{parts.map((p) => <SelectItem key={p} value={String(p)}>{kind === 'month' ? t(`months.${p}`) : t('period.quarterN', { n: String(p) })}</SelectItem>)}</SelectContent>
      </Select>
      <Select value={String(year)} onValueChange={(v) => onChange(Number(v), part)}>
        <SelectTrigger className="h-9 w-28" aria-label={t('period.year')}><SelectValue /></SelectTrigger>
        <SelectContent>{years.map((y) => <SelectItem key={y} value={String(y)}><span className="tabular">{y}</span></SelectItem>)}</SelectContent>
      </Select>
    </div>
  );
}

/** Downloads an export (Excel or CSV) built by the API for the current filters. */
export function ExportButton({ path, query, fileName, label, csv }: { path: string; query: Query; fileName: string; label?: string; csv?: boolean }) {
  const t = useTranslations('accounting');
  const onError = useApiErrorHandler();
  const [busy, setBusy] = useState(false);
  const run = async () => {
    setBusy(true);
    try {
      await api.download(path + toSearch(query), fileName);
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };
  const Icon = busy ? Loader2 : csv ? Download : FileSpreadsheet;
  return (
    <Button size="sm" variant="outline" disabled={busy} onClick={() => void run()}>
      <Icon className={cn('size-4', busy && 'animate-spin')} />{label ?? t('exportExcel')}
    </Button>
  );
}

/** A labelled total shown above a report table. */
export function TotalTile({ label, value, tone }: { label: string; value: string; tone?: 'warning' | 'success' | 'destructive' }) {
  return (
    <div className="bg-card rounded-lg border px-3 py-2">
      <div className="text-muted-foreground text-xs">{label}</div>
      <div className={cn('tabular text-lg font-semibold', tone === 'warning' && 'text-warning', tone === 'success' && 'text-success', tone === 'destructive' && 'text-destructive')}>{value}</div>
    </div>
  );
}

/** "À valider par le comptable" banner of every accounting screen. */
export function ToValidateNote({ children }: { children?: React.ReactNode }) {
  const t = useTranslations('accounting');
  return <p className="text-muted-foreground mb-3 text-xs">{children ?? t('toValidate')}</p>;
}
