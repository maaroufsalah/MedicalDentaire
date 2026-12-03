import { Suspense } from 'react';
import { getTranslations } from 'next-intl/server';
import { getPublicSite } from '@/lib/site-server';
import { LoginForm } from './login-form';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }) {
  const { locale } = await params;
  const t = await getTranslations({ locale, namespace: 'auth' });
  return { title: t('title') };
}

export default async function LoginPage() {
  // Sign-in under the tenant's identity (logo, name, colour), resolved from the host name.
  const site = await getPublicSite();
  return (
    <Suspense>
      <LoginForm branding={site?.branding ?? null} hasSite={!!site?.content} />
    </Suspense>
  );
}
