'use client';

import { CheckCircle2, Loader2 } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';

type Field = 'name' | 'organization' | 'phone' | 'email' | 'message';

/**
 * Public contact form. Saved in the ERP as a contact request (and e-mailed when the tenant's SMTP is on).
 * Anti-spam: a hidden « website » field robots fill in, plus a rate limit per IP on the API.
 */
export function ContactForm({ preview = false }: { preview?: boolean }) {
  const t = useTranslations('site.form');
  const locale = useLocale();
  const [state, setState] = useState<'idle' | 'sending' | 'sent' | 'error' | 'limited'>('idle');
  const [errors, setErrors] = useState<Partial<Record<Field | 'reach', string>>>({});

  const onSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (preview) return;
    const data = Object.fromEntries(new FormData(event.currentTarget)) as Record<string, string>;
    const next: typeof errors = {};
    if (!data.name?.trim()) next.name = t('required');
    if (!data.message?.trim() || data.message.trim().length < 5) next.message = t('messageRequired');
    if (data.email?.trim() && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(data.email.trim())) next.email = t('emailInvalid');
    if (!data.phone?.trim() && !data.email?.trim()) next.reach = t('reachRequired');
    setErrors(next);
    if (Object.keys(next).length > 0) return;

    setState('sending');
    try {
      const response = await fetch('/api/public/contact', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ ...data, host: window.location.host, locale }),
      });
      if (response.status === 429) return setState('limited');
      setState(response.ok ? 'sent' : 'error');
    } catch {
      setState('error');
    }
  };

  if (state === 'sent') {
    return (
      <div role="status" className="flex flex-col items-start gap-3 rounded-xl border p-8">
        <CheckCircle2 className="text-primary size-6" aria-hidden />
        <p className="text-lg font-semibold">{t('sentTitle')}</p>
        <p className="text-muted-foreground">{t('sentText')}</p>
      </div>
    );
  }

  const field = (name: Field, label: string, props: React.ComponentProps<typeof Input> = {}) => (
    <div className="grid gap-1.5">
      <Label htmlFor={`contact-${name}`}>{label}</Label>
      <Input id={`contact-${name}`} name={name} aria-invalid={!!errors[name]} aria-describedby={errors[name] ? `contact-${name}-error` : undefined} className="h-11" {...props} />
      {errors[name] && <p id={`contact-${name}-error`} className="text-destructive text-sm">{errors[name]}</p>}
    </div>
  );

  return (
    <form onSubmit={onSubmit} noValidate className="grid gap-5">
      <div className="grid gap-5 sm:grid-cols-2">
        {field('name', t('name'), { autoComplete: 'name', required: true })}
        {field('organization', t('organization'), { autoComplete: 'organization' })}
        {field('phone', t('phone'), { type: 'tel', autoComplete: 'tel', dir: 'ltr' })}
        {field('email', t('email'), { type: 'email', autoComplete: 'email', dir: 'ltr' })}
      </div>
      {errors.reach && <p className="text-destructive -mt-2 text-sm">{errors.reach}</p>}
      <div className="grid gap-1.5">
        <Label htmlFor="contact-message">{t('message')}</Label>
        <Textarea id="contact-message" name="message" rows={5} required aria-invalid={!!errors.message} aria-describedby={errors.message ? 'contact-message-error' : undefined} />
        {errors.message && <p id="contact-message-error" className="text-destructive text-sm">{errors.message}</p>}
      </div>
      {/* Honeypot: hidden from people and assistive technologies, filled by robots. */}
      <div aria-hidden className="absolute -start-[10000px] h-px w-px overflow-hidden">
        <label htmlFor="contact-website">{t('website')}</label>
        <input id="contact-website" name="website" type="text" tabIndex={-1} autoComplete="off" />
      </div>
      {(state === 'error' || state === 'limited') && (
        <p role="alert" className="bg-destructive-subtle text-destructive rounded-md px-3 py-2 text-sm">{state === 'limited' ? t('limited') : t('error')}</p>
      )}
      <div className="flex flex-wrap items-center gap-4">
        <Button type="submit" size="lg" disabled={state === 'sending' || preview}>
          {state === 'sending' && <Loader2 className="size-4 animate-spin" />}{t('submit')}
        </Button>
        <p className="text-muted-foreground text-xs">{t('privacy')}</p>
      </div>
    </form>
  );
}
