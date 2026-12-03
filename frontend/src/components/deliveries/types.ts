import type { Tone } from '@/components/data/status-badge';

/** Shapes of /api/deliveries/* (enums are serialised as strings). */
export const SHIPMENT_STATUSES = ['ToPrepare', 'Ready', 'InTransit', 'Delivered', 'Failed', 'Returned', 'Cancelled'] as const;
export type ShipmentStatus = (typeof SHIPMENT_STATUSES)[number];
export const DELIVERY_MODES = ['Driver', 'Carrier'] as const;
export type DeliveryMode = (typeof DELIVERY_MODES)[number];
export const TIME_SLOTS = ['AllDay', 'Morning', 'Afternoon', 'Evening'] as const;
export type TimeSlot = (typeof TIME_SLOTS)[number];
export const REMITTANCE_STATUSES = ['Draft', 'Validated', 'Cancelled'] as const;
export type RemittanceStatus = (typeof REMITTANCE_STATUSES)[number];

export const shipmentTone: Record<ShipmentStatus, Tone> = {
  ToPrepare: 'neutral', Ready: 'info', InTransit: 'warning', Delivered: 'success', Failed: 'danger', Returned: 'neutral', Cancelled: 'danger',
};

export const remittanceTone: Record<RemittanceStatus, Tone> = { Draft: 'neutral', Validated: 'success', Cancelled: 'danger' };

export type Option = { id: string; label: string; code?: string | null };

export type ShipmentRow = {
  id: string; number: string; scheduledDate: string; timeSlot: TimeSlot; routeOrder: number; customerId: string; customerName: string; city: string;
  mode: DeliveryMode; driverName: string | null; carrierName: string | null; status: ShipmentStatus; parcels: number; codAmount: number;
  collectedAmount: number | null; late: boolean; codPending: boolean; deliveryNoteNumbers: string;
};

export type ShipmentNote = { id: string; number: string; deliveryDate: string; status: string; orderNumber: string; invoiced: boolean };
export type ShipmentInvoice = { id: string; number: string; status: string; totalTtc: number; balance: number };
export type ShipmentHistory = { status: ShipmentStatus; at: string; userName: string | null; note: string | null };

export type Shipment = {
  id: string; number: string; customerId: string; customerName: string; status: ShipmentStatus; mode: DeliveryMode; driverId: string | null; driverName: string | null;
  carrierId: string | null; carrierName: string | null; trackingNumber: string | null; trackingUrl: string | null; addressLine1: string; addressLine2: string | null;
  city: string; postalCode: string | null; contactName: string | null; contactPhone: string | null; scheduledDate: string; timeSlot: TimeSlot; routeOrder: number;
  parcels: number; weightKg: number | null; deliveryFee: number; feeBillable: boolean; feeInvoiceId: string | null; feeInvoiceNumber: string | null; codAmount: number;
  suggestedCodAmount: number; collectedAmount: number | null; collectedMethod: string | null; collectedReference: string | null; receiverName: string | null;
  signatureFileId: string | null; photoFileId: string | null; deliveredAt: string | null; failureReason: string | null; codRemittanceId: string | null;
  codRemittanceNumber: string | null; codRemittanceStatus: RemittanceStatus | null; notes: string | null; late: boolean; nextStatuses: ShipmentStatus[];
  deliveryNotes: ShipmentNote[]; invoices: ShipmentInvoice[]; history: ShipmentHistory[];
};

export type ShipmentPrefill = {
  customerId: string; customerName: string; addressLine1: string; addressLine2: string | null; city: string; postalCode: string | null; contactName: string | null;
  contactPhone: string | null; suggestedCodAmount: number; deliveryNotes: ShipmentNote[];
};

export type ShippableNote = { id: string; number: string; deliveryDate: string; customerId: string; customerName: string; orderNumber: string; invoiced: boolean };

/** Body of POST /shipments (inside `shipment`) and PUT /shipments/{id}. */
export type ShipmentInput = {
  mode: DeliveryMode; driverId: string | null; carrierId: string | null; trackingNumber: string | null; addressLine1: string; addressLine2: string | null; city: string;
  postalCode: string | null; contactName: string | null; contactPhone: string | null; scheduledDate: string; timeSlot: TimeSlot; parcels: number; weightKg: number | null;
  deliveryFee: number; feeBillable: boolean; codAmount: number | null; notes: string | null;
};

export type DriverStop = {
  id: string; number: string; routeOrder: number; status: ShipmentStatus; timeSlot: TimeSlot; scheduledDate: string; customerName: string; addressLine1: string;
  addressLine2: string | null; city: string; contactName: string | null; contactPhone: string | null; parcels: number; codAmount: number; collectedAmount: number | null;
  collectedMethod: string | null; notes: string | null; deliveryNoteNumbers: string;
};
export type DriverRoute = { date: string; stops: DriverStop[]; parcels: number; codTotal: number; collectedTotal: number };

export type Carrier = {
  id: string; name: string; phone: string | null; trackingUrlTemplate: string | null; defaultFee: number; codCommissionPercent: number; codCommissionFixed: number;
  codCommissionMin: number; adapterKey: string; isActive: boolean;
};

export type DeliverySettings = { feeVariantId: string | null; feeVariantSku: string | null; feeVariantName: string | null };

export type RemittanceRow = {
  id: string; number: string; documentDate: string; mode: DeliveryMode; driverName: string | null; carrierName: string | null; status: RemittanceStatus; shipments: number;
  expectedTotal: number; feesTotal: number; remittedTotal: number; differenceTotal: number;
};

export type RemittanceLine = {
  id: string; shipmentId: string; shipmentNumber: string; scheduledDate: string; customerId: string; customerName: string; method: string | null; collectedReference: string | null;
  expected: number; carrierFee: number; remitted: number; difference: number; differenceReason: string | null; paymentId: string | null; paymentNumber: string | null;
};

export type Remittance = {
  id: string; number: string; documentDate: string; mode: DeliveryMode; driverId: string | null; driverName: string | null; carrierId: string | null; carrierName: string | null;
  status: RemittanceStatus; cashSessionId: string | null; cashSessionNumber: string | null; reference: string | null; notes: string | null; expectedTotal: number;
  feesTotal: number; remittedTotal: number; differenceTotal: number; validatedAt: string | null; lines: RemittanceLine[];
};

export type PendingRemittance = { mode: DeliveryMode; driverId: string | null; carrierId: string | null; name: string; shipments: number; collected: number };
