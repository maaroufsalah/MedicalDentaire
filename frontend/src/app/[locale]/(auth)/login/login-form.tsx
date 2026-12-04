'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowLeft, Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useTheme } from 'next-themes';
import { useSearchParams } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { setLocaleCookie } from '@/lib/locale-cookie';
import { setThemeCookie } from '@/lib/theme';
import { setPaletteCookie, toPalette } from '@/lib/palettes';
import { LocaleSwitcher } from '@/components/layout/locale-switcher';
import { ThemeToggle } from '@/components/layout/theme-toggle';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { PasswordInput } from '@/components/ui/password-input';
import { ApiError } from '@/lib/api-client';
import { Link } from '@/i18n/navigation';
import { BrandMark } from '@/components/site/brand-mark';
import type { PublicBranding } from '@/components/site/types';

const schema = z.object({
  email: z.string().trim().email('email'),
  password: z.string().min(1, 'required'),
});

type SessionResponse = { user: { locale: string; theme: string; palette?: string } };

export function LoginForm({ branding, hasSite }: { branding: PublicBranding | null; hasSite: boolean }) {
  const t = useTranslations('auth');
  const { setTheme } = useTheme();
  const search = useSearchParams();
  const [error, setError] = useState<string | null>(null);
  const form = useForm<z.infer<typeof schema>>({ resolver: zodResolver(schema), defaultValues: { email: '', password: '' } });

  const onSubmit = form.handleSubmit(async (values) => {
    setError(null);
    const response = await fetch('/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(values),
    });
    if (!response.ok) {
      const body = await response.json().catch(() => ({}));
      const code = new ApiError({ status: response.status, ...body }).code;
      const locked = code === 'ACCOUNT_LOCKED' || code === 'TOO_MANY_ATTEMPTS' || response.status === 429;
      setError(locked ? t('locked') : t('invalid'));
      return;
    }
    const session = (await response.json()) as SessionResponse;
    // Land in the user's preferred language; keep the requested page if any.
    const next = search.get('next');
    const target = next && next.startsWith('/') && !next.startsWith('//') && next !== '/' ? next : '/dashboard';
    // The saved preference wins over the cookie and the browser language from now on.
    setLocaleCookie(session.user.locale);
    // A theme saved on the profile follows the user; « system » (never chosen) keeps this device's choice.
    if (session.user.theme === 'light' || session.user.theme === 'dark') {
      setTheme(session.user.theme);
      setThemeCookie(session.user.theme);
    }
    // Palette resolved by the API (own pick or tenant default): the next page renders with it, no flash.
    setPaletteCookie(toPalette(session.user.palette));
    window.location.assign(target);
  });

  return (
    <div className="site-theme bg-muted/40 relative grid min-h-dvh place-items-center p-4"
      style={branding?.color ? ({ '--tenant': branding.color } as React.CSSProperties) : undefined}>
      {hasSite && (
        <Link href="/" className="text-muted-foreground hover:text-foreground absolute start-4 top-4 inline-flex items-center gap-1.5 text-sm">
          <ArrowLeft className="size-4 rtl:-scale-x-100" aria-hidden />{t('backToSite')}
        </Link>
      )}
      <div className="absolute end-3 top-3 flex gap-1">
        <LocaleSwitcher persist={false} />
        <ThemeToggle persist={false} />
      </div>
      <Card className="w-full max-w-sm">
        <CardHeader className="text-center">
          {branding?.name && (
            <div className="mx-auto mb-3 flex justify-center"><BrandMark branding={branding} variant="vertical" /></div>
          )}
          <CardTitle className="text-lg">{t('title')}</CardTitle>
          <CardDescription>{t('subtitle')}</CardDescription>
        </CardHeader>
        <CardContent>
          <Form {...form}>
            <form onSubmit={onSubmit} className="flex flex-col gap-4" noValidate>
              <FormField control={form.control} name="email" render={({ field }) => (
                <FormItem>
                  <FormLabel>{t('email')}</FormLabel>
                  <FormControl><Input type="email" autoComplete="username" dir="ltr" autoFocus {...field} /></FormControl>
                  <FormMessage />
                </FormItem>
              )} />
              <FormField control={form.control} name="password" render={({ field }) => (
                <FormItem>
                  <FormLabel>{t('password')}</FormLabel>
                  <FormControl><PasswordInput autoComplete="current-password" dir="ltr" {...field} /></FormControl>
                  <FormMessage />
                </FormItem>
              )} />
              {error && <p role="alert" className="bg-destructive-subtle text-destructive rounded-md px-3 py-2 text-sm">{error}</p>}
              <Button type="submit" disabled={form.formState.isSubmitting}>
                {form.formState.isSubmitting && <Loader2 className="size-4 animate-spin" />}
                {t('submit')}
              </Button>
            </form>
          </Form>
        </CardContent>
      </Card>
    </div>
  );
}
