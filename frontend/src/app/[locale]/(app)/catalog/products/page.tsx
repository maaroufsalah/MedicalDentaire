'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { Download, Plus, Upload } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useRef, useState } from 'react';
import { toast } from 'sonner';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { CameraScanner } from '@/components/scan/camera-scanner';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { useListParams } from '@/hooks/use-list-params';
import { Link, useRouter } from '@/i18n/navigation';
import { api, type ErrorParams, type Paged } from '@/lib/api-client';
import { useApiErrorHandler, useErrorText } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { beep } from '@/lib/scan/feedback';
import type { ScanResult } from '@/lib/scan/gs1';
import { useScanner } from '@/lib/scan/use-scanner';
import { useCan } from '@/lib/session';
import type { VariantInfo } from '@/lib/types';

type Row = { id: string; name: string; nameAr: string | null; sku: string | null; variantCount: number; categoryName: string | null; brandName: string | null;
  salePrice: number | null; taxRate: number; trackLots: boolean; trackExpiry: boolean; trackSerials: boolean; isActive: boolean };
type ImportResult = { created: number; updated: number; errors: { row: number; code: string; params: ErrorParams | null; message: string }[] };

export default function ProductsPage() {
  const t = useTranslations('products');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const errorText = useErrorText();
  const [params, setParams] = useListParams();
  const fileInput = useRef<HTMLInputElement>(null);
  const [report, setReport] = useState<ImportResult | null>(null);
  const { data, isLoading } = useQuery({ queryKey: ['/catalog/products', params], queryFn: () => api.get<Paged<Row>>('/catalog/products', params) });

  // Scanning a product opens its sheet directly (zero click).
  const onScan = async ({ code }: ScanResult) => {
    try {
      const hit = await api.get<VariantInfo>(`/catalog/lookup/${encodeURIComponent(code)}`);
      beep('ok');
      router.push(`/catalog/products/${hit.productId}`);
    } catch {
      beep('error');
      toast.error(t('unknownCode', { code }));
    }
  };
  useScanner(onScan);

  const importFile = async (file: File) => {
    const form = new FormData();
    form.append('file', file);
    try {
      const result = await api.post<ImportResult>('/catalog/products/import', form);
      setReport(result);
      await queryClient.invalidateQueries({ queryKey: ['/catalog/products'] });
    } catch (e) {
      onError(e);
    }
  };

  // IMPORT_TOO_LONG names the sheet column by key: show its translated label.
  const rowError = (e: ImportResult['errors'][number]) => {
    const field = e.params?.field;
    const params = typeof field === 'string' && t.has(`importColumns.${field}`) ? { ...e.params, field: t(`importColumns.${field}`) } : e.params;
    return errorText(e.code, params, e.message);
  };

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'name', header: tc('name'), meta: { sortKey: 'name' }, cell: ({ row }) => (
      <Link href={`/catalog/products/${row.original.id}`} className="hover:text-primary block">
        <div className="font-medium">{row.original.name}</div>
        <div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.sku}{row.original.variantCount > 1 && ` +${row.original.variantCount - 1}`}</div>
      </Link>
    ) },
    { accessorKey: 'categoryName', header: t('category'), meta: { sortKey: 'category' } },
    { accessorKey: 'brandName', header: t('brand') },
    { accessorKey: 'salePrice', header: t('salePrice'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.salePrice) },
    { id: 'tracking', header: t('tracking'), cell: ({ row }) => (
      <div className="flex gap-1">
        {row.original.trackLots && <StatusBadge tone="info">{t('lots')}</StatusBadge>}
        {row.original.trackExpiry && <StatusBadge tone="warning">{t('expiry')}</StatusBadge>}
        {row.original.trackSerials && <StatusBadge tone="neutral">{t('serials')}</StatusBadge>}
      </div>
    ) },
    { accessorKey: 'isActive', header: tc('status'), cell: ({ row }) => <StatusBadge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? tc('active') : tc('inactive')}</StatusBadge> },
  ];

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} actions={
        <>
          <Button variant="outline" size="sm" onClick={() => api.download('/catalog/products/export', 'produits.xlsx')}><Download className="size-4" />{tc('export')}</Button>
          {can('Catalog.Import') && (
            <>
              <input ref={fileInput} type="file" accept=".xlsx" hidden onChange={(e) => { const f = e.target.files?.[0]; if (f) void importFile(f); e.target.value = ''; }} />
              <Button variant="outline" size="sm" onClick={() => fileInput.current?.click()}><Upload className="size-4" />{tc('import')}</Button>
            </>
          )}
          {can('Catalog.Manage') && <Button size="sm" asChild><Link href="/catalog/products/new"><Plus className="size-4" />{t('new')}</Link></Button>}
        </>
      } />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={
          <div className="flex flex-wrap items-center gap-2">
            <div className="w-56">
              <RemoteSelect endpoint="/catalog/categories" value={(params.categoryId as string) ?? null} placeholder={t('allCategories')}
                toLabel={(r) => String(r.name)} onChange={(id) => setParams({ categoryId: id ?? undefined })} />
            </div>
            <CameraScanner onScan={onScan} />
            <span className="text-muted-foreground hidden text-xs md:inline">{t('scanHint')}</span>
          </div>
        } />
      <Dialog open={!!report} onOpenChange={(o) => !o && setReport(null)}>
        <DialogContent>
          <DialogHeader><DialogTitle>{t('importReport')}</DialogTitle></DialogHeader>
          {report && (
            <div className="flex flex-col gap-3 text-sm">
              <div className="flex gap-2">
                <StatusBadge tone="success">{t('created', { count: report.created })}</StatusBadge>
                <StatusBadge tone="info">{t('updated', { count: report.updated })}</StatusBadge>
                {report.errors.length > 0 && <StatusBadge tone="danger">{t('errorsCount', { count: report.errors.length })}</StatusBadge>}
              </div>
              {report.errors.length > 0 && (
                <ul className="max-h-64 overflow-y-auto rounded-md border p-2">
                  {report.errors.map((e) => <li key={e.row + e.message} className="py-0.5"><span className="font-mono">{t('row', { row: e.row })}</span> — {rowError(e)}</li>)}
                </ul>
              )}
            </div>
          )}
        </DialogContent>
      </Dialog>
    </>
  );
}
