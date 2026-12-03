'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { ArrowDownLeft, ArrowUpRight, Ban, Link2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Textarea } from '@/components/ui/textarea';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

const METHODS = ['Cash', 'Cheque', 'Transfer', 'Card', 'CashOnDelivery'] as const;
type Direction = 'In' | 'Out';
type PaymentRow = { id: string; number: string; paymentDate: string; direction: Direction; partnerName: string; method: string; amount: number; unallocated: number; status: string; reference: string | null };
type Payment = PaymentRow & { customerId: string | null; supplierId: string | null; chequeDueDate: string | null; notes: string | null; cashSessionId: string | null;
  allocations: { id: string; invoiceId: string | null; supplierInvoiceId: string | null; documentNumber: string; amount: number }[] };
type OpenDocument = { id: string; number: string; date: string; dueDate: string | null; totalTtc: number; balance: number };
/** The partner comes with its open documents: no /partners call (Partners.View) is needed to show who pays. */
type OpenDocuments = { partnerId: string; partnerCode: string; partnerName: string; documents: OpenDocument[] };

const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;

/** Spreads an amount over open documents, oldest first (the list comes sorted by due date). */
function allocateOldestFirst(docs: OpenDocument[], total: number) {
  let left = total;
  const next: Record<string, number> = {};
  for (const d of docs) {
    const take = round2(Math.min(left, d.balance));
    if (take > 0) next[d.id] = take;
    left = round2(left - take);
  }
  return next;
}

const toAllocations = (direction: Direction, allocations: Record<string, number>) =>
  Object.entries(allocations).filter(([, v]) => v > 0)
    .map(([id, v]) => (direction === 'In' ? { invoiceId: id, supplierInvoiceId: null, amount: v } : { invoiceId: null, supplierInvoiceId: id, amount: v }));

/** Open documents of a partner with an editable amount per document. */
function AllocationTable({ docs, loading, allocations, onChange }: {
  docs: OpenDocument[]; loading: boolean; allocations: Record<string, number>; onChange: (next: Record<string, number>) => void;
}) {
  const t = useTranslations('payments');
  const td = useTranslations('documents');
  const fmt = useFormat();
  return (
    <div className="max-h-56 overflow-y-auto rounded-md border">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>{td('number')}</TableHead>
            <TableHead>{td('dueDate')}</TableHead>
            <TableHead className="text-end">{td('balance')}</TableHead>
            <TableHead className="w-32 text-end">{t('allocated')}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {loading && <TableRow><TableCell colSpan={4}><Skeleton className="h-4 w-full" /></TableCell></TableRow>}
          {docs.map((d) => (
            <TableRow key={d.id}>
              <TableCell className="font-mono text-sm" dir="ltr">{d.number}</TableCell>
              <TableCell className={cn(d.dueDate && d.dueDate < todayIso() && 'text-destructive')}>{fmt.date(d.dueDate ?? d.date)}</TableCell>
              <TableCell className="tabular text-end">{fmt.amount(d.balance)}</TableCell>
              <TableCell>
                <Input className="tabular h-8 text-end" dir="ltr" inputMode="decimal" aria-label={t('allocated')} value={allocations[d.id] ?? ''} placeholder="0"
                  onChange={(e) => onChange({ ...allocations, [d.id]: Math.min(d.balance, Number(e.target.value.replace(',', '.')) || 0) })} />
              </TableCell>
            </TableRow>
          ))}
          {!loading && docs.length === 0 && <TableRow><TableCell colSpan={4} className="text-muted-foreground h-14 text-center">{t('noOpenDocuments')}</TableCell></TableRow>}
        </TableBody>
      </Table>
    </div>
  );
}

/**
 * Customer receipts (In) and supplier payments (Out). A new payment is allocated to the partner's
 * open invoices, oldest first by default; what is not allocated stays as an advance on the account.
 * Invoice screens link here with `?new=in|out&customerId|supplierId=…&invoiceId=…`.
 */
export default function PaymentsPage() {
  const t = useTranslations('payments');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const can = useCan();
  const [params, setParams] = useListParams();
  const [selected, setSelected] = useState<string | null>(null);
  const query = { ...params, new: undefined, customerId: undefined, supplierId: undefined, invoiceId: undefined };
  const { data, isLoading, isError, refetch } = useQuery({ queryKey: ['/payments', query], queryFn: () => api.get<Paged<PaymentRow>>('/payments', query) });
  const creating = params.new === 'in' || params.new === 'out' ? (params.new === 'in' ? 'In' : 'Out') : null;
  const closeNew = () => setParams({ new: undefined, customerId: undefined, supplierId: undefined, invoiceId: undefined });

  const columns: ColumnDef<PaymentRow, unknown>[] = [
    { accessorKey: 'number', header: td('number'), cell: ({ row }) => <span className="font-mono text-sm font-medium" dir="ltr">{row.original.number}</span> },
    { accessorKey: 'paymentDate', header: td('date'), cell: ({ row }) => fmt.date(row.original.paymentDate) },
    { accessorKey: 'direction', header: t('direction'), cell: ({ row }) => <DirectionBadge direction={row.original.direction} /> },
    { accessorKey: 'partnerName', header: t('partner') },
    { accessorKey: 'method', header: t('method'), cell: ({ row }) => t(`methods.${row.original.method}`) },
    { accessorKey: 'reference', header: t('reference'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.reference}</span> },
    { accessorKey: 'amount', header: t('amount'), meta: { align: 'end' }, cell: ({ row }) => <span className="font-medium">{fmt.amount(row.original.amount)}</span> },
    { accessorKey: 'unallocated', header: t('unallocated'), meta: { align: 'end' }, cell: ({ row }) => <span className={row.original.unallocated > 0 ? 'text-warning' : 'text-muted-foreground'}>{fmt.amount(row.original.unallocated)}</span> },
    { accessorKey: 'status', header: tc('status'), cell: ({ row }) => <StatusBadge tone={statusTone[row.original.status]}>{td(`statuses.${row.original.status}`)}</StatusBadge> },
  ];

  return (
    <PermissionGate permission="Payments.View">
      <PageHeader title={t('title')} description={t('hint')} actions={
        <>
          {can('Payments.Disburse') && <Button size="sm" variant="outline" onClick={() => setParams({ new: 'out' })}><ArrowUpRight className="size-4 rtl:-scale-x-100" />{t('newOut')}</Button>}
          {can('Payments.Collect') && <Button size="sm" onClick={() => setParams({ new: 'in' })}><ArrowDownLeft className="size-4 rtl:-scale-x-100" />{t('newIn')}</Button>}
        </>
      } />
      <DataTable columns={columns} data={data} loading={isLoading} error={isError} onRetry={() => void refetch()} params={params} onParams={setParams}
        empty={t('empty')} onRowClick={(r) => setSelected(r.id)}
        toolbar={
          <div className="flex flex-wrap items-center gap-2">
            <Select value={(params.direction as string) ?? 'all'} onValueChange={(v) => setParams({ direction: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-40"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('allDirections')}</SelectItem>
                <SelectItem value="In">{t('directions.In')}</SelectItem>
                <SelectItem value="Out">{t('directions.Out')}</SelectItem>
              </SelectContent>
            </Select>
            <Select value={(params.method as string) ?? 'all'} onValueChange={(v) => setParams({ method: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-44"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('allMethods')}</SelectItem>
                {METHODS.map((m) => <SelectItem key={m} value={m}>{t(`methods.${m}`)}</SelectItem>)}
              </SelectContent>
            </Select>
            <Input type="date" className="h-9 w-40" aria-label={t('from')} value={(params.from as string) ?? ''} onChange={(e) => setParams({ from: e.target.value || undefined })} />
            <Input type="date" className="h-9 w-40" aria-label={t('to')} value={(params.to as string) ?? ''} onChange={(e) => setParams({ to: e.target.value || undefined })} />
          </div>
        } />
      {creating && (
        <NewPaymentDialog key={`${creating}-${params.customerId ?? ''}-${params.supplierId ?? ''}-${params.invoiceId ?? ''}`} direction={creating}
          partnerId={(creating === 'In' ? params.customerId : params.supplierId) as string | undefined} invoiceId={params.invoiceId as string | undefined}
          onClose={closeNew} onCreated={(id) => { closeNew(); setSelected(id); }} />
      )}
      {selected && <PaymentDialog id={selected} onClose={() => setSelected(null)} />}
    </PermissionGate>
  );
}

function DirectionBadge({ direction }: { direction: Direction }) {
  const t = useTranslations('payments');
  return <StatusBadge tone={direction === 'In' ? 'success' : 'warning'}>{t(`directions.${direction}`)}</StatusBadge>;
}

function NewPaymentDialog({ direction, partnerId: initialPartner, invoiceId, onClose, onCreated }: {
  direction: Direction; partnerId?: string; invoiceId?: string; onClose: () => void; onCreated: (id: string) => void;
}) {
  const t = useTranslations('payments');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tv = useTranslations('validation');
  const fmt = useFormat();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const can = useCan();
  const canPickPartner = can('Partners.View');
  const kind = direction === 'In' ? 'customers' : 'suppliers';
  const [partnerId, setPartnerId] = useState<string | null>(initialPartner ?? null);
  const [method, setMethod] = useState<string>(direction === 'In' ? 'Cheque' : 'Transfer');
  const [amount, setAmount] = useState('');
  const [date, setDate] = useState(todayIso());
  const [reference, setReference] = useState('');
  const [chequeDue, setChequeDue] = useState('');
  const [notes, setNotes] = useState('');
  const [alloc, setAlloc] = useState<Record<string, number> | null>(null);
  const [busy, setBusy] = useState(false);
  const open = useQuery({
    queryKey: ['/payments/open-documents', kind, partnerId],
    queryFn: () => api.get<OpenDocuments>('/payments/open-documents', direction === 'In' ? { customerId: partnerId } : { supplierId: partnerId }),
    enabled: !!partnerId,
  });
  const docs = open.data?.documents ?? [];
  const partnerLabel = open.data ? `${open.data.partnerName} · ${open.data.partnerCode}` : null;
  const value = Number(amount.replace(',', '.')) || 0;

  const autoAllocate = (total: number) => allocateOldestFirst(docs, total);

  // First load with an invoice from the URL: amount = its balance, allocated to it.
  if (invoiceId && alloc === null && open.data) {
    const doc = open.data.documents.find((d) => d.id === invoiceId);
    if (doc) {
      setAmount(String(doc.balance));
      setAlloc({ [doc.id]: doc.balance });
    } else {
      setAlloc({});
    }
  }

  const allocations = alloc ?? {};
  const allocated = round2(Object.values(allocations).reduce((s, v) => s + v, 0));
  const left = round2(value - allocated);
  const needsReference = method === 'Cheque' || method === 'Transfer';
  const dueBeforeDate = method === 'Cheque' && !!chequeDue && chequeDue < date;
  const valid = !!partnerId && value > 0 && left >= 0 && (!needsReference || reference.trim().length > 0) && !dueBeforeDate;

  const submit = async () => {
    setBusy(true);
    try {
      const body = {
        customerId: direction === 'In' ? partnerId : null, supplierId: direction === 'Out' ? partnerId : null, method, amount: value, paymentDate: date,
        reference: reference || null, chequeDueDate: method === 'Cheque' && chequeDue ? chequeDue : null, notes: notes || null, autoAllocate: false,
        allocations: toAllocations(direction, allocations),
      };
      const created = await api.post<Payment>(direction === 'In' ? '/payments/in' : '/payments/out', body);
      await Promise.all(['/payments', '/sales/invoices', '/purchasing/invoices', '/partners/customers', '/partners/suppliers', '/cash/sessions'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      toast.success(t('recorded', { number: created.number }));
      onCreated(created.id);
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle>{direction === 'In' ? t('newIn') : t('newOut')}</DialogTitle>
          <DialogDescription>{t('allocationHint')}</DialogDescription>
        </DialogHeader>
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="flex flex-col gap-2 sm:col-span-2">
            <Label>{direction === 'In' ? t('customer') : t('supplier')}</Label>
            {canPickPartner ? (
              <RemoteSelect endpoint={`/partners/${kind}`} value={partnerId} initialLabel={partnerLabel} toLabel={(r) => `${r.name} · ${r.code}`}
                onChange={(id) => { setPartnerId(id); setAlloc({}); }} />
            ) : partnerId ? (
              <Input readOnly value={partnerLabel ?? ''} aria-busy={open.isLoading} />
            ) : (
              <p className="text-muted-foreground text-sm">{t('partnerFromInvoice')}</p>
            )}
          </div>
          <div className="flex flex-col gap-2">
            <Label>{t('method')}</Label>
            <Select value={method} onValueChange={setMethod}>
              <SelectTrigger><SelectValue /></SelectTrigger>
              <SelectContent>{METHODS.map((m) => <SelectItem key={m} value={m}>{t(`methods.${m}`)}</SelectItem>)}</SelectContent>
            </Select>
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="pay-amount">{t('amount')}<span aria-hidden className="text-destructive -ms-1">*</span></Label>
            <Input id="pay-amount" className="tabular text-end" dir="ltr" inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)}
              onBlur={() => { if (alloc === null || allocated === 0) setAlloc(autoAllocate(value)); }} />
          </div>
          <div className="flex flex-col gap-2"><Label htmlFor="pay-date">{td('date')}</Label><Input id="pay-date" type="date" value={date} onChange={(e) => setDate(e.target.value)} /></div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="pay-ref">{method === 'Cheque' ? t('chequeNumber') : t('reference')}{needsReference && <span aria-hidden className="text-destructive -ms-1">*</span>}</Label>
            <Input id="pay-ref" dir="ltr" value={reference} onChange={(e) => setReference(e.target.value)} />
          </div>
          {method === 'Cheque' && <div className="flex flex-col gap-2"><Label htmlFor="pay-due">{t('chequeDueDate')}</Label><Input id="pay-due" type="date" value={chequeDue} min={date} aria-invalid={dueBeforeDate} onChange={(e) => setChequeDue(e.target.value)} />{dueBeforeDate && <p className="text-destructive text-sm">{tv('dueBeforeDate')}</p>}</div>}
          <div className="flex flex-col gap-2 sm:col-span-2"><Label htmlFor="pay-notes">{tc('notes')}</Label><Textarea id="pay-notes" rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} /></div>
        </div>

        {partnerId && (
          <div className="flex flex-col gap-2">
            <div className="flex items-center justify-between gap-2">
              <Label>{t('openDocuments')}</Label>
              <Button type="button" variant="link" size="sm" className="h-auto p-0" disabled={value <= 0} onClick={() => setAlloc(autoAllocate(value))}>{t('autoAllocate')}</Button>
            </div>
            <AllocationTable docs={docs} loading={open.isLoading} allocations={allocations} onChange={setAlloc} />
            <div className="flex flex-wrap justify-end gap-x-6 text-sm">
              <span>{t('allocated')}: <span className="tabular font-medium">{fmt.amount(allocated)}</span></span>
              <span className={left < 0 ? 'text-destructive' : left > 0 ? 'text-warning' : ''}>{left < 0 ? t('overAllocated') : t('advance')}: <span className="tabular font-medium">{fmt.amount(Math.abs(left))}</span></span>
            </div>
          </div>
        )}
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || !valid} onClick={submit}>{tc('save')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function PaymentDialog({ id, onClose }: { id: string; onClose: () => void }) {
  const t = useTranslations('payments');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [reason, setReason] = useState('');
  const [cancelling, setCancelling] = useState(false);
  const [allocating, setAllocating] = useState(false);
  const { data: p, isError, refetch } = useQuery({ queryKey: ['/payments', id], queryFn: () => api.get<Payment>(`/payments/${id}`) });
  // Collecting and paying are separate rights: a payment is handled with the right of its direction.
  const canHandle = !!p && can(p.direction === 'In' ? 'Payments.Collect' : 'Payments.Disburse');

  const cancel = async () => {
    try {
      queryClient.setQueryData(['/payments', id], await api.post<Payment>(`/payments/${id}/cancel`, { reason }));
      await Promise.all(['/payments', '/sales/invoices', '/purchasing/invoices', '/cash/sessions'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      setCancelling(false);
      toast.success(td('statuses.Cancelled'));
    } catch (e) {
      onError(e);
    }
  };

  if (allocating && p) return <AllocatePaymentDialog payment={p} onClose={() => setAllocating(false)} />;

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2"><span dir="ltr">{p?.number ?? '…'}</span>{p && <DirectionBadge direction={p.direction} />}</DialogTitle>
          <DialogDescription>{p?.partnerName}</DialogDescription>
        </DialogHeader>
        {isError && <div className="text-destructive text-sm" role="alert">{tc('loadError')} <Button variant="link" size="sm" onClick={() => void refetch()}>{tc('retry')}</Button></div>}
        {!p && !isError && <Skeleton className="h-40 w-full" />}
        {p && (
          <div className="flex flex-col gap-4 text-sm">
            <dl className="grid grid-cols-2 gap-x-4 gap-y-2">
              <dt className="text-muted-foreground">{td('date')}</dt><dd>{fmt.date(p.paymentDate)}</dd>
              <dt className="text-muted-foreground">{t('method')}</dt><dd>{t(`methods.${p.method}`)}</dd>
              {p.reference && <><dt className="text-muted-foreground">{t('reference')}</dt><dd className="font-mono" dir="ltr">{p.reference}</dd></>}
              {p.chequeDueDate && <><dt className="text-muted-foreground">{t('chequeDueDate')}</dt><dd>{fmt.date(p.chequeDueDate)}</dd></>}
              <dt className="text-muted-foreground">{t('amount')}</dt><dd className="tabular font-semibold">{fmt.money(p.amount)}</dd>
              <dt className="text-muted-foreground">{t('unallocated')}</dt><dd className="tabular">{fmt.money(p.unallocated)}</dd>
              <dt className="text-muted-foreground">{tc('status')}</dt><dd><StatusBadge tone={statusTone[p.status]}>{td(`statuses.${p.status}`)}</StatusBadge></dd>
              {p.notes && <><dt className="text-muted-foreground">{tc('notes')}</dt><dd>{p.notes}</dd></>}
            </dl>
            <div>
              <div className="mb-1 font-medium">{t('allocations')}</div>
              {p.allocations.length === 0 ? <p className="text-muted-foreground">{t('noAllocations')}</p> : (
                <ul className="divide-y rounded-md border">
                  {p.allocations.map((a) => (
                    <li key={a.id} className="flex items-center justify-between px-3 py-2">
                      <Link href={a.invoiceId ? `/sales/invoices/${a.invoiceId}` : `/purchasing/invoices/${a.supplierInvoiceId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{a.documentNumber}</Link>
                      <span className="tabular">{fmt.amount(a.amount)}</span>
                    </li>
                  ))}
                </ul>
              )}
            </div>
            {cancelling && (
              <div className="flex flex-col gap-2">
                <Label htmlFor="pay-cancel">{t('cancelReason')}</Label>
                <Input id="pay-cancel" value={reason} onChange={(e) => setReason(e.target.value)} autoFocus />
              </div>
            )}
          </div>
        )}
        <DialogFooter>
          {p?.status === 'Validated' && canHandle && p.unallocated > 0 && !cancelling && (
            <Button variant="outline" onClick={() => setAllocating(true)}><Link2 className="size-4" />{t('allocate')}</Button>
          )}
          {p?.status === 'Validated' && canHandle && (
            cancelling
              ? <Button variant="destructive" disabled={!reason.trim()} onClick={cancel}>{t('confirmCancel')}</Button>
              : <Button variant="outline" className="text-destructive" onClick={() => setCancelling(true)}><Ban className="size-4" />{t('cancel')}</Button>
          )}
          <Button variant="outline" onClick={onClose}>{tc('close')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

/** Applies the unallocated rest of a payment (an advance) to the partner's open documents, oldest first by default. */
function AllocatePaymentDialog({ payment, onClose }: { payment: Payment; onClose: () => void }) {
  const t = useTranslations('payments');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [alloc, setAlloc] = useState<Record<string, number> | null>(null);
  const [busy, setBusy] = useState(false);
  const partner = payment.direction === 'In' ? { customerId: payment.customerId } : { supplierId: payment.supplierId };
  const open = useQuery({
    queryKey: ['/payments/open-documents', payment.direction, payment.customerId ?? payment.supplierId],
    queryFn: () => api.get<OpenDocuments>('/payments/open-documents', partner),
  });
  const docs = open.data?.documents ?? [];
  if (alloc === null && open.data) setAlloc(allocateOldestFirst(open.data.documents, payment.unallocated));
  const allocations = alloc ?? {};
  const allocated = round2(Object.values(allocations).reduce((s, v) => s + v, 0));
  const left = round2(payment.unallocated - allocated);

  const submit = async () => {
    setBusy(true);
    try {
      queryClient.setQueryData(['/payments', payment.id], await api.post<Payment>(`/payments/${payment.id}/allocate`, { allocations: toAllocations(payment.direction, allocations) }));
      await Promise.all(['/payments', '/payments/open-documents', '/sales/invoices', '/purchasing/invoices', '/partners/customers', '/partners/suppliers'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      toast.success(t('allocatedDone'));
      onClose();
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle>{t('allocateTitle', { number: payment.number })}</DialogTitle>
          <DialogDescription>{t('allocateHint', { amount: fmt.money(payment.unallocated) })}</DialogDescription>
        </DialogHeader>
        <AllocationTable docs={docs} loading={open.isLoading} allocations={allocations} onChange={setAlloc} />
        <div className="flex flex-wrap justify-end gap-x-6 text-sm">
          <span>{t('allocated')}: <span className="tabular font-medium">{fmt.amount(allocated)}</span></span>
          <span className={left < 0 ? 'text-destructive' : left > 0 ? 'text-warning' : ''}>{left < 0 ? t('overAllocated') : t('advance')}: <span className="tabular font-medium">{fmt.amount(Math.abs(left))}</span></span>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || allocated <= 0 || left < 0} onClick={submit}>{t('allocate')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
