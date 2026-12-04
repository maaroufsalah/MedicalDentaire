'use client';

import { useQuery } from '@tanstack/react-query';
import { ChevronDown, History } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';

export type AuditField = { name: string; type: string; old: string | null; new: string | null };
export type AuditLine = {
  op: 'added' | 'removed' | 'updated' | 'moved'; label: string | null; kind: string | null; quantity: string | null; unit: string | null;
  lot: string | null; location: string | null; toLocation: string | null; fields: AuditField[] | null;
};
export type AuditPayload = { fields: AuditField[]; lines: AuditLine[]; linesTotal: number; details: Record<string, string | null> | null };
export type AuditEntry = {
  id: string; at: string; userId: string | null; userName: string | null; userRole: string | null; module: string; kind: string; action: string;
  entityType: string; entityId: string | null; entityLabel: string | null; parentType: string | null; parentId: string | null; parentLabel: string | null;
  payload: AuditPayload | null; ip: string | null;
};

/** Page of each record or document type (entity type → route); a type without a page is shown without a link. */
const ROUTES: Record<string, string> = {
  Product: '/catalog/products',
  Customer: '/partners/customers',
  Supplier: '/partners/suppliers',
  Quote: '/sales/quotes',
  SalesOrder: '/sales/orders',
  DeliveryNote: '/sales/deliveries',
  Invoice: '/sales/invoices',
  PosSale: '/sales/invoices',
  CreditNote: '/sales/credit-notes',
  PurchaseOrder: '/purchasing/orders',
  GoodsReceipt: '/purchasing/receipts',
  SupplierInvoice: '/purchasing/invoices',
  SupplierReturn: '/purchasing/returns',
  SupplierCreditNote: '/purchasing/credit-notes',
  StockAdjustment: '/stock/adjustments',
  StockTransfer: '/stock/transfers',
  InventoryCount: '/stock/inventory',
  CashSession: '/cash/sessions',
  Shipment: '/deliveries/shipments',
  CodRemittance: '/deliveries/remittances',
};

export function documentHref(type: string | null | undefined, id: string | null | undefined): string | null {
  return type && id && ROUTES[type] ? `${ROUTES[type]}/${id}` : null;
}

export function entryHref(e: AuditEntry): string | null {
  if (e.kind === 'delete' && !e.parentId) return null;
  return documentHref(e.entityType, e.entityId) ?? documentHref(e.parentType, e.parentId);
}

/** Turns structured journal entries into sentences in the reader's language (no technical names, values formatted). */
export function useActivityText() {
  const t = useTranslations('activity');
  const roles = useTranslations('settings.users.roleNames');
  const permissions = useTranslations('permissions.actions');
  const fmt = useFormat();

  const role = (value: string | null) =>
    value ? value.split(', ').map((r) => (roles.has(r) ? roles(r) : r)).join(', ') : null;

  const actor = (name: string | null, roleNames: string | null) => {
    if (!name) return t('system');
    const r = role(roleNames);
    return r ? t('actor', { name, role: r }) : name;
  };

  const entity = (type: string) => (t.has(`entities.${type}`) ? t(`entities.${type}`) : t('entities.fallback'));
  const field = (name: string) => (t.has(`fields.${name}`) ? t(`fields.${name}`) : t('fieldFallback'));

  const value = (type: string, v: string | null): string => {
    if (v == null || v === '') return t('values.empty');
    const n = Number(v);
    switch (type) {
      case 'money': return fmt.money(n);
      case 'qty': return fmt.qty(n);
      case 'number': return fmt.qty(n);
      case 'percent': return fmt.percent(n);
      case 'date': return fmt.date(v);
      case 'bool': return v === 'true' ? t('values.yes') : t('values.no');
      default:
        if (type.startsWith('enum:')) {
          const key = `enums.${type.slice(5)}.${v}`;
          return t.has(key) ? t(key) : v;
        }
        return v;
    }
  };

  const change = (f: AuditField) => {
    if (f.type === 'secret') return t('changeSet', { field: field(f.name), to: t('values.hidden') });
    if (f.old == null) return t('changeSet', { field: field(f.name), to: value(f.type, f.new) });
    return t('change', { field: field(f.name), from: value(f.type, f.old), to: value(f.type, f.new) });
  };

  const quantityText = (l: AuditLine) => {
    const product = l.label ?? t('entities.fallback');
    if (l.quantity == null) return product;
    const n = Number(l.quantity);
    const qty = (l.quantity.startsWith('+') ? '+' : '') + fmt.qty(n);
    return l.unit ? t('lines.quantity', { qty, unit: l.unit, product }) : t('lines.quantityNoUnit', { qty, product });
  };

  const line = (l: AuditLine) => {
    if (l.kind === 'role' || l.kind === 'permission') {
      const text = l.kind === 'permission' && l.label && permissions.has(l.label.replace('.', '_')) ? permissions(l.label.replace('.', '_')) : role(l.label) ?? '';
      const key = l.kind === 'role' ? (l.op === 'added' ? 'lines.roleAdded' : 'lines.roleRemoved') : (l.op === 'added' ? 'lines.permissionAdded' : 'lines.permissionRemoved');
      return t(key, { text });
    }

    const parts = [quantityText(l)];
    if (l.lot) parts.push(t('lines.lot', { lot: l.lot }));
    if (l.op === 'moved') {
      if (l.location && l.toLocation) parts.push(t('lines.transfer', { from: l.location, to: l.toLocation }));
      else if (l.location) parts.push(l.location);
      return parts.join(', ');
    }

    if (l.location) parts.push(l.location);
    const text = parts.join(', ');
    if (l.op === 'added') return t('lines.added', { text });
    if (l.op === 'removed') return t('lines.removed', { text });
    return t('lines.updated', { text: l.label ?? t('entities.fallback'), changes: (l.fields ?? []).map(change).join(' ; ') });
  };

  /** The one field changed by a plain update, when it reads as « a modifié X de Y : a → b ». */
  const singleField = (e: AuditEntry): AuditField | null => {
    const only = e.payload?.fields.length === 1 && e.payload.lines.length === 0 ? e.payload.fields[0] : undefined;
    return e.action === 'Updated' && only && only.type !== 'secret' && only.old != null ? only : null;
  };

  const sentence = (e: AuditEntry) => {
    const who = actor(e.userName, e.userRole);
    const label = e.entityLabel ?? e.parentLabel ?? '';
    const ent = entity(e.entityType);
    const fields = e.payload?.fields ?? [];
    const single = singleField(e);
    let text: string;
    if (t.has(`actions.${e.action}`)) {
      text = t(`actions.${e.action}`, { actor: who, entity: ent, label });
    } else if (e.kind === 'create') {
      text = t('sentence.created', { actor: who, entity: ent, label });
    } else if (e.kind === 'delete') {
      text = t('sentence.deleted', { actor: who, entity: ent, label });
    } else if (e.action === 'StatusChanged' && fields.find((f) => f.name === 'Status')) {
      const s = fields.find((f) => f.name === 'Status')!;
      text = t('sentence.statusChanged', { actor: who, entity: ent, label, from: value(s.type, s.old), to: value(s.type, s.new) });
    } else if (single) {
      text = t('sentence.updatedField', { actor: who, field: field(single.name), label: label || ent, from: value(single.type, single.old), to: value(single.type, single.new) });
    } else if (e.kind === 'update') {
      text = t('sentence.updated', { actor: who, entity: ent, label });
    } else {
      text = t('sentence.other', { actor: who, entity: ent, label });
    }

    // A validation reads with what it moved: « … a validé la réception BR-… : 75 Boîte de Gants nitrile M, lot L123 ».
    const moved = (e.payload?.lines ?? []).filter((l) => l.op === 'moved');
    if (moved.length > 0) {
      const shown = moved.slice(0, 3).map(line).join(' ; ');
      const rest = (e.payload?.linesTotal ?? moved.length) - Math.min(3, moved.length);
      text = t('sentence.withLines', { sentence: text, lines: rest > 0 ? `${shown} ${t('moreLines', { count: rest })}` : shown });
    }

    return text.replace(/\s+/g, ' ').trim();
  };

  /** Everything below the sentence: field changes and lines (minus what the sentence already says). */
  const details = (e: AuditEntry) => {
    const out: string[] = [];
    const fields = e.payload?.fields ?? [];
    if (!singleField(e)) {
      for (const f of fields) {
        if (f.name === 'IsDeleted' || (f.name === 'Status' && e.action === 'StatusChanged')) continue;
        out.push(change(f));
      }
    }

    const lines = e.payload?.lines ?? [];
    for (const l of lines) out.push(line(l));
    const hidden = (e.payload?.linesTotal ?? lines.length) - lines.length;
    if (hidden > 0) out.push(t('moreLines', { count: hidden }));
    return out;
  };

  const moduleName = (m: string) => (t.has(`modules.${m}`) ? t(`modules.${m}`) : m);
  const kindName = (k: string) => (t.has(`kinds.${k}`) ? t(`kinds.${k}`) : k);

  return { actor, role, sentence, details, moduleName, kindName, value };
}

/** One journal entry: the sentence (link to the record), the date and the details on demand. */
export function ActivityEntry({ entry, compact }: { entry: AuditEntry; compact?: boolean }) {
  const t = useTranslations('activity');
  const text = useActivityText();
  const fmt = useFormat();
  const [open, setOpen] = useState(false);
  const href = entryHref(entry);
  const sentence = text.sentence(entry);
  const details = text.details(entry);

  return (
    <div className="space-y-1">
      {href ? <Link href={href} className="text-foreground hover:text-primary hover:underline">{sentence}</Link> : <span>{sentence}</span>}
      <div className="text-muted-foreground flex flex-wrap items-center gap-x-2 text-xs">
        {compact && <span className="whitespace-nowrap">{fmt.dateTime(entry.at)}</span>}
        {details.length > 0 && (
          <button type="button" className="text-primary inline-flex items-center gap-1 hover:underline" onClick={() => setOpen((o) => !o)} aria-expanded={open}>
            {t('details')} ({details.length})
            <ChevronDown className={cn('size-3 transition-transform', open && 'rotate-180')} />
          </button>
        )}
      </div>
      {open && (
        <ul className="text-muted-foreground list-disc space-y-0.5 ps-5 text-xs">
          {details.map((d, i) => <li key={i}>{d}</li>)}
        </ul>
      )}
    </div>
  );
}

/**
 * « Historique » of a record or document page. Loads on demand (collapsed by default) from the history endpoint of the
 * record type, which checks the permission to read that record rather than the journal permission.
 */
export function RecordHistory({ segment, id, className, defaultOpen = false }: { segment: string; id: string; className?: string; defaultOpen?: boolean }) {
  const t = useTranslations('activity');
  const [open, setOpen] = useState(defaultOpen);
  const [size, setSize] = useState(20);
  const { data, isLoading } = useQuery({
    queryKey: ['/history', segment, id, size],
    queryFn: () => api.get<Paged<AuditEntry>>(`/history/${segment}/${id}`, { pageSize: size }),
    enabled: open,
  });

  return (
    <Card className={className}>
      <CardHeader className="flex flex-row items-center justify-between gap-2">
        <div>
          <CardTitle className="flex items-center gap-2 text-base"><History className="size-4" />{t('historyTitle')}</CardTitle>
          {open && <p className="text-muted-foreground mt-1 text-sm">{t('historyHint')}</p>}
        </div>
        <Button variant="outline" size="sm" onClick={() => setOpen((o) => !o)} aria-expanded={open}>
          {open ? t('hide') : t('show')}
          <ChevronDown className={cn('size-4 transition-transform', open && 'rotate-180')} />
        </Button>
      </CardHeader>
      {open && (
        <CardContent>
          {isLoading ? (
            <p className="text-muted-foreground text-sm">…</p>
          ) : !data || data.items.length === 0 ? (
            <p className="text-muted-foreground text-sm">{t('empty')}</p>
          ) : (
            <ol className="border-border space-y-4 border-s ps-4">
              {data.items.map((e) => (
                <li key={e.id} className="text-sm"><ActivityEntry entry={e} compact /></li>
              ))}
            </ol>
          )}
          {data && data.total > data.items.length && size < 200 && (
            <Button variant="ghost" size="sm" className="mt-3" onClick={() => setSize((s) => Math.min(200, s + 40))}>{t('more')}</Button>
          )}
        </CardContent>
      )}
    </Card>
  );
}
