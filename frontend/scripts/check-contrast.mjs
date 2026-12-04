#!/usr/bin/env node
/**
 * WCAG AA contrast check of every colour palette, light and dark (pnpm check:contrast).
 *
 * Reads the tokens straight from the CSS (globals.css: :root and .dark; palettes.css: one light and one dark block per
 * palette), resolves var() references the way the browser does on <html>, converts OKLCH to sRGB and checks the
 * foreground / background pairs the screens actually use. Also checks that:
 *  - every dark block redeclares every token of its light block (else the light value would leak into dark mode,
 *    the light palette selector being more specific than `.dark`);
 *  - the « medical » palette restates the base tokens byte for byte (choosing it, or nothing, changes nothing).
 * Exit code 1 on any failure, so CI can run it.
 */
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', 'src', 'app');
const globals = readFileSync(join(root, 'globals.css'), 'utf8');
const palettesCss = readFileSync(join(root, 'palettes.css'), 'utf8');

/** Declarations of a block body → Map(name → raw value). */
function declarations(body) {
  const map = new Map();
  for (const m of body.replace(/\/\*[\s\S]*?\*\//g, '').matchAll(/(--[\w-]+)\s*:\s*([^;]+);/g)) map.set(m[1], m[2].trim());
  return map;
}

/** Top-level blocks `selector { body }` without nested braces (enough for these two files). */
function blocks(css) {
  return [...css.replace(/\/\*[\s\S]*?\*\//g, '').matchAll(/([^{}]+)\{([^{}]*)\}/g)].map((m) => ({ selector: m[1].split(';').pop().trim(), body: m[2] }));
}

const base = { light: new Map(), dark: new Map() };
for (const b of blocks(globals)) {
  if (b.selector === ':root') base.light = declarations(b.body);
  if (b.selector === '.dark') base.dark = declarations(b.body);
}

/** palettes: id → { light: Map, dark: Map } */
const palettes = new Map();
for (const b of blocks(palettesCss)) {
  const id = b.selector.match(/data-palette='([\w-]+)'/)?.[1];
  if (!id) continue;
  const entry = palettes.get(id) ?? { light: new Map(), dark: new Map() };
  entry[b.selector.startsWith('.dark') ? 'dark' : 'light'] = declarations(b.body);
  palettes.set(id, entry);
}

// ---------- Colour maths ----------

/** sRGB [0..1] gamma-encoded, alpha. Out-of-gamut channels are clipped, as browsers do today. */
function oklchToSrgb(l, c, h) {
  const a = c * Math.cos((h * Math.PI) / 180);
  const b = c * Math.sin((h * Math.PI) / 180);
  const l_ = (l + 0.3963377774 * a + 0.2158037573 * b) ** 3;
  const m_ = (l - 0.1055613458 * a - 0.0638541728 * b) ** 3;
  const s_ = (l - 0.0894841775 * a - 1.291485548 * b) ** 3;
  const lin = [
    4.0767416621 * l_ - 3.3077115913 * m_ + 0.2309699292 * s_,
    -1.2684380046 * l_ + 2.6097574011 * m_ - 0.3413193965 * s_,
    -0.0041960863 * l_ - 0.7034186147 * m_ + 1.707614701 * s_,
  ];
  return lin.map((v) => {
    const x = Math.min(1, Math.max(0, v));
    return x <= 0.0031308 ? 12.92 * x : 1.055 * x ** (1 / 2.4) - 0.055;
  });
}

function parseColour(text) {
  const m = text.match(/^oklch\(\s*([\d.]+)(%?)\s+([\d.]+)\s+([\d.]+)\s*(?:\/\s*([\d.]+)(%?))?\s*\)$/);
  if (!m) throw new Error(`Unsupported colour: ${text}`);
  const l = Number(m[1]) / (m[2] ? 100 : 1);
  const alpha = m[5] === undefined ? 1 : Number(m[5]) / (m[6] ? 100 : 1);
  return { rgb: oklchToSrgb(l, Number(m[3]), Number(m[4])), alpha };
}

const luminance = (rgb) => {
  const [r, g, b] = rgb.map((v) => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
};

/** Source-over in gamma-encoded sRGB (what browsers do for an alpha colour on a solid one). */
const over = (top, alpha, bottom) => top.map((v, i) => v * alpha + bottom[i] * (1 - alpha));

function ratio(fg, bg) {
  const [a, b] = [luminance(fg), luminance(bg)];
  return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
}

// ---------- Token resolution ----------

/** Tokens on <html> for a palette and mode: base, then dark base, then the palette's light block, then its dark block. */
function tokens(id, mode) {
  const p = palettes.get(id);
  const layers = mode === 'light' ? [base.light, p.light] : [base.light, base.dark, p.light, p.dark];
  const merged = new Map();
  for (const layer of layers) for (const [k, v] of layer) merged.set(k, v);
  const resolve = (value, depth = 0) => {
    if (depth > 10) throw new Error(`var() loop on ${value}`);
    const ref = value.match(/^var\((--[\w-]+)\)$/);
    if (!ref) return value;
    const next = merged.get(ref[1]);
    if (next === undefined) throw new Error(`Undefined token ${ref[1]} (${id} ${mode})`);
    return resolve(next, depth + 1);
  };
  return (name) => {
    const raw = merged.get(name);
    if (raw === undefined) throw new Error(`Undefined token ${name} (${id} ${mode})`);
    return parseColour(resolve(raw));
  };
}

/**
 * Pairs checked: [foreground token, background token, minimum, foreground alpha (Tailwind `/80` modifiers), label].
 * 4.5 = body text; 3 = large text, icons and UI parts (focus ring, chart marks).
 */
const PAIRS = [
  ['--foreground', '--background', 4.5],
  ['--foreground', '--card', 4.5],
  ['--muted-foreground', '--background', 4.5],
  ['--muted-foreground', '--card', 4.5],
  ['--muted-foreground', '--muted', 4.5],
  ['--primary-foreground', '--primary', 4.5],
  ['--primary-foreground', '--primary-hover', 4.5],
  ['--primary', '--card', 4.5, 1, 'links'],
  ['--primary', '--background', 4.5, 1, 'links'],
  ['--accent-foreground', '--accent', 4.5],
  ['--accent-foreground', '--primary-subtle', 4.5],
  ['--ring', '--background', 3, 1, 'focus ring'],
  ['--brand', '--card', 3, 1, 'brand accents'],
  ['--sidebar-foreground', '--sidebar', 4.5],
  ['--sidebar-foreground', '--sidebar', 4.5, 0.8, 'nav item'],
  ['--sidebar-foreground', '--sidebar-accent', 4.5, 0.8, 'nav item hover'],
  ['--sidebar-muted-foreground', '--sidebar', 4.5],
  ['--sidebar-active-foreground', '--sidebar-active', 4.5],
  ['--destructive', '--background', 4.5],
  ['--destructive', '--card', 4.5],
  ['--destructive-foreground', '--destructive', 4.5],
  ['--destructive', '--destructive-subtle', 4.5],
  ['--success', '--success-subtle', 4.5],
  ['--warning', '--warning-subtle', 4.5],
  ['--info', '--info-subtle', 4.5],
  ...[1, 2, 3, 4, 5, 6].map((n) => [`--chart-${n}`, '--card', 3, 1, 'chart']),
];

/**
 * Accepted shortfalls of the base tokens, which the default palette must keep unchanged (zero visual change for users
 * who choose nothing). Charts always carry labels and tooltips; the base amber is to be revisited with the design.
 */
const ACCEPTED = new Set(['medical light --chart-3 --card']);

let failures = 0;
const rows = [];
for (const id of palettes.keys()) {
  for (const mode of ['light', 'dark']) {
    const get = tokens(id, mode);
    let pass = 0;
    let accepted = 0;
    const failed = [];
    for (const [fgName, bgName, min, alpha = 1, label] of PAIRS) {
      const fg = get(fgName);
      const bg = get(bgName);
      const fgRgb = over(fg.rgb, fg.alpha * alpha, bg.rgb);
      const r = ratio(fgRgb, bg.rgb);
      if (r + 1e-9 >= min) pass++;
      else if (ACCEPTED.has(`${id} ${mode} ${fgName} ${bgName}`)) {
        accepted++;
        console.warn(`  ~ ${id} ${mode}: ${fgName} on ${bgName}: ${r.toFixed(2)} < ${min} (accepted, base token)`);
      } else failed.push(`${fgName}${alpha < 1 ? `/${alpha * 100}` : ''} on ${bgName}${label ? ` (${label})` : ''}: ${r.toFixed(2)} < ${min}`);
    }
    failures += failed.length;
    rows.push({ palette: id, mode, pass, accepted, fail: failed.length });
    for (const f of failed) console.error(`  ✗ ${id} ${mode}: ${f}`);
  }
}

// Structure: the dark block covers the light block; the « medical » palette equals the base tokens.
for (const [id, p] of palettes) {
  for (const key of p.light.keys()) {
    if (!p.dark.has(key)) {
      failures++;
      console.error(`  ✗ ${id}: ${key} is set in light but not in dark (the light value would show in dark mode)`);
    }
  }
}
const medical = palettes.get('medical');
if (!medical) {
  failures++;
  console.error('  ✗ the default « medical » palette is missing');
} else {
  for (const [key, value] of medical.light) {
    if (base.light.get(key) !== value) {
      failures++;
      console.error(`  ✗ medical light ${key}: ${value} ≠ base ${base.light.get(key)}`);
    }
  }
  for (const [key, value] of medical.dark) {
    const expected = base.dark.get(key) ?? base.light.get(key);
    if (expected !== value) {
      failures++;
      console.error(`  ✗ medical dark ${key}: ${value} ≠ base ${expected}`);
    }
  }
}

console.log('\npalette      mode   pass  accepted  fail');
for (const r of rows) {
  console.log(`${r.palette.padEnd(12)} ${r.mode.padEnd(6)} ${String(r.pass).padStart(4)}  ${String(r.accepted).padStart(8)}  ${String(r.fail).padStart(4)}`);
}
console.log(`\n${palettes.size} palettes × 2 modes × ${PAIRS.length} pairs: ${failures === 0 ? 'all pass' : `${failures} failure(s)`}`);
process.exit(failures === 0 ? 0 : 1);
