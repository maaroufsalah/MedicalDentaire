import type { Metadata } from 'next';
import { IBM_Plex_Mono, IBM_Plex_Sans, IBM_Plex_Sans_Arabic } from 'next/font/google';
import { cookies } from 'next/headers';
import { notFound } from 'next/navigation';
import { hasLocale, NextIntlClientProvider } from 'next-intl';
import { getTranslations, setRequestLocale } from 'next-intl/server';
import { Providers } from '@/components/providers/providers';
import { localeDirection, routing } from '@/i18n/routing';
import { publicFileUrl } from '@/components/site/types';
import { getPublicSite } from '@/lib/site-server';
import { THEME_COOKIE, toTheme } from '@/lib/theme';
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
  // The tenant's identity (name, favicon) from its settings; a neutral label only if the API cannot be reached.
  const branding = (await getPublicSite())?.branding;
  const name = branding?.name || t('name');
  return {
    title: { default: name, template: `%s · ${name}` },
    icons: branding?.faviconId ? { icon: publicFileUrl(branding.faviconId) } : undefined,
  };
}

export default async function LocaleLayout({ children, params }: { children: React.ReactNode; params: Promise<{ locale: string }> }) {
  const { locale } = await params;
  if (!hasLocale(routing.locales, locale)) notFound();
  setRequestLocale(locale);
  const dir = localeDirection(locale);
  const theme = toTheme((await cookies()).get(THEME_COOKIE)?.value);

  return (
    <html lang={locale} dir={dir} suppressHydrationWarning className={`${theme} ${plexSans.variable} ${plexArabic.variable} ${plexMono.variable}`}
      style={{ colorScheme: theme }}>
      <body className="min-h-dvh">
        <NextIntlClientProvider>
          <Providers dir={dir} theme={theme}>{children}</Providers>
        </NextIntlClientProvider>
      </body>
    </html>
  );
}
