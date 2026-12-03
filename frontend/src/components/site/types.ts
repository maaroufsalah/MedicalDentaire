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

export type PublicBranding = { name: string; logoId?: string | null; faviconId?: string | null; color?: string | null };
export type PublicCompany = {
  legalName: string; ice?: string | null; rc?: string | null; identifiantFiscal?: string | null; address?: string | null; city?: string | null;
  phone?: string | null; email?: string | null; website?: string | null;
};

export type PublicSite = { published: boolean; sector: string; branding: PublicBranding; company: PublicCompany; content: ShowcaseContent | null };

export type ShowcaseSettings = {
  isPublished: boolean; sector: string; fromTemplate: boolean; content: ShowcaseContent; branding: PublicBranding; company: PublicCompany;
  sectors: string[]; icons: string[];
};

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
