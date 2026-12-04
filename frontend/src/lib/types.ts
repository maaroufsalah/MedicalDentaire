/** API contracts shared by several screens (mirror the backend DTOs). */
export type VariantInfo = {
  variantId: string; productId: string; sku: string; name: string; barcode: string | null; unitName: string | null;
  purchasePrice: number; salePrice: number; averageCost: number; taxRate: number; trackLots: boolean; trackExpiry: boolean; trackSerials: boolean;
};

export type BarcodeDto = { id?: string | null; code: string; symbology: string; source: 'Supplier' | 'Internal'; isPrimary: boolean };

export type VariantDto = {
  id?: string | null; sku: string; name: string | null; attributes: Record<string, string> | null; purchasePrice: number; salePrice: number;
  averageCost: number; minStock: number; maxStock: number; isActive: boolean; barcodes: BarcodeDto[];
};

export type ProductDto = {
  id?: string | null; name: string; nameAr: string | null; description: string | null; categoryId: string; categoryName?: string | null;
  brandId: string | null; brandName?: string | null; unitId: string; unitName?: string | null; taxRateId: string; taxRate: number;
  manufacturer: string | null; manufacturerRef: string | null; deviceClass: 'I' | 'IIa' | 'IIb' | 'III' | null; registrationNumber: string | null;
  trackLots: boolean; trackExpiry: boolean; trackSerials: boolean; isActive: boolean; variants: VariantDto[];
  /** Public homepage: featured in « Nos produits »; photo shown there and at the POS. */
  isFeaturedOnSite?: boolean; imageFileId?: string | null;
};

export type Named = { id: string; name: string; code?: string | null };
