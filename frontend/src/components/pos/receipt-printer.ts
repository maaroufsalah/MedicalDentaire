'use client';

import { api } from '@/lib/api-client';

/** What a receipt printer is asked to print: a counter ticket or invoice, in the ticket's language. */
export type ReceiptJob = {
  documentId: string;
  language: 'fr' | 'ar';
  /** Cash handed over (not stored once the sale is recorded): prints the change on the first copy. */
  tendered?: number;
};

/**
 * Prints counter receipts. The browser implementation prints the server-rendered 80 / 58 mm PDF; a direct
 * thermal printer (ESC/POS over USB, network or a local bridge) can implement the same contract later
 * without touching the POS screens.
 */
export interface ReceiptPrinter {
  readonly kind: string;
  print(job: ReceiptJob): Promise<void>;
}

/**
 * Loads the ticket PDF into a hidden frame and opens the browser print dialog on it (the till's default
 * printer is usually the thermal one). Falls back to a new tab when the frame cannot print.
 */
export class BrowserReceiptPrinter implements ReceiptPrinter {
  readonly kind = 'browser';

  async print(job: ReceiptJob): Promise<void> {
    const params: Record<string, string | number> = { lang: job.language };
    if (job.tendered && job.tendered > 0) params.tendered = job.tendered;
    const blob = await api.get<Blob>(`/documents/pos-ticket/${job.documentId}/pdf`, params);
    const url = URL.createObjectURL(blob);
    const frame = document.createElement('iframe');
    frame.setAttribute('aria-hidden', 'true');
    frame.tabIndex = -1;
    frame.style.position = 'fixed';
    frame.style.width = '0';
    frame.style.height = '0';
    frame.style.border = '0';
    frame.style.visibility = 'hidden';
    const cleanup = () => {
      frame.remove();
      URL.revokeObjectURL(url);
    };
    await new Promise<void>((resolve) => {
      frame.onload = () => {
        try {
          frame.contentWindow?.focus();
          frame.contentWindow?.print();
        } catch {
          window.open(url, '_blank');
        }
        resolve();
      };
      frame.src = url;
      document.body.appendChild(frame);
    });
    // The print dialog reads the frame asynchronously: keep it a while before removing it.
    setTimeout(cleanup, 60_000);
  }
}

let current: ReceiptPrinter | null = null;

/** The till's printer (browser printing for now). */
export function receiptPrinter(): ReceiptPrinter {
  current ??= new BrowserReceiptPrinter();
  return current;
}
