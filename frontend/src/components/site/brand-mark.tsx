import { cn } from '@/lib/utils';
import { type PublicBranding, publicFileUrl } from './types';

/** First letters of the first two words: « Medical Dentaire » → « MD ». Shown when the tenant has no logo yet. */
export function initials(name: string) {
  const letters = name.trim().split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w[0]!.toUpperCase()).join('');
  return letters || '·';
}

/** Tenant identity: its logo, else a monogram and its name. Never the product's name. */
export function BrandMark({ branding, className, showName = true }: { branding: PublicBranding; className?: string; showName?: boolean }) {
  if (branding.logoId) {
    return (
      // eslint-disable-next-line @next/next/no-img-element -- public tenant file served by the API with long-lived cache headers
      <img src={publicFileUrl(branding.logoId)} alt={branding.name} className={cn('h-8 w-auto max-w-[200px] object-contain', className)} />
    );
  }
  return (
    <span className={cn('flex min-w-0 items-center gap-2.5', className)}>
      <span aria-hidden className="bg-primary text-primary-foreground grid size-8 shrink-0 place-items-center rounded-md text-xs font-semibold tracking-wide">
        {initials(branding.name)}
      </span>
      {showName && <span className="truncate text-[15px] font-semibold tracking-tight">{branding.name}</span>}
    </span>
  );
}
