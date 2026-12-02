import type { EditLine } from '@/components/documents/lines-editor';
import { api } from '@/lib/api-client';
import type { VariantInfo } from '@/lib/types';

/** Mirrors SalesDocumentDto (quotes, orders, invoices, credit notes). */
export type SalesDoc = {
  id: string; number: string; customerId: string; customerName: string; documentDate: string; status: string; notes: string | null;
  totalHt: number; totalTax: number; totalTtc: number; lines: (EditLine & { id: string; processed: number })[];
  validUntil: string | null; warehouseId: string | null; sourceId: string | null; sourceNumber: string | null; dueDate: string | null;
  paidAmount: number; creditedAmount: number; balance: number; reason: string | null; restock: boolean; channel: 'Direct' | 'Pos' | 'WooCommerce' | null;
};

/** Unit HT price for a customer (own price list → type → default, quantity breaks); base sale price without a customer. */
export async function customerPrice(customerId: string | null, v: VariantInfo, quantity: number) {
  if (!customerId) return v.salePrice;
  try {
    const p = await api.get<{ unitPriceHt: number }>('/sales/price', { customerId, variantId: v.variantId, quantity });
    return p.unitPriceHt;
  } catch {
    return v.salePrice;
  }
}
