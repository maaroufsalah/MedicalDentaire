'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, type Tone } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

type Status = 'New' | 'InProgress' | 'Done' | 'Spam';
type Request = {
  id: string; createdAt: string; name: string; organization: string | null; phone: string | null; email: string | null;
  message: string; locale: string; status: Status; notes: string | null;
};

const STATUSES: Status[] = ['New', 'InProgress', 'Done', 'Spam'];
const TONE: Record<Status, Tone> = { New: 'info', InProgress: 'warning', Done: 'success', Spam: 'neutral' };

/** Messages left through the public homepage contact form, followed up by the sales team. */
export default function ContactRequestsPage() {
  const t = useTranslations('contactRequests');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const [params, setParams] = useListParams();
  const [open, setOpen] = useState<Request | null>(null);
  const { data, isLoading } = useQuery({ queryKey: ['/contact-requests', params], queryFn: () => api.get<Paged<Request>>('/contact-requests', params) });

  const columns: ColumnDef<Request, unknown>[] = [
    { accessorKey: 'createdAt', header: t('receivedAt'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.dateTime(row.original.createdAt)}</span> },
    { accessorKey: 'name', header: t('name'), cell: ({ row }) => (
      <div>
        <div className="font-medium">{row.original.name}</div>
        {row.original.organization && <div className="text-muted-foreground text-xs">{row.original.organization}</div>}
      </div>
    ) },
    { id: 'reach', header: t('reach'), cell: ({ row }) => (
      <div className="text-sm" dir="ltr">
        {row.original.phone && <div>{row.original.phone}</div>}
        {row.original.email && <div className="text-muted-foreground">{row.original.email}</div>}
      </div>
    ) },
    { accessorKey: 'message', header: t('message'), cell: ({ row }) => <p className="line-clamp-2 max-w-md text-sm">{row.original.message}</p> },
    { accessorKey: 'status', header: tc('status'), cell: ({ row }) => <StatusBadge tone={TONE[row.original.status]}>{t(`statuses.${row.original.status}`)}</StatusBadge> },
  ];

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams} onRowClick={(r) => setOpen(r)}
        toolbar={
          <Select value={(params.status as string) ?? 'all'} onValueChange={(v) => setParams({ status: v === 'all' ? undefined : v, page: 1 })}>
            <SelectTrigger className="h-9 w-44" aria-label={tc('status')}><SelectValue /></SelectTrigger>
            <SelectContent>
              <SelectItem value="all">{tc('all')}</SelectItem>
              {STATUSES.map((s) => <SelectItem key={s} value={s}>{t(`statuses.${s}`)}</SelectItem>)}
            </SelectContent>
          </Select>
        } />
      {open && <RequestDialog request={open} onClose={() => setOpen(null)} />}
    </>
  );
}

function RequestDialog({ request, onClose }: { request: Request; onClose: () => void }) {
  const t = useTranslations('contactRequests');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const onError = useApiErrorHandler();
  const queryClient = useQueryClient();
  const [status, setStatus] = useState<Status>(request.status);
  const [notes, setNotes] = useState(request.notes ?? '');
  const [busy, setBusy] = useState(false);
  const editable = can('ContactRequests.Manage');

  const save = async () => {
    setBusy(true);
    try {
      await api.put(`/contact-requests/${request.id}`, { status, notes });
      await queryClient.invalidateQueries({ queryKey: ['/contact-requests'] });
      toast.success(tc('saved'));
      onClose();
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{request.name}</DialogTitle>
          <DialogDescription>{[request.organization, fmt.dateTime(request.createdAt)].filter(Boolean).join(' · ')}</DialogDescription>
        </DialogHeader>
        <dl className="grid gap-3 text-sm">
          {request.phone && <div><dt className="text-muted-foreground text-xs">{t('phone')}</dt><dd dir="ltr" className="text-start"><a className="hover:underline" href={`tel:${request.phone.replace(/\s/g, '')}`}>{request.phone}</a></dd></div>}
          {request.email && <div><dt className="text-muted-foreground text-xs">{t('email')}</dt><dd dir="ltr" className="text-start"><a className="hover:underline" href={`mailto:${request.email}`}>{request.email}</a></dd></div>}
          <div><dt className="text-muted-foreground text-xs">{t('message')}</dt><dd className="bg-muted/50 rounded-md p-3 whitespace-pre-line" dir="auto">{request.message}</dd></div>
        </dl>
        <div className="grid gap-3">
          <div className="grid gap-1.5">
            <Label>{tc('status')}</Label>
            <Select value={status} onValueChange={(v) => setStatus(v as Status)} disabled={!editable}>
              <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
              <SelectContent>{STATUSES.map((s) => <SelectItem key={s} value={s}>{t(`statuses.${s}`)}</SelectItem>)}</SelectContent>
            </Select>
          </div>
          <div className="grid gap-1.5">
            <Label htmlFor="contact-notes">{tc('notes')}</Label>
            <Textarea id="contact-notes" rows={3} value={notes} onChange={(e) => setNotes(e.target.value)} disabled={!editable} />
          </div>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('close')}</Button>
          {editable && <Button onClick={() => void save()} disabled={busy}>{busy && <Loader2 className="size-4 animate-spin" />}{tc('save')}</Button>}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
