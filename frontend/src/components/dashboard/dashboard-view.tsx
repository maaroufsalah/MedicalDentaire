'use client';

import {
  AlertTriangle, ArrowDownRight, ArrowRight, ArrowUpRight, CalendarClock, HandCoins, Landmark, Minus, PackageX, Truck, Wallet,
} from 'lucide-react';
import { useTranslations } from 'next-intl';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Skeleton } from '@/components/ui/skeleton';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link } from '@/i18n/navigation';
import { useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';
import { ChannelChart, RevenueChart, useDh } from './charts';
import type { BalanceSummary, Comparison, Dashboard, DeliveriesSection, MarginLine } from './types';

/** Change vs the previous period, coloured through semantic tokens; directional arrows mirror in RTL. */
function Delta({ value }: { value: Comparison }) {
  const t = useTranslations('dashboard');
  const fmt = useFormat();
  const { current, previous } = value;
  if (previous === 0) {
    return current === 0
      ? <span className="text-muted-foreground inline-flex items-center gap-1 text-xs"><Minus className="size-3.5" />{t('deltaFlat')}</span>
      : <span className="text-success inline-flex items-center gap-1 text-xs font-medium"><ArrowUpRight className="size-3.5 rtl:-scale-x-100" />{t('deltaNew')}</span>;
  }
  const pct = ((current - previous) / Math.abs(previous)) * 100;
  const up = pct >= 0;
  const Icon = up ? ArrowUpRight : ArrowDownRight;
  return (
    <span className={cn('inline-flex items-center gap-1 text-xs font-medium', up ? 'text-success' : 'text-destructive')}>
      <Icon className="size-3.5 rtl:-scale-x-100" />
      <span className="tabular" dir="ltr">{up ? '+' : '−'}{fmt.percent(Math.abs(pct))}</span>
    </span>
  );
}

function Kpi({ title, value, footer, delta, tone }: { title: string; value: string; footer?: React.ReactNode; delta?: React.ReactNode; tone?: 'success' | 'destructive' }) {
  return (
    <Card className="gap-2 py-4">
      <CardContent className="flex flex-col gap-1.5 px-4">
        <div className="flex items-start justify-between gap-2">
          <span className="text-muted-foreground text-sm">{title}</span>
          {delta}
        </div>
        <span className={cn('tabular text-2xl font-semibold tracking-tight', tone === 'success' && 'text-success', tone === 'destructive' && 'text-destructive')}>{value}</span>
        {footer && <span className="text-muted-foreground text-xs">{footer}</span>}
      </CardContent>
    </Card>
  );
}

function SeeAll({ href }: { href: string }) {
  const t = useTranslations('dashboard');
  return (
    <Button variant="ghost" size="sm" asChild className="-me-2">
      <Link href={href}>{t('seeAll')}<ArrowRight className="size-4 rtl:-scale-x-100" /></Link>
    </Button>
  );
}

function Section({ title, icon: Icon, action, children, className }: {
  title: string; icon?: typeof AlertTriangle; action?: React.ReactNode; children: React.ReactNode; className?: string;
}) {
  return (
    <Card className={cn('gap-3', className)}>
      <CardHeader className="flex flex-row items-center justify-between gap-2">
        <CardTitle className="flex items-center gap-2 text-base">{Icon && <Icon className="text-muted-foreground size-4" />}{title}</CardTitle>
        {action}
      </CardHeader>
      <CardContent className="flex-1">{children}</CardContent>
    </Card>
  );
}

const Empty = ({ children }: { children: React.ReactNode }) => <p className="text-muted-foreground py-6 text-center text-sm">{children}</p>;

function Counter({ label, value, tone, href }: { label: string; value: number; tone: 'danger' | 'warning' | 'info'; href?: string }) {
  const body = (
    <>
      <span className={cn('tabular text-xl font-semibold', { danger: 'text-destructive', warning: 'text-warning', info: 'text-info' }[tone])}>{value}</span>
      <span className="text-muted-foreground text-xs">{label}</span>
    </>
  );
  const cls = 'bg-muted/40 flex flex-1 flex-col items-center gap-0.5 rounded-lg border px-2 py-2';
  return href ? <Link href={href} className={cn(cls, 'hover:bg-muted transition-colors')}>{body}</Link> : <div className={cls}>{body}</div>;
}

function BalanceCard({ title, icon, data, href, ns }: { title: string; icon: typeof Wallet; data: BalanceSummary; href: string; ns: 'receivables' | 'payables' }) {
  const t = useTranslations('dashboard');
  const dh = useDh();
  return (
    <Section title={title} icon={icon} action={<SeeAll href={href} />}>
      <div className="grid grid-cols-2 gap-3 [&>*]:min-w-0">
        <div className="flex flex-col gap-0.5">
          <span className="text-muted-foreground text-xs">{t(`${ns}.open`)}</span>
          <span className="tabular text-lg font-semibold">{dh(data.open)}</span>
          <span className="text-muted-foreground text-xs">{t(`${ns}.invoices`, { count: data.openCount })}</span>
        </div>
        <div className="flex flex-col gap-0.5">
          <span className="text-muted-foreground text-xs">{t(`${ns}.overdue`)}</span>
          <span className={cn('tabular text-lg font-semibold', data.overdue > 0 && 'text-destructive')}>{dh(data.overdue)}</span>
          <span className="text-muted-foreground text-xs">{t(`${ns}.invoices`, { count: data.overdueCount })}</span>
        </div>
      </div>
    </Section>
  );
}

export function DashboardSkeleton() {
  return (
    <div className="flex flex-col gap-4" aria-busy="true">
      <div className="grid gap-4 [&>*]:min-w-0 sm:grid-cols-2 xl:grid-cols-3">
        {Array.from({ length: 6 }, (_, i) => <Skeleton key={i} className="h-28 rounded-xl" />)}
      </div>
      <div className="grid gap-4 [&>*]:min-w-0 lg:grid-cols-3">
        <Skeleton className="h-80 rounded-xl lg:col-span-2" />
        <Skeleton className="h-80 rounded-xl" />
      </div>
      <div className="grid gap-4 [&>*]:min-w-0 lg:grid-cols-2">
        {Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-64 rounded-xl" />)}
      </div>
    </div>
  );
}

export function DashboardView({ data }: { data: Dashboard }) {
  const t = useTranslations('dashboard');
  const fmt = useFormat();
  const dh = useDh();
  const { sales, margin, stock, finance, purchasing, cash, deliveries } = data;

  const marginKpi = (title: string, line: MarginLine) => (
    <Kpi title={title} value={dh(line.margin)} tone={line.margin < 0 ? 'destructive' : undefined}
      footer={<>{t('marginRate', { rate: line.rate == null ? '—' : fmt.percent(line.rate) })} · {t('marginCost', { value: dh(line.cost) })}</>} />
  );

  if (!sales && !margin && !stock && !finance && !purchasing && !cash && !deliveries) return <Empty>{t('nothingVisible')}</Empty>;

  return (
    <div className="flex flex-col gap-4">
      {(sales || margin || stock?.stockValue != null) && (
        <div className="grid gap-4 [&>*]:min-w-0 sm:grid-cols-2 xl:grid-cols-3">
          {sales && (
            <>
              <Kpi title={t('kpi.today')} value={dh(sales.today.current)} delta={<Delta value={sales.today} />} footer={t('previous.today', { value: dh(sales.today.previous) })} />
              <Kpi title={t('kpi.month')} value={dh(sales.month.current)} delta={<Delta value={sales.month} />} footer={t('previous.month', { value: dh(sales.month.previous) })} />
              <Kpi title={t('kpi.year')} value={dh(sales.year.current)} delta={<Delta value={sales.year} />} footer={t('previous.year', { value: dh(sales.year.previous) })} />
            </>
          )}
          {margin && marginKpi(t('kpi.marginMonth'), margin.month)}
          {margin && marginKpi(t('kpi.marginYear'), margin.year)}
          {stock?.stockValue != null && <Kpi title={t('kpi.stockValue')} value={dh(stock.stockValue)} footer={t('stockVariants')} />}
        </div>
      )}

      {sales && (
        <div className="grid gap-4 [&>*]:min-w-0 lg:grid-cols-3">
          <Section title={t('chart.daily')} className="lg:col-span-2" action={<span className="text-muted-foreground text-xs">{t('ht')}</span>}>
            <RevenueChart data={sales.daily} />
          </Section>
          <Section title={t('chart.channels')}><ChannelChart data={sales.channels} /></Section>
        </div>
      )}

      {(sales || finance) && (
        <div className="grid gap-4 [&>*]:min-w-0 lg:grid-cols-3">
          {sales && (
            <Section title={t('top.title')} className={finance ? 'lg:col-span-2' : 'lg:col-span-3'}>
              {sales.topProducts.length === 0 ? <Empty>{t('top.empty')}</Empty> : (
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead className="w-8">#</TableHead>
                      <TableHead>{t('top.product')}</TableHead>
                      <TableHead className="text-end">{t('top.quantity')}</TableHead>
                      <TableHead className="text-end">{t('top.revenue')}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {sales.topProducts.map((p, i) => (
                      <TableRow key={p.variantId}>
                        <TableCell className="text-muted-foreground tabular">{i + 1}</TableCell>
                        <TableCell><div>{p.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{p.sku}</div></TableCell>
                        <TableCell className="tabular text-end">{fmt.qty(p.quantity)}</TableCell>
                        <TableCell className="tabular text-end font-medium">{dh(p.revenue)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              )}
            </Section>
          )}
          {finance && (
            <div className={cn('flex flex-col gap-4', !sales && 'lg:col-span-3 lg:grid lg:grid-cols-2')}>
              <BalanceCard title={t('receivables.title')} icon={HandCoins} data={finance.receivables} href="/sales/invoices?overdue=true" ns="receivables" />
              <BalanceCard title={t('payables.title')} icon={Landmark} data={finance.payables} href="/purchasing/invoices?status=Validated" ns="payables" />
            </div>
          )}
        </div>
      )}

      <div className="grid gap-4 [&>*]:min-w-0 lg:grid-cols-2">
        {stock && (
          <Section title={t('stock.title')} icon={PackageX} action={<SeeAll href="/stock/alerts" />}>
            <div className="mb-3 flex gap-3">
              <Counter label={t('stock.out')} value={stock.outOfStock} tone="danger" href="/stock/levels?state=Out" />
              <Counter label={t('stock.low')} value={stock.lowStock} tone="warning" href="/stock/levels?state=Low" />
            </div>
            {stock.alerts.length === 0 ? <Empty>{t('stock.empty')}</Empty> : (
              <ul className="divide-y text-sm">
                {stock.alerts.map((a) => (
                  <li key={a.variantId} className="flex items-center gap-2 py-2">
                    <div className="min-w-0 flex-1"><div className="truncate">{a.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{a.sku}</div></div>
                    <span className="tabular text-muted-foreground text-xs">{fmt.qty(a.available)} / {fmt.qty(a.minStock)}</span>
                    <StatusBadge tone={a.outOfStock ? 'danger' : 'warning'}>{a.outOfStock ? t('stock.outBadge') : t('stock.lowBadge')}</StatusBadge>
                  </li>
                ))}
              </ul>
            )}
          </Section>
        )}

        {stock && (
          <Section title={t('expiry.title')} icon={CalendarClock} action={<SeeAll href="/stock/alerts" />}>
            <div className="mb-3 flex gap-3">
              <Counter label={t('expiry.d30')} value={stock.expiring30} tone="danger" />
              <Counter label={t('expiry.d60')} value={stock.expiring60} tone="warning" />
              <Counter label={t('expiry.d90')} value={stock.expiring90} tone="info" />
            </div>
            {stock.expiring.length === 0 ? <Empty>{t('expiry.empty')}</Empty> : (
              <ul className="divide-y text-sm">
                {stock.expiring.map((e) => (
                  <li key={e.lotId} className="flex items-center gap-2 py-2">
                    <div className="min-w-0 flex-1">
                      <div className="truncate">{e.name}</div>
                      <div className="text-muted-foreground text-xs">{t('expiry.lot', { lot: e.lotNumber })} · {fmt.date(e.expiryDate)} · {fmt.qty(e.onHand)}</div>
                    </div>
                    <StatusBadge tone={e.daysLeft < 0 ? 'danger' : e.daysLeft <= 30 ? 'warning' : 'info'}>
                      {e.daysLeft < 0 ? t('expiry.expired') : t('expiry.daysLeft', { days: e.daysLeft })}
                    </StatusBadge>
                  </li>
                ))}
              </ul>
            )}
          </Section>
        )}

        {purchasing && (
          <Section title={t('receipts.title')} icon={Truck} action={<SeeAll href="/purchasing/orders?status=Confirmed" />}>
            <div className="mb-3 flex gap-3"><Counter label={t('receipts.title')} value={purchasing.pendingCount} tone="info" /></div>
            {purchasing.pending.length === 0 ? <Empty>{t('receipts.empty')}</Empty> : (
              <ul className="divide-y text-sm">
                {purchasing.pending.map((o) => (
                  <li key={o.id}>
                    <Link href={`/purchasing/orders/${o.id}`} className="hover:bg-muted/50 -mx-2 flex items-center gap-2 rounded-md px-2 py-2">
                      <div className="min-w-0 flex-1">
                        <div className="truncate"><span className="font-mono" dir="ltr">{o.number}</span> · {o.supplierName}</div>
                        <div className="text-muted-foreground text-xs">{o.expectedDate ? t('receipts.expected', { date: fmt.date(o.expectedDate) }) : t('receipts.noDate')}</div>
                      </div>
                      <StatusBadge tone={statusTone[o.status]}><StatusLabel status={o.status} /></StatusBadge>
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </Section>
        )}

        {deliveries && <DeliveriesCard data={deliveries} />}
        {cash && (
          <Section title={t('cash.title')} icon={Wallet} action={<SeeAll href="/cash/sessions" />}>
            {cash.openSessions.length === 0 ? <Empty>{t('cash.empty')}</Empty> : (
              <ul className="divide-y text-sm">
                {cash.openSessions.map((s) => (
                  <li key={s.id}>
                    <Link href={`/cash/sessions/${s.id}`} className="hover:bg-muted/50 -mx-2 flex items-center gap-2 rounded-md px-2 py-2">
                      <div className="min-w-0 flex-1">
                        <div className="truncate">{s.registerName} · <span className="font-mono" dir="ltr">{s.number}</span></div>
                        <div className="text-muted-foreground text-xs">{t('cash.openedBy', { name: s.openedByName, date: fmt.dateTime(s.openedAt) })}</div>
                      </div>
                      <div className="text-end">
                        <div className="text-muted-foreground text-xs">{t('cash.expected')}</div>
                        <div className="tabular font-medium">{dh(s.expectedAmount)}</div>
                      </div>
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </Section>
        )}
      </div>
    </div>
  );
}

/** Shipments of the day, late and failed ones, and cash on delivery not yet remitted; each figure opens the filtered list. */
function DeliveriesCard({ data }: { data: DeliveriesSection }) {
  const t = useTranslations('dashboard.deliveries');
  const dh = useDh();
  return (
    <Section title={t('title')} icon={Truck} action={<SeeAll href="/deliveries/shipments" />}>
      <div className="grid grid-cols-2 gap-3 [&>*]:min-w-0">
        <Link href="/deliveries/shipments" className="bg-muted/40 hover:bg-muted flex flex-col gap-0.5 rounded-lg border p-3 transition-colors">
          <span className="text-muted-foreground text-xs">{t('today')}</span>
          <span className="tabular text-xl font-semibold">{data.today}</span>
          <span className="text-muted-foreground text-xs">{t('deliveredToday', { count: data.deliveredToday })}</span>
        </Link>
        <Link href="/deliveries/shipments?codPending=true" className="bg-muted/40 hover:bg-muted flex flex-col gap-0.5 rounded-lg border p-3 transition-colors">
          <span className="text-muted-foreground text-xs">{t('cod')}</span>
          <span className={cn('tabular text-xl font-semibold', data.codToRemit > 0 && 'text-warning')}>{dh(data.codToRemit)}</span>
          <span className="text-muted-foreground text-xs">{t('codCount', { count: data.codToRemitCount })}</span>
        </Link>
      </div>
      <div className="mt-3 flex gap-3">
        <Counter label={t('late')} value={data.late} tone="danger" href="/deliveries/shipments?late=true" />
        <Counter label={t('failed')} value={data.failed} tone="warning" href="/deliveries/shipments?status=Failed" />
      </div>
    </Section>
  );
}

function StatusLabel({ status }: { status: string }) {
  const t = useTranslations('documents');
  return <>{t(`statuses.${status}`)}</>;
}
