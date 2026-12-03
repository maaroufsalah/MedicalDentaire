'use client';

import { type ColumnDef, flexRender, getCoreRowModel, useReactTable } from '@tanstack/react-table';
import { ArrowDown, ArrowUp, ChevronLeft, ChevronRight, ChevronsUpDown, Search } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import type { ListParams } from '@/hooks/use-list-params';
import type { Paged } from '@/lib/api-client';
import { cn } from '@/lib/utils';

/** Column meta: `sortKey` enables server sorting, `align: 'end'` for numbers. */
export type ColumnMeta = { sortKey?: string; align?: 'end' | 'center'; className?: string };

type Props<T> = {
  columns: ColumnDef<T, unknown>[];
  data?: Paged<T> | T[];
  loading?: boolean;
  params?: ListParams;
  onParams?: (patch: Partial<ListParams>) => void;
  toolbar?: React.ReactNode;
  searchable?: boolean;
  onRowClick?: (row: T) => void;
  rowClassName?: (row: T) => string | undefined;
  empty?: string;
  /** The list query failed: show an error row with a retry instead of "no data". */
  error?: boolean;
  onRetry?: () => void;
};

/**
 * Dense, server-driven table: paging, sorting and search are query parameters sent to the API.
 * Plain arrays are also accepted for small lists.
 */
export function DataTable<T>({ columns, data, loading, params, onParams, toolbar, searchable = true, onRowClick, rowClassName, empty, error, onRetry }: Props<T>) {
  const t = useTranslations('common');
  const rows = Array.isArray(data) ? data : (data?.items ?? []);
  const paged = data && !Array.isArray(data) ? data : null;
  const [q, setQ] = useState(params?.q ?? '');

  useEffect(() => {
    if (!onParams) return;
    const id = setTimeout(() => {
      if ((params?.q ?? '') !== q) onParams({ q });
    }, 300);
    return () => clearTimeout(id);
  }, [q, onParams, params?.q]);

  // eslint-disable-next-line react-hooks/incompatible-library
  const table = useReactTable({ data: rows, columns, getCoreRowModel: getCoreRowModel(), manualPagination: true, manualSorting: true });

  const toggleSort = (key: string) => {
    if (!onParams || !params) return;
    const dir = params.sortBy === key && params.sortDir !== 'desc' ? 'desc' : 'asc';
    onParams({ sortBy: key, sortDir: dir, page: params.page });
  };

  return (
    <div className="bg-card rounded-xl border">
      {(searchable && onParams) || toolbar ? (
        <div className="flex flex-wrap items-center gap-2 border-b p-3">
          {searchable && onParams && (
            <div className="relative w-full max-w-xs">
              <Search className="text-muted-foreground pointer-events-none absolute start-2.5 top-2.5 size-4" />
              <Input value={q} onChange={(e) => setQ(e.target.value)} placeholder={t('search')} className="h-9 ps-8" />
            </div>
          )}
          {toolbar}
        </div>
      ) : null}
      <div className="overflow-x-auto">
        <Table>
          <TableHeader>
            {table.getHeaderGroups().map((group) => (
              <TableRow key={group.id} className="bg-muted/50 hover:bg-muted/50">
                {group.headers.map((header) => {
                  const meta = header.column.columnDef.meta as ColumnMeta | undefined;
                  const sorted = meta?.sortKey && params?.sortBy === meta.sortKey ? params.sortDir ?? 'asc' : null;
                  return (
                    <TableHead key={header.id} className={cn('h-9 text-xs font-semibold whitespace-nowrap', meta?.align === 'end' && 'text-end', meta?.className)}>
                      {meta?.sortKey && onParams ? (
                        <button type="button" className="hover:text-foreground inline-flex items-center gap-1" onClick={() => toggleSort(meta.sortKey!)}>
                          {flexRender(header.column.columnDef.header, header.getContext())}
                          {sorted === 'asc' ? <ArrowUp className="size-3" /> : sorted === 'desc' ? <ArrowDown className="size-3" /> : <ChevronsUpDown className="size-3 opacity-40" />}
                        </button>
                      ) : (
                        flexRender(header.column.columnDef.header, header.getContext())
                      )}
                    </TableHead>
                  );
                })}
              </TableRow>
            ))}
          </TableHeader>
          <TableBody>
            {loading && rows.length === 0
              ? Array.from({ length: 5 }).map((_, i) => (
                  <TableRow key={i}>
                    {columns.map((_, j) => (
                      <TableCell key={j}><Skeleton className="h-4 w-full" /></TableCell>
                    ))}
                  </TableRow>
                ))
              : table.getRowModel().rows.map((row) => (
                  <TableRow
                    key={row.id}
                    className={cn(onRowClick && 'cursor-pointer', rowClassName?.(row.original))}
                    onClick={onRowClick ? () => onRowClick(row.original) : undefined}
                  >
                    {row.getVisibleCells().map((cell) => {
                      const meta = cell.column.columnDef.meta as ColumnMeta | undefined;
                      return (
                        <TableCell key={cell.id} className={cn('py-2 text-sm', meta?.align === 'end' && 'text-end tabular', meta?.className)}>
                          {flexRender(cell.column.columnDef.cell, cell.getContext())}
                        </TableCell>
                      );
                    })}
                  </TableRow>
                ))}
            {error && rows.length === 0 && (
              <TableRow>
                <TableCell colSpan={columns.length} className="h-24 text-center" role="alert">
                  <span className="text-destructive">{t('loadError')}</span>
                  {onRetry && <Button variant="link" size="sm" onClick={onRetry}>{t('retry')}</Button>}
                </TableCell>
              </TableRow>
            )}
            {!loading && !error && rows.length === 0 && (
              <TableRow>
                <TableCell colSpan={columns.length} className="text-muted-foreground h-24 text-center">{empty ?? t('noData')}</TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </div>
      {paged && params && onParams && (
        <div className="flex flex-wrap items-center justify-between gap-2 border-t px-3 py-2 text-sm">
          <span className="text-muted-foreground">{t('results', { count: paged.total })}</span>
          <div className="flex items-center gap-2">
            <span className="text-muted-foreground hidden sm:inline">{t('rowsPerPage')}</span>
            <Select value={String(params.pageSize)} onValueChange={(v) => onParams({ pageSize: Number(v) })}>
              <SelectTrigger size="sm" className="w-20"><SelectValue /></SelectTrigger>
              <SelectContent>
                {[10, 20, 50, 100].map((n) => <SelectItem key={n} value={String(n)}>{n}</SelectItem>)}
              </SelectContent>
            </Select>
            <span className="tabular">{t('pageOf', { page: paged.page, pages: Math.max(1, paged.totalPages) })}</span>
            <Button variant="outline" size="icon" className="size-8" disabled={paged.page <= 1} onClick={() => onParams({ page: paged.page - 1 })} aria-label={t('previous')}>
              <ChevronLeft className="size-4 rtl:-scale-x-100" />
            </Button>
            <Button variant="outline" size="icon" className="size-8" disabled={paged.page >= paged.totalPages} onClick={() => onParams({ page: paged.page + 1 })} aria-label={t('next')}>
              <ChevronRight className="size-4 rtl:-scale-x-100" />
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}
