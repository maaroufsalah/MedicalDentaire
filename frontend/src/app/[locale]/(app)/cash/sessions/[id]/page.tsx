'use client';

import { useQuery } from '@tanstack/react-query';
import { ArrowLeft, Lock, Plus, Store } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { CashMovementDialog, CloseSessionDialog, Difference, type CashSession } from '@/components/cash/cash-dialogs';
import { QueryState } from '@/components/data/query-state';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

export default function CashSessionPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const query = useQuery({ queryKey: ['/cash/sessions', id], queryFn: () => api.get<CashSession>(`/cash/sessions/${id}`) });
  return (
    <PermissionGate permission="Cash.View">
      <QueryState query={query}>{(s) => <SessionView session={s} />}</QueryState>
    </PermissionGate>
  );
}

/** One drawer from opening to closing: cash expected, totals per payment method, every cash movement. */
function SessionView({ session }: { session: CashSession }) {
  const t = useTranslations('cash');
  const tc = useTranslations('common');
  const tp = useTranslations('payments');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const can = useCan();
  const [adding, setAdding] = useState(false);
  const [closing, setClosing] = useState(false);
  const open = session.status === 'Open';
  const operate = open && can('Cash.Operate');
  const methods = Object.entries(session.totalsByMethod).filter(([, v]) => v !== 0);

  return (
    <>
      <PageHeader title={session.number} description={`${session.registerName} · ${session.openedByName}`} actions={
        <>
          <StatusBadge tone={statusTone[session.status]}>{td(`statuses.${session.status}`)}</StatusBadge>
          <Button variant="outline" size="sm" asChild><Link href="/cash/sessions"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {open && can('Cash.Pos') && <Button variant="outline" size="sm" asChild><Link href="/cash/pos"><Store className="size-4" />{t('goToPos')}</Link></Button>}
          {operate && <Button variant="outline" size="sm" onClick={() => setAdding(true)}><Plus className="size-4" />{t('movements.add')}</Button>}
          {operate && <Button size="sm" onClick={() => setClosing(true)}><Lock className="size-4" />{t('sessions.close')}</Button>}
        </>
      } />

      <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label={t('openingFloat')} value={fmt.money(session.openingFloat)} hint={fmt.dateTime(session.openedAt)} />
        <Stat label={t('expected')} value={fmt.money(session.expectedAmount)} strong />
        {!open && <Stat label={t('counted')} value={fmt.money(session.countedAmount)} hint={fmt.dateTime(session.closedAt)} />}
        {!open && <Stat label={t('difference')} value={<Difference value={session.difference} />} />}
        {open && (
          <Card className="sm:col-span-2">
            <CardContent>
              <div className="text-muted-foreground mb-2 text-xs">{t('totalsByMethod')}</div>
              {methods.length === 0 ? <div className="text-muted-foreground text-sm">{t('noSalesYet')}</div> : (
                <div className="flex flex-wrap gap-x-6 gap-y-1 text-sm">
                  {methods.map(([m, v]) => <span key={m}>{tp(`methods.${m}`)}: <span className="tabular font-medium">{fmt.amount(v)}</span></span>)}
                </div>
              )}
            </CardContent>
          </Card>
        )}
      </div>
      {!open && methods.length > 0 && (
        <Card className="mb-4">
          <CardContent>
            <div className="text-muted-foreground mb-2 text-xs">{t('totalsByMethod')}</div>
            <div className="flex flex-wrap gap-x-6 gap-y-1 text-sm">
              {methods.map(([m, v]) => <span key={m}>{tp(`methods.${m}`)}: <span className="tabular font-medium">{fmt.amount(v)}</span></span>)}
            </div>
          </CardContent>
        </Card>
      )}

      <div className="bg-card overflow-x-auto rounded-xl border">
        <Table>
          <TableHeader>
            <TableRow className="bg-muted/50">
              <TableHead>{t('movements.at')}</TableHead>
              <TableHead>{t('movements.type')}</TableHead>
              <TableHead>{t('movements.reason')}</TableHead>
              <TableHead>{t('movements.user')}</TableHead>
              <TableHead className="text-end">{t('amount')}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {session.movements.map((m) => (
              <TableRow key={m.id}>
                <TableCell className="whitespace-nowrap">{fmt.dateTime(m.at)}</TableCell>
                <TableCell>{t(`movementTypes.${m.type}`)}</TableCell>
                <TableCell className="text-muted-foreground">{m.reason}</TableCell>
                <TableCell>{m.userName}</TableCell>
                <TableCell className={cn('tabular text-end font-medium', m.amount < 0 ? 'text-destructive' : 'text-success')}>{m.amount > 0 ? '+' : ''}{fmt.amount(m.amount)}</TableCell>
              </TableRow>
            ))}
            {session.movements.length === 0 && <TableRow><TableCell colSpan={5} className="text-muted-foreground h-20 text-center">{t('movements.empty')}</TableCell></TableRow>}
          </TableBody>
        </Table>
      </div>

      {adding && <CashMovementDialog session={session} onClose={() => setAdding(false)} />}
      {closing && <CloseSessionDialog session={session} onClose={() => setClosing(false)} />}
    </>
  );
}

function Stat({ label, value, hint, strong }: { label: string; value: React.ReactNode; hint?: string; strong?: boolean }) {
  return (
    <Card>
      <CardContent>
        <div className="text-muted-foreground text-xs">{label}</div>
        <div className={cn('tabular mt-1', strong ? 'text-2xl font-semibold' : 'text-xl font-medium')}>{value}</div>
        {hint && <div className="text-muted-foreground mt-1 text-xs">{hint}</div>}
      </CardContent>
    </Card>
  );
}
