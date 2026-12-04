'use client';

import { FileSpreadsheet, Loader2 } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { cn } from '@/lib/utils';

/**
 * Excel export of a journal exactly as it reads on screen: the rows are rendered here (reader's language), then written
 * as a workbook by the server's shared Excel writer.
 */
export function RenderedExportButton({ label, path, title, fileName, headers, rows }: {
  label: string; path: string; title: string; fileName: string; headers: string[]; rows: () => Promise<(string | null)[][]>;
}) {
  const onError = useApiErrorHandler();
  const [busy, setBusy] = useState(false);
  const run = async () => {
    setBusy(true);
    try {
      const body = { title, fileName, headers, rows: await rows() };
      await api.downloadPost(path, body, `${fileName}.xlsx`);
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };
  const Icon = busy ? Loader2 : FileSpreadsheet;
  return (
    <Button size="sm" variant="outline" disabled={busy} onClick={() => void run()}>
      <Icon className={cn('size-4', busy && 'animate-spin')} />{label}
    </Button>
  );
}
