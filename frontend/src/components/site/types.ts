/** Shape of the public site returned by the API (see the backend's ShowcaseContent). */

export type Localized = { fr: string; ar: string };
export type SectionKey = 'hero' | 'products' | 'services' | 'why' | 'brands' | 'about' | 'contact';
export type SectionState = { key: SectionKey; enabled: boolean };
export type IntroBlock = { title: Localized; text: Localized };
export type CardItem = { title: Localized; text: Localized; imageId?: string | null; icon?: string | null };
export type FigureItem = { value: string; label: Localized };
export type BrandItem = { name: string; logoId?: string | null; url?: string | null };
export type SocialLinks = { facebook?: string | null; instagram?: string | null; linkedin?: string | null; youtube?: string | null; tiktok?: string | null; x?: string | null };

export type ShowcaseContent = {
  sections: SectionState[];
  hero: { title: Localized; text: Localized; primaryCta: Localized; secondaryCta: Localized; imageId?: string | null };
  products: IntroBlock;
  categories: CardItem[];
  shopUrl?: string | null;
  services: IntroBlock;
  serviceItems: CardItem[];
  why: IntroBlock;
  figures: FigureItem[];
  brands: IntroBlock;
  brandItems: BrandItem[];
  about: { title: Localized; text: Localized; imageId?: string | null };
  contact: {
    title: Localized; text: Localized; address: Localized; phone?: string | null; whatsapp?: string | null; email?: string | null;
    hours: Localized; mapsUrl?: string | null; social: SocialLinks;
  };
  seo: { title: Localized; description: Localized; imageId?: string | null };
};

/**
 * File of each logo use with fallbacks already applied by the API: vertical, dark and monochrome fall back to the
 * main logo; favicon and app icons to the symbol. A null primary means « tenant name as text », a null symbol « first letter ».
 */
export type BrandLogos = {
  primary?: string | null; vertical?: string | null; dark?: string | null; symbol?: string | null; monochrome?: string | null;
  monochromeIsFallback?: boolean; favicon?: string | null; appIcon180?: string | null; appIcon512?: string | null;
};
export type BrandSlot = 'primary' | 'vertical' | 'dark' | 'symbol' | 'monochrome' | 'favicon' | 'app-icon-180' | 'app-icon-512';
export type PublicBranding = { name: string; logoId?: string | null; faviconId?: string | null; color?: string | null; logos?: BrandLogos | null };
export type PublicCompany = {
  legalName: string; ice?: string | null; rc?: string | null; identifiantFiscal?: string | null; address?: string | null; city?: string | null;
  phone?: string | null; email?: string | null; website?: string | null;
};

/** « Nos produits » from the real catalogue: categories marked « Visible sur le site » and featured products. */
export type PublicCategory = { id: string; name: string; nameAr?: string | null; description?: string | null; descriptionAr?: string | null; imageId?: string | null };
export type PublicProduct = { id: string; name: string; nameAr?: string | null; imageId?: string | null; categoryName?: string | null; priceHt?: number | null; priceTtc?: number | null };
export type PublicCatalog = { categories: PublicCategory[]; featured: PublicProduct[]; showPrices: boolean };
export type PublicService = { id: string; title: string; titleAr?: string | null; description?: string | null; descriptionAr?: string | null; icon?: string | null };
export type ShowcaseService = {
  id: string | null; title: string; titleAr?: string | null; description?: string | null; descriptionAr?: string | null; icon?: string | null; sortOrder: number; isVisible: boolean;
};
export type CategorySite = {
  id: string; name: string; nameAr?: string | null; isVisibleOnSite: boolean; siteDescription?: string | null; siteDescriptionAr?: string | null; imageFileId?: string | null; siteOrder: number;
};

export type PublicSite = {
  published: boolean; sector: string; branding: PublicBranding; company: PublicCompany; content: ShowcaseContent | null;
  catalog?: PublicCatalog | null; services?: PublicService[] | null;
};

export type ShowcaseSettings = {
  isPublished: boolean; sector: string; fromTemplate: boolean; content: ShowcaseContent; branding: PublicBranding; company: PublicCompany;
  sectors: string[]; icons: string[]; showPrices: boolean; showLegalMentions: boolean; services: ShowcaseService[]; servicesFromTemplate: boolean;
};

/** Value in the user's language: Arabic for Arabic pages (falls back to French), French otherwise. */
export function pickPair(fr: string | null | undefined, ar: string | null | undefined, locale: string): string {
  return (locale === 'ar' ? ar || fr : fr || ar) ?? '';
}

export const SECTORS = ['medical-dental', 'parapharmacy', 'cosmetics', 'food', 'clothing', 'footwear', 'sport', 'services', 'generic'] as const;

export const SECTION_KEYS: SectionKey[] = ['hero', 'products', 'services', 'why', 'brands', 'about', 'contact'];

/** Anchor of each section in the page (stable, language-independent). */
export const SECTION_ANCHORS: Record<SectionKey, string> = {
  hero: 'top', products: 'products', services: 'services', why: 'why', brands: 'brands', about: 'about', contact: 'contact',
};

/** French text for French and English pages, Arabic for Arabic; an empty Arabic text falls back to French. */
export function pick(text: Localized | undefined | null, locale: string): string {
  if (!text) return '';
  return locale === 'ar' ? text.ar || text.fr : text.fr || text.ar;
}

export const publicFileUrl = (id: string) => `/api/public/files/${id}`;

/** Unsaved draft handed from « Site vitrine » to the preview tab (same browser, never sent anywhere). */
export const PREVIEW_KEY = 'showcase-preview';
