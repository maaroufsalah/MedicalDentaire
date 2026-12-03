'use client';

import { useQuery } from '@tanstack/react-query';
import { Camera, Eraser, Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useMemo, useRef, useState } from 'react';
import { StatusBadge } from '@/components/data/status-badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';
import { type Carrier, type DeliveryMode, type Option, type ShipmentStatus, shipmentTone } from './types';

/** Plain label with the same required marker as FormLabel (these dialogs use local state, not react-hook-form). */
export function FieldLabel({ required, children, ...props }: React.ComponentProps<typeof Label> & { required?: boolean }) {
  return (
    <Label {...props}>
      {children}
      {required && <span aria-hidden className="text-destructive -ms-1">*</span>}
    </Label>
  );
}

export function ShipmentStatusBadge({ status, late }: { status: ShipmentStatus; late?: boolean }) {
  const t = useTranslations('deliveries');
  return (
    <span className="inline-flex flex-wrap items-center gap-1">
      <StatusBadge tone={shipmentTone[status]}>{t(`statuses.${status}`)}</StatusBadge>
      {late && <StatusBadge tone="danger">{t('late')}</StatusBadge>}
    </span>
  );
}

/** Users holding Deliveries.Drive. */
export function useDrivers() {
  return useQuery({ queryKey: ['/deliveries/drivers'], queryFn: () => api.get<Option[]>('/deliveries/drivers'), staleTime: 5 * 60_000 });
}

export function useCarriers(activeOnly = false) {
  return useQuery({
    queryKey: ['/deliveries/carriers', 'all', activeOnly],
    queryFn: () => api.get<Paged<Carrier>>('/deliveries/carriers', { pageSize: 200, activeOnly: activeOnly || undefined }),
    staleTime: 60_000,
  });
}

export const parseAmount = (v: string) => {
  const n = Number(v.replace(',', '.').trim());
  return Number.isFinite(n) ? n : NaN;
};

/** Stores an image through POST /api/files and returns its id. */
export async function uploadFile(file: Blob, fileName: string) {
  const form = new FormData();
  form.append('file', file, fileName);
  const stored = await api.post<{ id: string; fileName: string }>('/files', form);
  return stored.id;
}

/**
 * Signature drawn with the finger or the mouse (pointer events). It is drawn dark on a white
 * surface whatever the theme, because the stored PNG is printed on the delivery slip.
 */
function SignaturePad({ onChange }: { onChange: (canvas: HTMLCanvasElement | null) => void }) {
  const t = useTranslations('deliveries.deliver');
  const ref = useRef<HTMLCanvasElement>(null);
  const drawing = useRef(false);
  const [empty, setEmpty] = useState(true);

  const clear = () => {
    const canvas = ref.current;
    const ctx = canvas?.getContext('2d');
    if (!canvas || !ctx) return;
    ctx.fillStyle = 'white';
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    setEmpty(true);
    onChange(null);
  };

  useEffect(clear, []); // eslint-disable-line react-hooks/exhaustive-deps

  const point = (e: React.PointerEvent<HTMLCanvasElement>) => {
    const canvas = e.currentTarget;
    const rect = canvas.getBoundingClientRect();
    return { x: ((e.clientX - rect.left) / rect.width) * canvas.width, y: ((e.clientY - rect.top) / rect.height) * canvas.height };
  };

  return (
    <div className="flex flex-col gap-2">
      <canvas
        ref={ref}
        width={600}
        height={220}
        aria-label={t('signature')}
        className="h-44 w-full touch-none rounded-md border"
        onPointerDown={(e) => {
          const ctx = e.currentTarget.getContext('2d');
          if (!ctx) return;
          e.currentTarget.setPointerCapture(e.pointerId);
          drawing.current = true;
          const p = point(e);
          ctx.strokeStyle = 'black';
          ctx.lineWidth = 3;
          ctx.lineCap = 'round';
          ctx.lineJoin = 'round';
          ctx.beginPath();
          ctx.moveTo(p.x, p.y);
        }}
        onPointerMove={(e) => {
          if (!drawing.current) return;
          const ctx = e.currentTarget.getContext('2d');
          if (!ctx) return;
          const p = point(e);
          ctx.lineTo(p.x, p.y);
          ctx.stroke();
          if (empty) setEmpty(false);
        }}
        onPointerUp={(e) => {
          drawing.current = false;
          if (!empty) onChange(e.currentTarget);
        }}
        onPointerCancel={() => {
          drawing.current = false;
        }}
      />
      <div className="flex items-center justify-between gap-2">
        <span className="text-muted-foreground text-xs">{empty ? t('signHere') : ''}</span>
        <Button type="button" variant="outline" size="sm" onClick={clear} disabled={empty}><Eraser className="size-4" />{t('clear')}</Button>
      </div>
    </div>
  );
}

export type DeliverPayload = {
  receiverName: string | null; signatureFileId: string | null; photoFileId: string | null; collectedAmount: number | null;
  collectedMethod: 'Cash' | 'Cheque' | null; collectedReference: string | null; note: string | null;
};

/**
 * Proof of delivery and collection. Our driver needs the receiver's name and a signature or a photo,
 * and says how the money was collected; a carrier delivery only records the amount (cash on delivery).
 */
export function DeliverDialog({ mode, codAmount, title, onSubmit, onClose }: {
  mode: DeliveryMode; codAmount: number; title?: string; onSubmit: (payload: DeliverPayload) => Promise<void>; onClose: () => void;
}) {
  const t = useTranslations('deliveries.deliver');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const onError = useApiErrorHandler();
  const driver = mode === 'Driver';
  const [receiver, setReceiver] = useState('');
  const [signature, setSignature] = useState<HTMLCanvasElement | null>(null);
  const [photo, setPhoto] = useState<File | null>(null);
  const [amount, setAmount] = useState(codAmount > 0 ? String(codAmount) : '0');
  const [method, setMethod] = useState<'Cash' | 'Cheque'>('Cash');
  const [reference, setReference] = useState('');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const collected = parseAmount(amount);
  const amountOk = Number.isFinite(collected) && collected >= 0;
  const proofOk = !driver || (receiver.trim() !== '' && (signature !== null || photo !== null));
  const chequeOk = !driver || method !== 'Cheque' || collected <= 0 || reference.trim() !== '';
  const photoUrl = useMemo(() => (photo ? URL.createObjectURL(photo) : null), [photo]);

  useEffect(() => () => {
    if (photoUrl) URL.revokeObjectURL(photoUrl);
  }, [photoUrl]);

  const submit = async () => {
    setBusy(true);
    try {
      const signatureFileId = driver && signature
        ? await uploadFile(await new Promise<Blob>((resolve, reject) => signature.toBlob((b) => (b ? resolve(b) : reject(new Error('signature'))), 'image/png')), 'signature.png')
        : null;
      const photoFileId = photo ? await uploadFile(photo, photo.name || 'photo.jpg') : null;
      await onSubmit({
        receiverName: receiver.trim() || null, signatureFileId, photoFileId, collectedAmount: collected > 0 ? collected : null,
        collectedMethod: driver && collected > 0 ? method : null, collectedReference: driver && collected > 0 && method === 'Cheque' ? reference.trim() : null,
        note: note.trim() || null,
      });
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && !busy && onClose()}>
      <DialogContent className="max-h-[95dvh] overflow-y-auto sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{title ?? t('title')}</DialogTitle>
          {driver && <DialogDescription>{t('proofHint')}</DialogDescription>}
        </DialogHeader>
        <div className="flex flex-col gap-4">
          <div className="flex flex-col gap-2">
            <FieldLabel htmlFor="receiver" required={driver}>{t('receiver')}</FieldLabel>
            <Input id="receiver" className="h-11" value={receiver} onChange={(e) => setReceiver(e.target.value)} maxLength={120} autoComplete="off" />
          </div>
          {driver && (
            <div className="flex flex-col gap-2">
              <Label>{t('signature')}</Label>
              <SignaturePad onChange={setSignature} />
            </div>
          )}
          <div className="flex flex-col gap-2">
            <Label>{driver ? `${t('or')} ${t('photo')}` : t('photo')}</Label>
            <label className={cn('hover:bg-muted flex h-11 cursor-pointer items-center justify-center gap-2 rounded-md border text-sm', photo && 'border-primary')}>
              <Camera className="size-4" />
              {photo ? photo.name : t('takePhoto')}
              <input type="file" accept="image/*" capture="environment" hidden onChange={(e) => setPhoto(e.target.files?.[0] ?? null)} />
            </label>
            {/* eslint-disable-next-line @next/next/no-img-element -- authenticated file or object URL, not optimisable */}
            {photoUrl && <img src={photoUrl} alt={t('photo')} className="max-h-40 self-start rounded-md border object-contain" />}
          </div>
          <div className="grid gap-4 sm:grid-cols-2">
            <div className="flex flex-col gap-2">
              <Label htmlFor="collected">{t('amount')}</Label>
              <Input id="collected" className="tabular h-11 text-end text-lg" dir="ltr" inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)}
                aria-invalid={!amountOk} />
              <span className="text-muted-foreground text-xs">{t('expected', { amount: fmt.amount(codAmount) })}</span>
            </div>
            {driver && collected > 0 && (
              <div className="flex flex-col gap-2">
                <Label>{t('method')}</Label>
                <div className="grid grid-cols-2 gap-2">
                  {(['Cash', 'Cheque'] as const).map((m) => (
                    <Button key={m} type="button" className="h-11" variant={method === m ? 'default' : 'outline'} onClick={() => setMethod(m)} aria-pressed={method === m}>
                      {t(m === 'Cash' ? 'cash' : 'cheque')}
                    </Button>
                  ))}
                </div>
              </div>
            )}
          </div>
          {driver && collected > 0 && method === 'Cheque' && (
            <div className="flex flex-col gap-2">
              <FieldLabel htmlFor="cheque" required>{t('chequeNumber')}</FieldLabel>
              <Input id="cheque" className="h-11 font-mono" dir="ltr" value={reference} onChange={(e) => setReference(e.target.value)} maxLength={100} aria-invalid={!chequeOk} />
            </div>
          )}
          <div className="flex flex-col gap-2">
            <Label htmlFor="deliver-note">{t('note')}</Label>
            <Textarea id="deliver-note" rows={2} value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} />
          </div>
        </div>
        <DialogFooter>
          <Button variant="outline" className="h-11" onClick={onClose} disabled={busy}>{tc('cancel')}</Button>
          <Button className="h-11" disabled={busy || !proofOk || !amountOk || !chequeOk} onClick={() => void submit()}>
            {busy && <Loader2 className="size-4 animate-spin" />}{t('confirm')}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

/** « Signaler un échec »: the reason is mandatory. */
export function FailDialog({ onSubmit, onClose }: { onSubmit: (note: string) => Promise<void>; onClose: () => void }) {
  const t = useTranslations('deliveries.fail');
  const tc = useTranslations('common');
  const onError = useApiErrorHandler();
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    setBusy(true);
    try {
      await onSubmit(note.trim());
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && !busy && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader><DialogTitle>{t('title')}</DialogTitle></DialogHeader>
        <div className="flex flex-col gap-2">
          <FieldLabel htmlFor="fail-reason" required>{t('reason')}</FieldLabel>
          <Textarea id="fail-reason" rows={3} value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} placeholder={t('placeholder')} autoFocus />
        </div>
        <DialogFooter>
          <Button variant="outline" className="h-11 sm:h-9" onClick={onClose} disabled={busy}>{tc('cancel')}</Button>
          <Button variant="destructive" className="h-11 sm:h-9" disabled={busy || !note.trim()} onClick={() => void submit()}>{t('title')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
