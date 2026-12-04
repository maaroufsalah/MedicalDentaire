'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ImageUp, Loader2, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useRef, useState } from 'react';
import { toast } from 'sonner';
import { firstLetter } from '@/components/site/brand-mark';
import { type BrandSlot, publicFileUrl } from '@/components/site/types';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { revalidateShowcase } from '@/lib/showcase-actions';
import { cn } from '@/lib/utils';

type Slots = {
  primary: string | null; vertical: string | null; dark: string | null; symbol: string | null; monochrome: string | null;
  favicon: string | null; appIcon180: string | null; appIcon512: string | null;
};
type Branding = { slots: Slots; resolved: Slots & { monochromeIsFallback: boolean } };

/** Slot key of the API → property of the response. */
const PROP: Record<BrandSlot, keyof Slots> = {
  primary: 'primary', vertical: 'vertical', dark: 'dark', symbol: 'symbol', monochrome: 'monochrome', favicon: 'favicon',
  'app-icon-180': 'appIcon180', 'app-icon-512': 'appIcon512',
};

/** Order on screen, with the accepted formats and the size limit the API enforces (checked here first for a quick answer). */
const SLOTS: { slot: BrandSlot; accept: string; maxKb: number; dark?: boolean; square?: boolean }[] = [
  { slot: 'primary', accept: 'image/png,image/jpeg,image/webp', maxKb: 1024 },
  { slot: 'vertical', accept: 'image/png,image/jpeg,image/webp', maxKb: 1024 },
  { slot: 'dark', accept: 'image/png,image/jpeg,image/webp', maxKb: 1024, dark: true },
  { slot: 'symbol', accept: 'image/png,image/jpeg,image/webp', maxKb: 1024, square: true },
  { slot: 'monochrome', accept: 'image/png,image/jpeg,image/webp', maxKb: 1024 },
  { slot: 'favicon', accept: 'image/x-icon,image/vnd.microsoft.icon,.ico,image/png', maxKb: 256, square: true },
  { slot: 'app-icon-180', accept: 'image/png,image/jpeg,image/webp', maxKb: 256, square: true },
  { slot: 'app-icon-512', accept: 'image/png,image/jpeg,image/webp', maxKb: 1024, square: true },
];

/**
 * Paramètres → Société → Identité visuelle: one logo per use, each with its preview, the recommended size and what
 * shows when it is empty. Uploads are checked by the API (real format, size, no SVG); files are public.
 */
export function BrandingCard({ readOnly, companyName }: { readOnly: boolean; companyName: string }) {
  const t = useTranslations('settings.branding');
  const { data } = useQuery({ queryKey: ['/settings/branding'], queryFn: () => api.get<Branding>('/settings/branding') });
  return (
    <Card className="lg:col-span-2">
      <CardHeader>
        <CardTitle className="text-base">{t('title')}</CardTitle>
        <p className="text-muted-foreground text-sm">{t('hint')}</p>
      </CardHeader>
      <CardContent className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {SLOTS.map((s) => (
          <SlotTile key={s.slot} {...s} readOnly={readOnly} companyName={companyName}
            own={data?.slots[PROP[s.slot]] ?? null} shown={data?.resolved[PROP[s.slot]] ?? null} />
        ))}
      </CardContent>
    </Card>
  );
}

function SlotTile({ slot, accept, maxKb, dark, square, own, shown, readOnly, companyName }: {
  slot: BrandSlot; accept: string; maxKb: number; dark?: boolean; square?: boolean; own: string | null; shown: string | null; readOnly: boolean; companyName: string;
}) {
  const t = useTranslations('settings.branding');
  const onError = useApiErrorHandler();
  const queryClient = useQueryClient();
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);

  const done = async (message: string) => {
    toast.success(message);
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['/settings/branding'] }),
      queryClient.invalidateQueries({ queryKey: ['/settings/company'] }),
      queryClient.invalidateQueries({ queryKey: ['session'] }),
    ]);
    await revalidateShowcase();
  };

  const upload = async (file: File) => {
    if (file.size > maxKb * 1024) return toast.error(t('tooLarge', { maxKb }));
    setBusy(true);
    try {
      const form = new FormData();
      form.append('file', file);
      await api.post(`/settings/branding/${slot}`, form);
      await done(t('saved'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  };

  const remove = async () => {
    setBusy(true);
    try {
      await api.delete(`/settings/branding/${slot}`);
      await done(t('removed'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const label = t(`slots.${slot}.label`);
  return (
    <div className="flex flex-col gap-2 rounded-lg border p-3">
      <div className="flex items-start justify-between gap-2">
        <p className="text-sm font-medium">{label}</p>
        {!own && <Badge variant="secondary" className="shrink-0">{t('fallbackBadge')}</Badge>}
      </div>
      <div className={cn('flex h-24 items-center justify-center overflow-hidden rounded-md border p-2', dark ? 'bg-foreground' : 'bg-muted')}>
        {shown ? (
          // eslint-disable-next-line @next/next/no-img-element -- public tenant file served by the API
          <img src={publicFileUrl(shown)} alt={label} className={cn('max-h-full max-w-full object-contain', square && 'size-16', !own && 'opacity-60',
            slot === 'monochrome' && !own && 'grayscale')} />
        ) : slot === 'primary' || slot === 'vertical' || slot === 'dark' ? (
          <span className={cn('truncate text-base font-semibold', dark ? 'text-background' : 'text-foreground')}>{companyName}</span>
        ) : (
          <span className="bg-primary text-primary-foreground grid size-12 place-items-center rounded-md text-lg font-semibold">{firstLetter(companyName)}</span>
        )}
      </div>
      <p className="text-muted-foreground text-xs">{t(`slots.${slot}.usage`)}</p>
      <p className="text-xs"><span className="text-muted-foreground">{t('recommended')} </span><span dir="ltr">{t(`slots.${slot}.size`)}</span></p>
      <p className="text-muted-foreground text-xs">{t('fallback')} {t(`slots.${slot}.fallback`)}</p>
      {!readOnly && (
        <div className="mt-auto flex flex-wrap gap-2">
          <input ref={input} type="file" accept={accept} className="hidden" aria-label={label}
            onChange={(e) => e.target.files?.[0] && void upload(e.target.files[0])} />
          <Button type="button" variant="outline" size="sm" disabled={busy} onClick={() => input.current?.click()}>
            {busy ? <Loader2 className="size-4 animate-spin" /> : <ImageUp className="size-4" />}{own ? t('replace') : t('upload')}
          </Button>
          {own && (
            <Button type="button" variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={() => void remove()} aria-label={`${t('remove')} — ${label}`}>
              <Trash2 className="size-4" />{t('remove')}
            </Button>
          )}
        </div>
      )}
    </div>
  );
}
