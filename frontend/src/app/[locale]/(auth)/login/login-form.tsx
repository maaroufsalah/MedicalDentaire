'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useSearchParams } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { LocaleSwitcher } from '@/components/layout/locale-switcher';
import { ThemeToggle } from '@/components/layout/theme-toggle';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { ApiError } from '@/lib/api-client';

const schema = z.object({
  email: z.string().trim().email('email'),
  password: z.string().min(1, 'required'),
});

type SessionResponse = { user: { locale: string; theme: string } };

export function LoginForm() {
  const t = useTranslations('auth');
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
    const target = next && next.startsWith('/') && !next.startsWith('//') ? next : '/';
    window.location.assign(`/${session.user.locale}${target === '/' ? '' : target}`);
  });

  return (
    <div className="bg-muted/40 relative grid min-h-dvh place-items-center p-4">
      <div className="absolute end-3 top-3 flex gap-1">
        <LocaleSwitcher persist={false} />
        <ThemeToggle />
      </div>
      <Card className="w-full max-w-sm">
        <CardHeader className="text-center">
          <div className="bg-brand text-primary-foreground mx-auto mb-2 grid size-11 place-items-center rounded-xl font-bold">MD</div>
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
                  <FormControl><Input type="password" autoComplete="current-password" dir="ltr" {...field} /></FormControl>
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
