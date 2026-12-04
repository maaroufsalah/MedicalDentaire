import type { EditLine } from '@/components/documents/lines-editor';
import type { VariantInfo } from '@/lib/types';

/** API contracts of the store POS (mirror the backend DTOs of /cash/pos and /settings/pos). */
export type PayMethod = 'Cash' | 'Card' | 'Cheque' | 'Transfer';
export const ALL_METHODS: PayMethod[] = ['Cash', 'Card', 'Cheque', 'Transfer'];
export type TicketWidth = 'Mm80' | 'Mm58';
export type DocKind = 'Ticket' | 'Invoice';
export type RefundMode = 'Cash' | 'Card' | 'CustomerCredit';

export type PosSettings = {
  paymentMethods: PayMethod[]; quickAmounts: number[]; categoryIds: string[]; autoPrint: boolean; ticketWidth: TicketWidth; ticketFooter: string | null;
};

export type PosCategory = { id: string; name: string; nameAr: string | null };

export type PosTile = {
  productId: string; name: string; nameAr: string | null; categoryId: string; imageFileId: string | null; salePriceHt: number; taxRate: number;
  variantCount: number; trackSerials: boolean; available: number; variantId: string | null;
};

export type PosVariant = { variant: VariantInfo; attributes: Record<string, string>; label: string | null; isActive: boolean; available: number };

export type CartLine = EditLine & { variant: VariantInfo; serials?: string[] };

export type PosCustomer = { id: string; name: string; code: string; ice: string | null };

export type PosReceipt = {
  invoiceId: string; invoiceNumber: string; salesOrderId: string; totalTtc: number; paid: number; change: number; stampDuty: number; kind: DocKind;
};

export type HeldTicket = { id: string; at: string; customer: PosCustomer | null; lines: CartLine[] };

export type TicketRow = {
  id: string; number: string; kind: DocKind; ticketNumber: string | null; at: string; customerId: string; customerName: string; isWalkIn: boolean;
  totalTtc: number; creditedAmount: number; status: string; cashierName: string | null;
};

export type TicketLine = {
  id: string; variantId: string; sku: string; description: string; quantity: number; creditedQuantity: number; unitPriceHt: number; discountPercent: number;
  taxRate: number; totalHt: number; totalTtc: number; lotNumber: string | null; serials: string[];
};

export type TicketDetail = {
  id: string; number: string; kind: DocKind; ticketNumber: string | null; at: string; customerId: string; customerName: string; customerIce: string | null;
  isWalkIn: boolean; totalHt: number; totalTax: number; totalTtc: number; paidAmount: number; creditedAmount: number; status: string;
  cashierName: string | null; registerName: string | null; lines: TicketLine[];
  payments: { method: PayMethod; direction: 'In' | 'Out'; amount: number; stampDuty: number; at: string }[];
  returns: { id: string; number: string; date: string; totalTtc: number; refunded: number; available: number }[];
};

export type ReturnReceipt = {
  creditNoteId: string; creditNoteNumber: string; totalTtc: number; appliedToBalance: number; refunded: number; customerCredit: number; refund: RefundMode;
};

export const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;
export const parseAmount = (v: string) => Number(v.replace(',', '.')) || 0;
export const priceTtc = (ht: number, rate: number) => round2(ht * (1 + rate / 100));
