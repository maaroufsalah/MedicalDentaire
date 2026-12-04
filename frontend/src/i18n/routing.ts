import { defineRouting } from 'next-intl/routing';

/** Name of the cookie that remembers the chosen language (read by the proxy on every page request). */
export const LOCALE_COOKIE = 'NEXT_LOCALE';

export const routing = defineRouting({
  locales: ['fr', 'ar', 'en'],
  defaultLocale: 'fr',
  // The language never shows in the URL: it comes from the cookie, else the browser's Accept-Language, else French.
  // The signed-in user's saved preference is written into the cookie at sign-in and by the language switcher.
  localePrefix: 'never',
  localeCookie: { name: LOCALE_COOKIE, maxAge: 60 * 60 * 24 * 365 },
});

export type AppLocale = (typeof routing.locales)[number];

export function localeDirection(locale: string): 'rtl' | 'ltr' {
  return locale === 'ar' ? 'rtl' : 'ltr';
}
