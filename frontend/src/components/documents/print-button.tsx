'use client';

import { ChevronDown, Printer } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';

/** Route slugs of GET /api/documents/{type}/{id}/pdf. */
export type PrintableType =
  | 'quote' | 'sales-order' | 'delivery-note' | 'invoice' | 'credit-note' | 'purchase-order' | 'goods-receipt' | 'pos-ticket'
  | 'customer-statement' | 'supplier-statement' | 'supplier-credit-note' | 'shipment';

export type PrintLanguage = 'fr' | 'ar' | 'ar-fr';

const LANGUAGES: { value: PrintLanguage; label: 'fr' | 'ar' | 'arFr' }[] = [
  { value: 'fr', label: 'fr' },
  { value: 'ar', label: 'ar' },
  { value: 'ar-fr', label: 'arFr' },
];

type Props = {
  type?: PrintableType;
  id?: string;
  /** PDF endpoint outside /documents/{type}/{id}/pdf (e.g. the route sheet); `type` and `id` are then ignored. */
  path?: string;
  /** Defaults to the UI locale (English UI prints in French, the legal language of the documents). */
  defaultLanguage?: PrintLanguage;
  size?: 'sm' | 'default';
  variant?: 'outline' | 'default' | 'secondary' | 'ghost';
  /** Overrides the "Imprimer" caption (e.g. "Imprimer le ticket"). */
  label?: string;
  /** Extra query parameters, e.g. the cash tendered for the POS ticket. */
  params?: Record<string, string | number>;
  /** Languages offered in the menu; the POS ticket has no bilingual version. */
  languages?: PrintLanguage[];
};

/**
 * "Imprimer" split button: the main part opens the PDF in the default language, the chevron offers
 * FR / AR / bilingual. The PDF is fetched through the authenticated API client, then shown from an
 * object URL in a tab opened synchronously on click (so popup blockers let it through).
 */
export function PrintButton({ type, id, path, defaultLanguage, size = 'sm', variant = 'outline', label, params, languages }: Props) {
  const t = useTranslations('documents.print');
  const tc = useTranslations('common');
  const locale = useLocale();
  const onError = useApiErrorHandler();
  const [busy, setBusy] = useState(false);
  const fallback: PrintLanguage = defaultLanguage ?? (locale === 'ar' ? 'ar' : 'fr');

  async function open(lang: PrintLanguage) {
    const tab = window.open('', '_blank');
    setBusy(true);
    try {
      const blob = await api.get<Blob>(path ?? `/documents/${type}/${id}/pdf`, { ...params, lang });
      const url = URL.createObjectURL(blob);
      if (tab) tab.location.href = url;
      else window.location.assign(url);
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (error) {
      tab?.close();
      onError(error);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="inline-flex">
      <Button variant={variant} size={size} className="rounded-e-none" disabled={busy} aria-busy={busy} title={busy ? t('opening') : undefined} onClick={() => void open(fallback)}>
        <Printer className="size-4" />
        {label ?? tc('print')}
      </Button>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button variant={variant} size={size} className="rounded-s-none border-s-0 px-2" disabled={busy} aria-label={t('menu')}>
            <ChevronDown className="size-4" />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end">
          <DropdownMenuLabel>{t('menu')}</DropdownMenuLabel>
          <DropdownMenuSeparator />
          {LANGUAGES.filter((l) => !languages || languages.includes(l.value)).map((l) => (
            <DropdownMenuItem key={l.value} onSelect={() => void open(l.value)} className={l.value === fallback ? 'font-semibold' : undefined}>
              {t(l.label)}
            </DropdownMenuItem>
          ))}
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  );
}
