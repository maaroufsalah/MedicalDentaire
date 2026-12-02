'use client';

import { useTranslations } from 'next-intl';
import { PageHeader } from '@/components/layout/page-header';
import { useSession } from '@/lib/session';

export default function DashboardPage() {
  const t = useTranslations('dashboard');
  const { data: user } = useSession();
  return <PageHeader title={t('title')} description={user ? t('welcome', { name: user.fullName }) : undefined} />;
}
