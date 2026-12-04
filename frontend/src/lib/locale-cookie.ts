import { LOCALE_COOKIE, routing } from '@/i18n/routing';

/** Stores the chosen language for the proxy (one year, whole site). Client side only. */
export function setLocaleCookie(locale: string) {
  if (!(routing.locales as readonly string[]).includes(locale)) return;
  const secure = window.location.protocol === 'https:' ? '; Secure' : '';
  document.cookie = `${LOCALE_COOKIE}=${locale}; Path=/; Max-Age=${60 * 60 * 24 * 365}; SameSite=Lax${secure}`;
}

export function readLocaleCookie(): string | null {
  const match = document.cookie.match(new RegExp(`(?:^|; )${LOCALE_COOKIE}=([^;]+)`));
  return match ? decodeURIComponent(match[1]!) : null;
}
