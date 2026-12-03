'use client';

import { Menu, X } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useEffect, useState } from 'react';
import { Link } from '@/i18n/navigation';
import { cn } from '@/lib/utils';
import { BrandMark } from './brand-mark';
import type { PublicBranding } from './types';

export type NavItem = { anchor: string; label: string };

/**
 * Sticky header of the public site: identity, anchors of the enabled sections, FR / AR, sign-in (or « my space »
 * when a session exists). On small screens the menu folds into a panel.
 */
export function SiteHeader({ branding, nav, signedIn, preview = false }: { branding: PublicBranding; nav: NavItem[]; signedIn: boolean; preview?: boolean }) {
  const t = useTranslations('site');
  const locale = useLocale();
  const [open, setOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 8);
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => window.removeEventListener('scroll', onScroll);
  }, []);

  const account = signedIn
    ? { href: '/dashboard', label: t('mySpace') }
    : { href: '/login', label: t('signIn') };

  const languages = (['fr', 'ar'] as const).map((l) => (
    <Link key={l} href={preview ? '/site-preview' : '/'} locale={l} lang={l} aria-current={l === locale ? 'true' : undefined}
      className={cn('rounded px-1.5 py-1 text-xs font-semibold uppercase transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
        l === locale ? 'text-foreground' : 'text-muted-foreground hover:text-foreground')}>
      {l === 'fr' ? 'FR' : 'ع'}
    </Link>
  ));

  return (
    <header className={cn('bg-background/95 supports-[backdrop-filter]:bg-background/85 sticky top-0 z-40 border-b transition-colors supports-[backdrop-filter]:backdrop-blur',
      scrolled ? 'border-border' : 'border-transparent')}>
      <div className="site-container flex h-16 items-center gap-6">
        <a href="#top" className="focus-visible:outline-ring flex min-w-0 items-center rounded focus-visible:outline-2 focus-visible:outline-offset-4">
          <BrandMark branding={branding} />
        </a>

        <nav aria-label={t('menu')} className="ms-auto hidden items-center gap-7 md:flex">
          {nav.map((item) => (
            <a key={item.anchor} href={`#${item.anchor}`} className="text-muted-foreground hover:text-foreground focus-visible:outline-ring rounded text-sm font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-4">
              {item.label}
            </a>
          ))}
        </nav>

        <div className="ms-auto flex items-center gap-2 md:ms-0">
          <div className="hidden items-center sm:flex" aria-label={t('language')} role="group">{languages}</div>
          <Link href={account.href}
            className="bg-primary text-primary-foreground hover:bg-primary-hover focus-visible:outline-ring hidden h-9 items-center rounded-md px-4 text-sm font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 sm:inline-flex">
            {account.label}
          </Link>
          <button type="button" onClick={() => setOpen((v) => !v)} aria-expanded={open} aria-controls="site-mobile-menu" aria-label={open ? t('close') : t('menu')}
            className="hover:bg-muted focus-visible:outline-ring grid size-9 place-items-center rounded-md focus-visible:outline-2 md:hidden">
            {open ? <X className="size-5" /> : <Menu className="size-5" />}
          </button>
        </div>
      </div>

      {open && (
        <div id="site-mobile-menu" className="bg-background border-t md:hidden">
          <nav aria-label={t('menu')} className="site-container flex flex-col py-3">
            {nav.map((item) => (
              <a key={item.anchor} href={`#${item.anchor}`} onClick={() => setOpen(false)} className="border-b py-3 text-base font-medium last:border-b-0">
                {item.label}
              </a>
            ))}
          </nav>
          <div className="site-container flex items-center justify-between gap-3 border-t py-4">
            <div className="flex items-center" role="group" aria-label={t('language')}>{languages}</div>
            <Link href={account.href} className="bg-primary text-primary-foreground inline-flex h-10 items-center rounded-md px-4 text-sm font-medium">
              {account.label}
            </Link>
          </div>
        </div>
      )}
    </header>
  );
}
