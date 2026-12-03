/** Shape of GET /api/dashboard. A section is null when the user cannot view that module. */
export type Comparison = { current: number; previous: number };
export type Channel = 'Direct' | 'Pos' | 'WooCommerce';

export type SalesSection = {
  today: Comparison; month: Comparison; year: Comparison;
  channels: { channel: Channel; amount: number }[];
  daily: { date: string; amount: number }[];
  topProducts: { variantId: string; sku: string; name: string; quantity: number; revenue: number }[];
};

export type MarginLine = { revenue: number; cost: number; margin: number; rate: number | null };

export type StockSection = {
  outOfStock: number; lowStock: number;
  alerts: { variantId: string; sku: string; name: string; available: number; minStock: number; outOfStock: boolean }[];
  expiring30: number; expiring60: number; expiring90: number;
  expiring: { lotId: string; sku: string; name: string; lotNumber: string; expiryDate: string; daysLeft: number; onHand: number }[];
  stockValue: number | null;
};

export type BalanceSummary = { open: number; overdue: number; openCount: number; overdueCount: number };

export type DeliveriesSection = { today: number; deliveredToday: number; late: number; failed: number; codToRemit: number; codToRemitCount: number };

export type Dashboard = {
  today: string;
  sales: SalesSection | null;
  margin: { month: MarginLine; year: MarginLine } | null;
  stock: StockSection | null;
  finance: { receivables: BalanceSummary; payables: BalanceSummary } | null;
  purchasing: { pendingCount: number; pending: { id: string; number: string; supplierName: string; documentDate: string; expectedDate: string | null; status: string; totalTtc: number }[] } | null;
  deliveries?: DeliveriesSection | null;
  cash: { openSessions: { id: string; number: string; registerName: string; openedByName: string; openedAt: string; expectedAmount: number }[] } | null;
};
