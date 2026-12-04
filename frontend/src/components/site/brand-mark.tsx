import { cn } from '@/lib/utils';
import { type BrandLogos, type PublicBranding, publicFileUrl } from './types';

/** First letters of the first two words: « Medical Dentaire » → « MD ». Shown when the tenant has no logo yet. */
export function initials(name: string) {
  const letters = name.trim().split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w[0]!.toUpperCase()).join('');
  return letters || '·';
}

/** First letter of the name: the « symbol » fallback (collapsed sidebar, mobile header). */
export function firstLetter(name: string) {
  return name.trim()[0]?.toUpperCase() ?? '·';
}

/**
 * Logos with fallbacks, from the branding the API sends. Older payloads only carry logoId / faviconId: they become
 * the main logo and the favicon.
 */
export function logosOf(branding: Pick<PublicBranding, 'logoId' | 'faviconId' | 'logos'>): BrandLogos {
  const l = branding.logos ?? {};
  const primary = l.primary ?? branding.logoId ?? null;
  return {
    primary,
    vertical: l.vertical ?? primary,
    dark: l.dark ?? primary,
    symbol: l.symbol ?? null,
    monochrome: l.monochrome ?? primary,
    monochromeIsFallback: l.monochromeIsFallback ?? !l.monochrome,
    favicon: l.favicon ?? branding.faviconId ?? l.symbol ?? null,
    appIcon180: l.appIcon180 ?? l.symbol ?? null,
    appIcon512: l.appIcon512 ?? l.symbol ?? null,
  };
}

type Variant = 'horizontal' | 'vertical' | 'symbol';

/**
 * Tenant identity, picking the logo that fits the place: horizontal (headers), vertical (sign-in) or symbol (collapsed
 * sidebar, phone header). tone « auto » switches to the dark-background logo in dark mode with CSS only (no flash);
 * « dark » always uses it (dark footer). Without any logo: monogram and name, or the first letter for the symbol.
 * Never the product's name.
 */
export function BrandMark({ branding, className, showName = true, variant = 'horizontal', tone = 'auto' }: {
  branding: Pick<PublicBranding, 'name' | 'logoId' | 'faviconId' | 'logos'>; className?: string; showName?: boolean; variant?: Variant;
  /** « sidebar »: like « auto », but also the dark-background logo on a palette whose sidebar is dark in light mode. */
  tone?: 'auto' | 'dark' | 'sidebar';
}) {
  const logos = logosOf(branding);
  const sized = variant === 'symbol' ? 'size-8 object-contain' : variant === 'vertical' ? 'h-16 w-auto max-w-[220px] object-contain' : 'h-8 w-auto max-w-[200px] object-contain';

  if (variant === 'symbol') {
    if (logos.symbol) {
      // eslint-disable-next-line @next/next/no-img-element -- public tenant file served by the API with long-lived cache headers
      return <img src={publicFileUrl(logos.symbol)} alt={branding.name} className={cn(sized, className)} />;
    }
    return (
      <span aria-label={branding.name} role="img" className={cn('bg-primary text-primary-foreground grid size-8 shrink-0 place-items-center rounded-md text-sm font-semibold', className)}>
        {firstLetter(branding.name)}
      </span>
    );
  }

  const light = variant === 'vertical' ? logos.vertical : logos.primary;
  const dark = logos.dark;
  if (light || dark) {
    const lightSrc = light ?? dark!;
    const darkSrc = dark ?? lightSrc;
    if (tone === 'dark') {
      // eslint-disable-next-line @next/next/no-img-element -- public tenant file
      return <img src={publicFileUrl(darkSrc)} alt={branding.name} className={cn(sized, className)} />;
    }
    if (darkSrc === lightSrc) {
      // eslint-disable-next-line @next/next/no-img-element -- public tenant file
      return <img src={publicFileUrl(lightSrc)} alt={branding.name} className={cn(sized, className)} />;
    }
    return (
      <>
        {/* eslint-disable-next-line @next/next/no-img-element -- public tenant file */}
        <img src={publicFileUrl(lightSrc)} alt={branding.name}
          className={cn(sized, tone === 'sidebar' ? 'sidebar-dark:hidden' : 'dark:hidden', className)} />
        {/* eslint-disable-next-line @next/next/no-img-element -- public tenant file */}
        <img src={publicFileUrl(darkSrc)} alt={branding.name}
          className={cn(sized, tone === 'sidebar' ? 'hidden sidebar-dark:block' : 'hidden dark:block', className)} />
      </>
    );
  }

  return (
    <span className={cn('flex min-w-0 items-center gap-2.5', variant === 'vertical' && 'flex-col gap-2', className)}>
      <span aria-hidden className="bg-primary text-primary-foreground grid size-8 shrink-0 place-items-center rounded-md text-xs font-semibold tracking-wide">
        {initials(branding.name)}
      </span>
      {showName && <span className={cn('truncate text-[15px] font-semibold tracking-tight', tone === 'dark' && 'text-white')}>{branding.name}</span>}
    </span>
  );
}
