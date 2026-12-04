'use client';

import { ImageUp, Loader2, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useRef } from 'react';
import { toast } from 'sonner';
import { publicFileUrl } from '@/components/site/types';
import { Button } from '@/components/ui/button';

/** Formats and size accepted for public images (site, categories, products); the API enforces the same rule. */
export const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
export const IMAGE_MAX_BYTES = 4 * 1024 * 1024;

/**
 * Photo saved at once on the record (category or product): previewed, replaceable, removable. Type and size are
 * checked here first so a wrong file never travels; the API checks again.
 */
export function ImagePicker({ value, busy, onPick, onRemove, hint }: {
  value?: string | null; busy: boolean; onPick: (file: File) => void; onRemove: () => void; hint?: string;
}) {
  const t = useTranslations('settings.showcase.image');
  const input = useRef<HTMLInputElement>(null);
  const pick = (file: File) => {
    if (input.current) input.current.value = '';
    if (!IMAGE_TYPES.includes(file.type)) return void toast.error(t('type'));
    if (file.size > IMAGE_MAX_BYTES) return void toast.error(t('size'));
    onPick(file);
  };
  return (
    <div className="flex flex-col gap-2">
      <div className="site-placeholder flex aspect-[4/3] w-36 items-center justify-center overflow-hidden rounded-md">
        {/* eslint-disable-next-line @next/next/no-img-element -- public tenant image served by the API */}
        {value && <img src={publicFileUrl(value)} alt="" className="h-full w-full object-cover" />}
      </div>
      <input ref={input} type="file" accept={IMAGE_TYPES.join(',')} className="hidden" onChange={(e) => e.target.files?.[0] && pick(e.target.files[0])} />
      <div className="flex flex-wrap gap-1.5">
        <Button type="button" variant="outline" size="sm" disabled={busy} onClick={() => input.current?.click()}>
          {busy ? <Loader2 className="size-4 animate-spin" /> : <ImageUp className="size-4" />}{value ? t('replace') : t('upload')}
        </Button>
        {value && (
          <Button type="button" variant="ghost" size="icon-sm" className="text-destructive" disabled={busy} onClick={onRemove} aria-label={t('remove')}>
            <Trash2 className="size-4" />
          </Button>
        )}
      </div>
      <p className="text-muted-foreground max-w-36 text-xs">{hint ?? t('hint')}</p>
    </div>
  );
}
