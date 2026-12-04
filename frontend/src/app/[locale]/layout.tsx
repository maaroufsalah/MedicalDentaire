import type { Metadata } from 'next';
import { IBM_Plex_Mono, IBM_Plex_Sans, IBM_Plex_Sans_Arabic } from 'next/font/google';
import { cookies } from 'next/headers';
import { notFound } from 'next/navigation';
import { hasLocale, NextIntlClientProvider } from 'next-intl';
import { getTranslations, setRequestLocale } from 'next-intl/server';
import { Providers } from '@/components/providers/providers';
import { localeDirection, routing } from '@/i18n/routing';
import { publicFileUrl } from '@/components/site/types';
import { logosOf } from '@/components/site/brand-mark';
import { getPublicSite } from '@/lib/site-server';
import { THEME_COOKIE, toTheme } from '@/lib/theme';
import { PALETTE_COOKIE, toPalette } from '@/lib/palettes';
import '../globals.css';

const plexSans = IBM_Plex_Sans({ subsets: ['latin'], weight: ['400', '500', '600', '700'], variable: '--font-plex-sans', display: 'swap' });
const plexArabic = IBM_Plex_Sans_Arabic({ subsets: ['arabic'], weight: ['400', '500', '600', '700'], variable: '--font-plex-arabic', display: 'swap' });
const plexMono = IBM_Plex_Mono({ subsets: ['latin'], weight: ['400', '500'], variable: '--font-plex-mono', display: 'swap' });

export function generateStaticParams() {
  return routing.locales.map((locale) => ({ locale }));
}

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const t = await getTranslations({ locale, namespace: 'app' });
  // The tenant's identity (name, favicon, phone/PWA icons) from its settings; a neutral label only if the API cannot be reached.
  const branding = (await getPublicSite())?.branding;
  const name = branding?.name || t('name');
  const logos = branding ? logosOf(branding) : null;
  return {
    title: { default: name, template: `%s · ${name}` },
    icons: logos?.favicon || logos?.appIcon180
      ? {
          icon: logos.favicon ? publicFileUrl(logos.favicon) : undefined,
          apple: logos.appIcon180 ? [{ url: publicFileUrl(logos.appIcon180), sizes: '180x180' }] : undefined,
        }
      : undefined,
    manifest: '/manifest.webmanifest',
  };
}

export default async function LocaleLayout({ children, params }: { children: React.ReactNode; params: Promise<{ locale: string }> }) {
  const { locale } = await params;
  if (!hasLocale(routing.locales, locale)) notFound();
  setRequestLocale(locale);
  const dir = localeDirection(locale);
  const jar = await cookies();
  const theme = toTheme(jar.get(THEME_COOKIE)?.value);
  // Rendered in the HTML so the first paint already has the palette (the default restates the base tokens).
  const palette = toPalette(jar.get(PALETTE_COOKIE)?.value);

  return (
    <html lang={locale} dir={dir} data-palette={palette} suppressHydrationWarning className={`${theme} ${plexSans.variable} ${plexArabic.variable} ${plexMono.variable}`}
      style={{ colorScheme: theme }}>
      <body className="min-h-dvh">
        <NextIntlClientProvider>
          <Providers dir={dir} theme={theme}>{children}</Providers>
        </NextIntlClientProvider>
      </body>
    </html>
  );
}
