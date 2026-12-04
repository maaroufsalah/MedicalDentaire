'use client';

import { useQueryClient } from '@tanstack/react-query';
import { Check, Palette } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useEffect, useRef, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/components/ui/sheet';
import { api } from '@/lib/api-client';
import { currentPalette, PALETTES, type PaletteId, setPaletteCookie, showPalette, toPalette } from '@/lib/palettes';
import { useSession } from '@/lib/session';
import { cn } from '@/lib/utils';
import { ThemeToggle } from './theme-toggle';

/**
 * The palette the API resolved (own pick when allowed, else the tenant default) wins over the cookie: it follows the
 * user to another device and applies at once when the administrator changes the default or locks the choice.
 */
export function usePaletteSync() {
  const { data: user } = useSession();
  const palette = user?.palette;
  useEffect(() => {
    if (!palette) return;
    const next = toPalette(palette);
    setPaletteCookie(next);
    if (currentPalette() !== next) showPalette(next);
  }, [palette]);
}

/**
 * Mini screen drawn with the palette's own tokens (the `data-palette` wrapper restates them locally): sidebar with its
 * active item, a page with a button, a badge and chart colours. It follows the current light / dark mode.
 */
export function PaletteSwatch({ palette, className }: { palette: PaletteId; className?: string }) {
  return (
    <div data-palette={palette} aria-hidden className={cn('bg-background flex h-16 overflow-hidden rounded-md border', className)}>
      <div className="bg-sidebar border-sidebar-border flex w-1/4 flex-col gap-1 border-e p-1.5">
        <span className="bg-sidebar-active h-1.5 rounded-full" />
        <span className="bg-sidebar-muted-foreground/40 h-1.5 w-3/4 rounded-full" />
        <span className="bg-sidebar-muted-foreground/40 h-1.5 w-2/3 rounded-full" />
      </div>
      <div className="flex flex-1 flex-col justify-between p-1.5">
        <div className="flex items-center gap-1">
          <span className="bg-primary h-3 w-8 rounded-sm" />
          <span className="bg-primary-subtle border-primary/30 h-3 w-5 rounded-full border" />
        </div>
        <div className="bg-card flex items-end gap-0.5 rounded-sm border p-1">
          <span className="bg-chart-1 h-3 w-1.5 rounded-xs" />
          <span className="bg-chart-2 h-2 w-1.5 rounded-xs" />
          <span className="bg-chart-3 h-2.5 w-1.5 rounded-xs" />
          <span className="bg-muted-foreground/30 ms-1 h-1 flex-1 self-center rounded-full" />
        </div>
      </div>
    </div>
  );
}

/**
 * Grid of palette cards. Hover / focus previews a palette on the whole page (`onPreview`), leaving restores it;
 * a click picks it. The active palette is checked, the tenant default is labelled.
 */
export function PaletteGrid({ value, defaultPalette, onSelect, onPreview, disabled, className }: {
  value: PaletteId;
  defaultPalette?: PaletteId;
  onSelect: (palette: PaletteId) => void;
  onPreview?: (palette: PaletteId | null) => void;
  disabled?: boolean;
  className?: string;
}) {
  const t = useTranslations('appearance');
  return (
    <div role="radiogroup" aria-label={t('palettes')} className={cn('grid grid-cols-2 gap-2.5', className)}>
      {PALETTES.map((id) => {
        const selected = id === value;
        return (
          <button key={id} type="button" role="radio" aria-checked={selected} disabled={disabled}
            onClick={() => onSelect(id)}
            onMouseEnter={() => onPreview?.(id)} onMouseLeave={() => onPreview?.(null)}
            onFocus={() => onPreview?.(id)} onBlur={() => onPreview?.(null)}
            className={cn(
              'relative flex flex-col gap-2 rounded-lg border p-2 text-start transition-colors outline-none',
              'focus-visible:ring-ring focus-visible:ring-2',
              selected ? 'border-primary ring-primary/30 ring-2' : 'hover:border-foreground/30',
            )}>
            <PaletteSwatch palette={id} />
            <span className="flex min-w-0 items-center gap-1.5">
              <span className="truncate text-sm font-medium">{t(`names.${id}`)}</span>
              {selected && (
                <span className="bg-primary text-primary-foreground ms-auto grid size-4 shrink-0 place-items-center rounded-full">
                  <Check className="size-3" aria-hidden />
                </span>
              )}
            </span>
            {id === defaultPalette && <span className="text-muted-foreground -mt-1.5 text-xs">{t('tenantDefault')}</span>}
          </button>
        );
      })}
    </div>
  );
}

/**
 * Apparence: a palette button (top bar, till) and the panel it opens; the user menu opens the same panel through
 * `open` / `onOpenChange`. Hidden when the tenant imposes its palette. The page behind stays visible (light veil) so
 * the hover preview shows on the real screen.
 */
export function AppearanceControl({ open: controlledOpen, onOpenChange, className }: {
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
  className?: string;
}) {
  const t = useTranslations('appearance');
  const locale = useLocale();
  const queryClient = useQueryClient();
  const { data: user } = useSession();
  const [ownOpen, setOwnOpen] = useState(false);
  const open = controlledOpen ?? ownOpen;
  const setOpen = onOpenChange ?? setOwnOpen;
  const [chosen, setChosen] = useState<PaletteId | null>(null);
  const previewing = useRef(false);

  const effective = chosen ?? toPalette(user?.palette);
  const defaultPalette = toPalette(user?.defaultPalette);
  const following = chosen === null && !user?.preferredPalette;

  if (!user || user.allowUserPalette === false) return null;

  const preview = (palette: PaletteId | null) => {
    previewing.current = palette !== null;
    showPalette(palette ?? effective);
  };

  const save = (palette: PaletteId | 'default') => {
    const shown = palette === 'default' ? defaultPalette : palette;
    setChosen(shown);
    showPalette(shown);
    setPaletteCookie(shown);
    void api.put('/auth/me/preferences', { palette })
      .then(() => queryClient.invalidateQueries({ queryKey: ['session'] }))
      .then(() => setChosen(null))
      .catch(() => undefined);
  };

  const change = (next: boolean) => {
    // Closing in the middle of a preview: back to the palette actually chosen.
    if (!next && previewing.current) preview(null);
    setOpen(next);
  };

  return (
    <>
      <Button variant="ghost" size="icon" className={className} onClick={() => change(true)} title={t('title')} aria-label={t('open')}>
        <Palette className="size-4" aria-hidden />
      </Button>
      <Sheet open={open} onOpenChange={change}>
        <SheetContent side={locale === 'ar' ? 'left' : 'right'} overlayClassName="bg-overlay/20" className="w-full gap-0 sm:max-w-md"
          // Focus lands on the active palette, not the first card: focusing a card previews it.
          onOpenAutoFocus={(event) => {
            event.preventDefault();
            (event.currentTarget as HTMLElement | null)?.querySelector<HTMLElement>('[role=radio][aria-checked=true]')?.focus();
          }}>
          <SheetHeader className="border-b pe-12">
            <SheetTitle>{t('title')}</SheetTitle>
            <SheetDescription>{t('hint')}</SheetDescription>
          </SheetHeader>
          <div className="flex flex-1 flex-col gap-4 overflow-y-auto p-4">
            <PaletteGrid value={effective} defaultPalette={defaultPalette} onSelect={save} onPreview={preview} />
            <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
              {following ? (
                <span className="text-muted-foreground">{t('following')}</span>
              ) : (
                <Button variant="outline" size="sm" onClick={() => save('default')}>{t('followTenant')}</Button>
              )}
              <span className="text-muted-foreground flex items-center gap-1">
                {t('mode')}
                <ThemeToggle />
              </span>
            </div>
            <p className="text-muted-foreground text-xs">{t('publicNote')}</p>
          </div>
        </SheetContent>
      </Sheet>
    </>
  );
}
