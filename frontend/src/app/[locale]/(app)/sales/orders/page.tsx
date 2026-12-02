'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { useCan } from '@/lib/session';

const CHANNELS = ['Direct', 'Pos', 'WooCommerce'] as const;

export default function SalesOrdersPage() {
  const t = useTranslations('sales');
  const can = useCan();
  const [params, setParams] = useListParams();
  return (
    <PermissionGate permission="Sales.View">
      <PageHeader title={t('orders.title')} description={t('orders.hint')} actions={can('Sales.ManageOrders') && <Button size="sm" asChild><Link href="/sales/orders/new"><Plus className="size-4" />{t('orders.new')}</Link></Button>} />
      <DocumentList endpoint="/sales/orders" href="/sales/orders" partnerLabel={t('customer')} showProgress progressLabel={t('delivered')} empty={t('orders.empty')}
        statuses={['Draft', 'Confirmed', 'PartiallyDelivered', 'Delivered', 'Invoiced', 'Closed', 'Cancelled']}
        toolbar={
          <Select value={(params.channel as string) ?? 'all'} onValueChange={(v) => setParams({ channel: v === 'all' ? undefined : v })}>
            <SelectTrigger className="h-9 w-44"><SelectValue /></SelectTrigger>
            <SelectContent>
              <SelectItem value="all">{t('allChannels')}</SelectItem>
              {CHANNELS.map((c) => <SelectItem key={c} value={c}>{t(`channels.${c}`)}</SelectItem>)}
            </SelectContent>
          </Select>
        } />
    </PermissionGate>
  );
}
