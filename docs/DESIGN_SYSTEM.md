# Design system

Short reference for the MedicalDentaire UI. Tokens live in `frontend/src/app/globals.css` (Tailwind v4 `@theme inline` + CSS variables). **No hard-coded colour in any component**: only token utilities (`bg-primary`, `text-muted-foreground`, `border-border`, `bg-danger-subtle`, …).

## 1. Principles

- Clean, reassuring, "medical green" identity; dense but readable data screens.
- Dark mode is a **separately designed palette**, not an inversion. No pure black, surfaces stepped by lightness, borders instead of shadows.
- WCAG AA everywhere (4.5:1 body text, 3:1 large text / UI parts). Contrast values below were computed, not guessed.
- RTL is a first-class layout, not a mirror patch.
- Warehouse screens (receipt, inventory, transfer) are touch-first: 44px min targets, big scan field, sound + colour feedback.

## 2. Colour tokens

Values are stored as OKLCH in CSS; hex is given for reference.

### Light (`:root`)

| Token | Hex | OKLCH | Use |
|---|---|---|---|
| `--background` | `#F7FAF9` | `oklch(98.3% 0.003 174.5)` | Page background |
| `--card` / `--popover` | `#FFFFFF` | `oklch(100% 0 0)` | Cards, dialogs, menus |
| `--foreground` | `#10201B` | `oklch(22.7% 0.024 172.2)` | Body text (16.1:1) |
| `--muted` | `#EEF3F1` | `oklch(96.0% 0.006 170.4)` | Table header, zebra, disabled |
| `--muted-foreground` | `#5B6F68` | `oklch(52.3% 0.026 172.0)` | Secondary text (5.1:1) |
| `--border` / `--input` | `#DCE6E2` | `oklch(91.6% 0.012 170.2)` | Borders, inputs |
| `--primary` | `#0E8F6E` | `oklch(57.9% 0.113 168.8)` | Brand: accents, icons, focus ring, charts, large text |
| `--primary-strong` | `#0B7A5E` | `oklch(51.6% 0.101 169.2)` | Solid buttons / active nav (white text 5.3:1), links |
| `--primary-strong-hover` | `#0A6B52` | — | Hover of solid buttons (6.5:1) |
| `--primary-subtle` | `#E7F6F0` | `oklch(96.0% 0.018 170.1)` | Selected row, active nav background |
| `--primary-foreground` | `#FFFFFF` | — | Text on `primary-strong` |
| `--ring` | = `--primary` | | Focus ring |

> **Implementation (D22):** in CSS, `--primary` holds the AA-safe `#0B7A5E` (shadcn buttons use it) and `--brand` holds `#0E8F6E` for accents, focus ring and charts.
>
> **Decision (AA):** white text on `#0E8F6E` gives 4.06:1, below AA for 14px text. The brand colour stays `#0E8F6E` everywhere it carries no small text; filled buttons and text links use the imposed hover shade `#0B7A5E` (5.3:1), and hover darkens to `#0A6B52`. Visually the brand still reads as `#0E8F6E`.

### Dark (`.dark`)

| Token | Hex | OKLCH | Use |
|---|---|---|---|
| `--background` | `#0C1412` | `oklch(18.2% 0.013 177.7)` | Page (level 0) |
| `--card` | `#121C19` | `oklch(21.6% 0.016 174.3)` | Cards, sidebar (level 1) |
| `--popover` | `#18241F` | `oklch(24.7% 0.019 167.2)` | Popovers, dialogs, menus (level 2) |
| `--muted` | `#1A2622` | `oklch(25.6% 0.018 172.3)` | Table header, hover rows |
| `--border` / `--input` | `#24342E` | `oklch(30.9% 0.024 169.6)` | Borders replace shadows |
| `--foreground` | `#E5EEEA` | `oklch(94.1% 0.011 167.8)` | Text (15.8:1) |
| `--muted-foreground` | `#9AB0A8` | `oklch(73.8% 0.027 171.7)` | Secondary text (7.6:1 on card) |
| `--primary` / `--primary-strong` | `#34C79A` | `oklch(74.3% 0.138 167.5)` | Brand, buttons |
| `--primary-strong-hover` | `#4FD6AB` | `oklch(79.1% 0.133 168.3)` | Hover |
| `--primary-subtle` | `#123128` | `oklch(28.6% 0.041 171.8)` | Selected / active |
| `--primary-foreground` | `#06120E` | `oklch(16.9% 0.020 171.3)` | Text on primary (8.9:1) — dark text, never white |

### Semantic colours

Each has `--x` (text / icon / solid), `--x-subtle` (badge or alert background) and `--x-foreground` (text on solid).

| Name | Light `x` / `x-subtle` | Ratio | Dark `x` / `x-subtle` | Ratio |
|---|---|---|---|---|
| success | `#166534` / `#E8F5EC` | 6.4 | `#4ADE80` / `#11291A` | 8.9 |
| warning | `#B45309` / `#FDF3E2` | 4.6 | `#FBBF24` / `#2E2410` | 9.1 |
| danger | `#C62828` / `#FDECEC` | 4.9 | `#F87171` / `#331616` | 6.0 |
| info | `#1D6FB8` / `#E8F1FA` | 4.6 | `#60A5FA` / `#122236` | 6.3 |

### Business status mapping

Statuses never invent colours; they map to semantic tokens through one `StatusBadge` component and a single map per document type.

| Meaning | Token | Examples |
|---|---|---|
| Draft / neutral | `muted` | Brouillon, Devis |
| In progress | `info` | Confirmée, En préparation, Partiellement reçue |
| Done / OK | `success` | Reçue, Livrée, Payée, Synchro OK |
| Attention | `warning` | Écart réception, J-90/J-30 péremption, Stock bas, Retry |
| Blocking | `danger` | Rupture, Lot périmé, Annulée, Erreur synchro |

### Charts (Recharts)

`--chart-1..6` defined per theme (1 = primary green, then blue, amber, violet, teal, rose), tuned for 3:1 against the card background in each theme. Grid lines use `--border`, axis text `--muted-foreground`, tooltips use `popover` tokens. Charts read colours through CSS variables so they switch with the theme without re-render logic.

### PDF preview

PDFs are always rendered light (print). In dark mode the preview sits on a `--muted` frame with a border, never inverted.

## 3. Elevation and radius

- Light: `shadow-xs` on cards, `shadow-md` on popovers/dialogs.
- Dark: **no shadows**; the level is shown by surface lightness (background → card → popover) and a 1px `--border`.
- `--radius: 0.5rem` (inputs, buttons), cards `rounded-xl`, badges `rounded-md`.

## 4. Typography

- Latin: **IBM Plex Sans** (400/500/600/700). Arabic: **IBM Plex Sans Arabic** (same weights) — same family, coherent metrics in both scripts. Loaded with `next/font/google`, exposed as `--font-sans`; the Arabic face comes first in the stack when `lang="ar"`.
- Monospace (SKU, barcodes, lot numbers): **IBM Plex Mono**, `tabular-nums`.
- Scale: 12 (table meta) / 13 (dense tables) / 14 (body, default) / 16 / 18 / 20 / 24 / 30 (KPI values).
- Arabic gets `line-height` +0.1 and never `uppercase` / letter-spacing.
- Numbers are always Western digits (0-9) in every locale: `Intl.NumberFormat(locale, { numberingSystem: 'latn' })`, same for dates. Amounts: `1 234,50 MAD` (fr), `1,234.50 MAD` (en), `1,234.50 د.م.` (ar, latn digits).

## 5. RTL rules

- `<html lang dir>` set server-side from the `[locale]` segment (`ar` → `rtl`).
- **Logical properties only**: `ms-/me-/ps-/pe-/start-/end-/text-start/text-end/border-s/border-e/rounded-s/rounded-e`. Physical `ml-/mr-/pl-/pr-/left-/right-/text-left/text-right` are forbidden (lint rule in CI via a grep check).
- Directional icons (chevrons, arrows, "back", sidebar collapse) get `rtl:-scale-x-100`. Non-directional icons (search, check, barcode) are never flipped.
- Sidebar on the right in RTL (logical `start` placement does it). Toasts anchor `bottom-end`. Sheets open from `end`.
- Tables: column order follows reading direction; numeric columns align `text-end`; SKU/barcode/lot cells are `dir="ltr"` islands.
- Inputs that hold codes (SKU, barcode, ICE, phone, email, IBAN) are `dir="ltr"` even in Arabic.
- Mixed-direction text (product names in Latin inside Arabic UI) uses `<bdi>`.
- Every new screen is checked in `ar` before its PR (Playwright has an `ar` project).

## 6. Layout

- **App shell**: collapsible sidebar (expanded 256px / collapsed 64px icons + tooltips, state remembered), topbar with global search (`Ctrl/⌘+K`: product by name, SKU or barcode, documents by number, partners), language switcher, theme switcher (light / dark / system), user menu.
- **Page**: breadcrumb + title + primary action on the `end` side; filters bar; content.
- **KPI cards**: label (muted), value (30px semibold, tabular), delta badge (success/danger subtle), optional sparkline.
- **Data tables** (TanStack Table): server-side pagination/sort/filter, sticky header, 40px rows (dense) / 48px (comfortable), column visibility, row selection, empty and loading skeleton states.
- **Forms** (RHF + Zod): labels on top, errors under the field in `danger`, sections in cards, sticky footer with actions on mobile.
- Breakpoints: mobile < 768 (sidebar becomes a sheet), tablet 768–1279 (sidebar collapsed by default), desktop ≥ 1280.

## 7. Scan feedback

- Scan field: large, always focused on scan-driven screens, barcode icon at `start`.
- **OK**: short high beep (880 Hz, 80 ms), row flashes `success-subtle` 600 ms, quantity increments.
- **Error** (unknown code, over-receipt, expired lot): low double beep (220 Hz), field shakes, `danger` toast with the reason, haptic `navigator.vibrate(200)` on mobile.
- Sounds generated with the Web Audio API (no audio files), mutable in user preferences.

## 8. Theme switching

`next-themes` with `attribute="class"`, `defaultTheme="system"`, choices light / dark / system stored locally and in the user profile (server) so they follow the user across devices. `disableTransitionOnChange` to avoid colour flashes.

## 9. Colour palettes (Apparence)

Eight palettes, each designed in light **and** dark, on top of the tokens above. They live in `frontend/src/app/palettes.css`; ids are shared with the API (`Palettes.Ids`).

| Id | Label (FR) | Light primary | Sidebar in light mode | Notes |
|---|---|---|---|---|
| `medical` | Vert médical | `oklch(51.6% 0.101 169.2)` | white | **Default**, restates the base tokens byte for byte |
| `blue` | Bleu | `oklch(50% 0.15 256)` | white | chart-2 becomes the medical green |
| `orange` | Orange | `oklch(55% 0.18 38)` (brand `oklch(65% 0.19 38)`) | charcoal, active item = primary | warm neutrals |
| `navy` | Bleu nuit | `oklch(38% 0.08 257)` | deep navy, active item = brand | |
| `turquoise` | Turquoise | `oklch(50% 0.09 195)` (brand `oklch(62% 0.11 192)`) | deep teal | |
| `violet` | Violet | `oklch(49% 0.2 290)` | aubergine, active item = primary | |
| `slate` | Ardoise | `oklch(42% 0.045 257)` | white | blue-grey neutrals |
| `graphite` | Graphite | `oklch(29% 0 0)` | white | achromatic |

Rules:
- A palette overrides **only colour tokens**: neutrals (re-tinted to the palette hue), `brand`, `primary*`, `accent*`, `ring`, `overlay`, the `sidebar*` tokens and `chart-1..6`. Semantic colours (success, warning, destructive, info) never change, so statuses mean the same thing everywhere.
- Sidebar tokens: `--sidebar`, `--sidebar-foreground`, `--sidebar-border`, `--sidebar-muted-foreground` (section labels), `--sidebar-accent` (hover), `--sidebar-active` / `--sidebar-active-foreground` (current item). Defaults point to the page tokens, so the default look is unchanged. The `sidebar-dark:` variant shows the dark-background logo on a dark sidebar.
- Selectors: `[data-palette='x']:not(:has(.site-theme))` for light, `.dark[data-palette='x']…, .dark [data-palette='x']` for dark. Every block restates the whole set (var() references included) so a nested `data-palette` element (panel swatches) renders that palette locally; each dark block restates every light token because the light selector is more specific than `.dark`.
- `<html data-palette>` is rendered by the server from the `md_palette` cookie: no flash. The public site and sign-in page (`.site-theme`) keep the tenant brand colour.
- **Contrast**: `pnpm check:contrast` (`frontend/scripts/check-contrast.mjs`) converts OKLCH → sRGB and checks 31 pairs per palette and mode (text 4.5:1, focus ring / brand / chart marks 3:1, Tailwind alpha modifiers composited), plus the structure rules above. The base amber `chart-3` (2.75:1 on white) is an accepted exception of the default palette only; other palettes use `oklch(65% 0.15 70)`.
- Adding a palette: add both blocks in `palettes.css`, the id in `lib/palettes.ts`, `Palettes.Ids` (API) and `appearance.names` (messages); list it in the `sidebar-dark` variant if its sidebar is dark; run `pnpm check:contrast`.
