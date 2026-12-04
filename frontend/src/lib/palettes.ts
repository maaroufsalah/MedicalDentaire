/**
 * Colour palettes of the ERP (Apparence). The colours live in src/app/palettes.css as `[data-palette]` token blocks;
 * this list only carries the ids, in the order of the panel. The API knows the same ids (Palettes.Ids).
 */
export const PALETTES = ['medical', 'blue', 'orange', 'navy', 'turquoise', 'violet', 'slate', 'graphite'] as const;
export type PaletteId = (typeof PALETTES)[number];

/** Product default: the historical green tokens. */
export const DEFAULT_PALETTE: PaletteId = 'medical';

export const PALETTE_COOKIE = 'md_palette';

/** Server and client: a known id, or the default for anything else. */
export const toPalette = (value: string | null | undefined): PaletteId =>
  (PALETTES as readonly string[]).includes(value ?? '') ? (value as PaletteId) : DEFAULT_PALETTE;

/** Stores the palette for the server render of the next visit (one year, whole site). Client side only. */
export function setPaletteCookie(palette: PaletteId) {
  const secure = window.location.protocol === 'https:' ? '; Secure' : '';
  document.cookie = `${PALETTE_COOKIE}=${palette}; Path=/; Max-Age=${60 * 60 * 24 * 365}; SameSite=Lax${secure}`;
}

/** Palette shown right now (attribute rendered by the server, then changed by the panel). */
export const currentPalette = (): PaletteId => toPalette(document.documentElement.dataset.palette);

/** Shows a palette on the whole page at once: tokens are CSS variables, nothing re-renders. */
export function showPalette(palette: PaletteId) {
  document.documentElement.dataset.palette = palette;
}
