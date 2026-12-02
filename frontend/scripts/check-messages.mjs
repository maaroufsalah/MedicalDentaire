// Fails when fr / ar / en catalogues do not have exactly the same keys.
import { readFileSync } from 'node:fs';

const flatten = (node, prefix = '') =>
  Object.entries(node).flatMap(([k, v]) => (typeof v === 'object' ? flatten(v, `${prefix}${k}.`) : [`${prefix}${k}`]));

const locales = ['fr', 'ar', 'en'];
const keys = Object.fromEntries(locales.map((l) => [l, new Set(flatten(JSON.parse(readFileSync(`messages/${l}.json`, 'utf8'))))]));
let failed = false;
for (const l of locales.slice(1)) {
  const missing = [...keys.fr].filter((k) => !keys[l].has(k));
  const extra = [...keys[l]].filter((k) => !keys.fr.has(k));
  if (missing.length || extra.length) {
    failed = true;
    console.error(`[${l}] missing: ${missing.join(', ') || '-'} | extra: ${extra.join(', ') || '-'}`);
  }
}
if (failed) process.exit(1);
console.log(`messages OK (${keys.fr.size} keys)`);
