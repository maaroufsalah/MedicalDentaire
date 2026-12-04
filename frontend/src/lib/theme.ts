/** Colour scheme: light by default everywhere; dark only when the user picks it (never follows the system). */
export type ThemeChoice = 'light' | 'dark';

export const THEME_COOKIE = 'md_theme';

/** Server and client: a stored value, or light for anything else (including the former « system » choice). */
export const toTheme = (value: string | null | undefined): ThemeChoice => (value === 'dark' ? 'dark' : 'light');

/** Stores the choice for the server render of the next visit (one year, whole site). Client side only. */
export function setThemeCookie(theme: ThemeChoice) {
  const secure = window.location.protocol === 'https:' ? '; Secure' : '';
  document.cookie = `${THEME_COOKIE}=${theme}; Path=/; Max-Age=${60 * 60 * 24 * 365}; SameSite=Lax${secure}`;
}

export function readThemeCookie(): ThemeChoice | null {
  const match = document.cookie.match(new RegExp(`(?:^|; )${THEME_COOKIE}=([^;]+)`));
  return match ? toTheme(decodeURIComponent(match[1]!)) : null;
}
