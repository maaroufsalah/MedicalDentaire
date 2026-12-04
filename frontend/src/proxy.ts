import createMiddleware from 'next-intl/middleware';
import { type NextRequest, NextResponse } from 'next/server';
import { LOCALE_COOKIE, routing } from './i18n/routing';

const intl = createMiddleware(routing);

/** Cookie names set by the API (httpOnly). The refresh cookie is scoped to /api/auth, so only the access one is visible here. */
export const ACCESS_COOKIE = 'md_at';

/** Reachable without a session: the public homepage (exact root) and the sign-in page. */
const PUBLIC_PATHS = ['/login'];

/**
 * Language + a cheap session gate. The language is not in the URL (cookie > Accept-Language > French, resolved by
 * next-intl); old links with /fr, /ar or /en are moved permanently to the same page without prefix and keep their
 * language through the cookie. Without an access cookie the user is sent to the sign-in page. The real check is the
 * API's (every endpoint is permission-protected); this only avoids rendering an empty shell.
 */
export function proxy(request: NextRequest) {
  const { pathname, search } = request.nextUrl;
  const first = pathname.split('/')[1];
  const legacy = routing.locales.find((l) => l === first);
  if (legacy) {
    const url = request.nextUrl.clone();
    url.pathname = pathname.slice(legacy.length + 1) || '/';
    url.search = search;
    const response = NextResponse.redirect(url, 301);
    response.cookies.set(LOCALE_COOKIE, legacy, { path: '/', maxAge: 60 * 60 * 24 * 365, sameSite: 'lax' });
    return response;
  }

  const isPublic = pathname === '/' || PUBLIC_PATHS.some((p) => pathname === p || pathname.startsWith(p + '/'));
  const hasSession = request.cookies.has(ACCESS_COOKIE) || request.cookies.has('md_session');
  if (!isPublic && !hasSession) {
    const url = request.nextUrl.clone();
    url.pathname = '/login';
    url.search = `?next=${encodeURIComponent(pathname + search)}`;
    return NextResponse.redirect(url);
  }

  return intl(request);
}

export const config = {
  // Skip API calls, Next internals and files with an extension (fonts, images...).
  matcher: '/((?!api|_next|_vercel|.*\\..*).*)',
};
