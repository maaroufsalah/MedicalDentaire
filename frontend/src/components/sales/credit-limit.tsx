'use client';

import { useQuery } from '@tanstack/react-query';
import { ShieldAlert } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { ApiError, api, type ErrorParams } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

/** Mirrors CustomerCreditStatus: remaining is null when the customer has no credit limit (0). */
export type CustomerCredit = {
  customerId: string; creditLimit: number; invoicesBalance: number; uninvoiced: number; advances: number; availableCredit: number;
  outstanding: number; remaining: number | null;
};

export const customerCreditKey = (customerId: string) => ['/sales/customers', customerId, 'credit'];

export function useCustomerCredit(customerId: string | null | undefined, enabled = true) {
  const can = useCan();
  return useQuery({
    queryKey: customerCreditKey(customerId ?? ''),
    queryFn: () => api.get<CustomerCredit>(`/sales/customers/${customerId}/credit`),
    enabled: !!customerId && enabled && can('Sales.View'),
  });
}

/** "Encours / Plafond" line shown on the customer page and on sales documents. */
export function CustomerCreditSummary({ customerId, className }: { customerId: string | null | undefined; className?: string }) {
  const t = useTranslations('creditLimit');
  const fmt = useFormat();
  const { data } = useCustomerCredit(customerId);
  if (!data) return null;
  const over = data.remaining !== null && data.remaining < 0;
  return (
    <div className={cn('flex flex-wrap items-center gap-x-6 gap-y-1 text-sm', className)} data-testid="customer-credit">
      <span>{t('outstanding')}: <span className={cn('tabular font-semibold', over && 'text-destructive')}>{fmt.money(data.outstanding)}</span></span>
      <span>{t('limit')}: <span className="tabular font-medium">{data.creditLimit > 0 ? fmt.money(data.creditLimit) : t('noLimit')}</span></span>
      {data.remaining !== null && (
        <span>{t('remaining')}: <span className={cn('tabular font-medium', over ? 'text-destructive' : data.remaining < data.creditLimit * 0.1 && 'text-warning')}>{fmt.money(data.remaining)}</span></span>
      )}
      {data.availableCredit > 0 && <span>{t('availableCredit')}: <span className="tabular font-medium">{fmt.money(data.availableCredit)}</span></span>}
    </div>
  );
}

type Pending = { params: ErrorParams | undefined; resolve: (reason: string | null) => void };

/**
 * Runs an action checked against the customer's credit limit. On CREDIT_LIMIT_EXCEEDED it opens a dialog with the amounts;
 * a user holding Sales.OverrideCreditLimit can type a reason and force (the action is called again with it). Resolves to
 * null when the user gives up.
 */
export function useCreditLimitGuard() {
  const [pending, setPending] = useState<Pending | null>(null);

  async function guard<T>(action: (overrideReason?: string) => Promise<T>): Promise<T | null> {
    try {
      return await action();
    } catch (e) {
      if (!(e instanceof ApiError) || e.code !== 'CREDIT_LIMIT_EXCEEDED') throw e;
      const reason = await new Promise<string | null>((resolve) => setPending({ params: e.params, resolve }));
      setPending(null);
      if (!reason) return null;
      return await action(reason);
    }
  }

  const dialog = pending ? <CreditLimitDialog params={pending.params} onDone={pending.resolve} /> : null;
  return { guard, dialog };
}

function CreditLimitDialog({ params, onDone }: { params: ErrorParams | undefined; onDone: (reason: string | null) => void }) {
  const t = useTranslations('creditLimit');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const [reason, setReason] = useState('');
  const canOverride = can('Sales.OverrideCreditLimit');
  const n = (key: string) => Number(params?.[key] ?? 0);
  return (
    <Dialog open onOpenChange={(o) => !o && onDone(null)}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2"><ShieldAlert className="text-destructive size-5" />{t('exceededTitle')}</DialogTitle>
          <DialogDescription>{t('exceededHint')}</DialogDescription>
        </DialogHeader>
        <dl className="grid grid-cols-2 gap-x-4 gap-y-1 text-sm">
          <dt className="text-muted-foreground">{t('outstanding')}</dt><dd className="tabular text-end">{fmt.money(n('outstanding'))}</dd>
          <dt className="text-muted-foreground">{t('newAmount')}</dt><dd className="tabular text-end">{fmt.money(n('amount'))}</dd>
          <dt className="text-muted-foreground">{t('total')}</dt><dd className="tabular text-destructive text-end font-semibold">{fmt.money(n('total'))}</dd>
          <dt className="text-muted-foreground">{t('limit')}</dt><dd className="tabular text-end">{fmt.money(n('limit'))}</dd>
        </dl>
        {canOverride ? (
          <div className="flex flex-col gap-2">
            <Label htmlFor="credit-override-reason">{t('overrideReason')}</Label>
            <Textarea id="credit-override-reason" rows={2} maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t('overridePlaceholder')} />
          </div>
        ) : (
          <p className="text-muted-foreground text-sm">{t('askManager')}</p>
        )}
        <DialogFooter>
          <Button variant="outline" onClick={() => onDone(null)}>{tc('cancel')}</Button>
          {canOverride && <Button variant="destructive" disabled={!reason.trim()} onClick={() => onDone(reason.trim())}>{t('override')}</Button>}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
