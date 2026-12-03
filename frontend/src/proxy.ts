import createMiddleware from 'next-intl/middleware';
import { type NextRequest, NextResponse } from 'next/server';
import { routing } from './i18n/routing';

const intl = createMiddleware(routing);

/** Cookie names set by the API (httpOnly). The refresh cookie is scoped to /api/auth, so only the access one is visible here. */
export const ACCESS_COOKIE = 'md_at';

/** Reachable without a session: the public homepage (exact root) and the sign-in page. */
const PUBLIC_PATHS = ['/login'];

/**
 * Locale prefix + a cheap session gate: without an access cookie the user is sent to the
 * login page. The real check is the API's (every endpoint is permission-protected); this only
 * avoids rendering an empty shell. An expired access token is refreshed client side.
 */
export function proxy(request: NextRequest) {
  const response = intl(request);
  const { pathname } = request.nextUrl;
  const segments = pathname.split('/');
  const locale = routing.locales.find((l) => l === segments[1]);
  if (!locale) return response;

  const rest = '/' + segments.slice(2).join('/');
  const isPublic = rest === '/' || PUBLIC_PATHS.some((p) => rest === p || rest.startsWith(p + '/'));
  const hasSession = request.cookies.has(ACCESS_COOKIE) || request.cookies.has('md_session');

  if (!isPublic && !hasSession) {
    const url = request.nextUrl.clone();
    url.pathname = `/${locale}/login`;
    url.search = rest !== '/' ? `?next=${encodeURIComponent(rest)}` : '';
    return NextResponse.redirect(url);
  }

  return response;
}

export const config = {
  // Skip API calls, Next internals and files with an extension (fonts, images...).
  matcher: '/((?!api|_next|_vercel|.*\\..*).*)',
};
