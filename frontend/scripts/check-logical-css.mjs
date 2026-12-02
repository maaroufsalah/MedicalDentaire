// RTL guard: physical spacing/position classes are forbidden in app code.
// Use ms-/me-/ps-/pe-/start-/end-/text-start/text-end/border-s/border-e/rounded-s/rounded-e instead.
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';

const PHYSICAL =
  /(?<=["'`\s:])-?(?:[mp][lr]-[\w.[\]]+|(?:left|right)-[\w.[\]%]+|text-(?:left|right)|border-[lr](?:-\w+)?|rounded-[lr](?:-\w+)?)(?=["'`\s])/g;

// Centering with left-1/2 + translate is direction-neutral, so it is allowed.
const ALLOWED = /^(left-\[50%\]|left-1\/2)$/;

// Radix sheet/tooltip sides are physical by design; callers pass the side for the current direction.
const IGNORE = new Set(['sheet.tsx']);

const files = [];
const walk = (dir) =>
  readdirSync(dir).forEach((f) => {
    const p = join(dir, f);
    if (statSync(p).isDirectory()) walk(p);
    else if (/\.tsx?$/.test(f) && !IGNORE.has(f)) files.push(p);
  });
walk('src');

let bad = 0;
for (const file of files) {
  readFileSync(file, 'utf8')
    .split('\n')
    .forEach((line, i) => {
      const hits = [...line.matchAll(PHYSICAL)].map((m) => m[0]).filter((h) => !ALLOWED.test(h.replace(/^-/, '')));
      if (hits.length) {
        bad++;
        console.error(`${file}:${i + 1}: ${hits.join(' ')}`);
      }
    });
}
if (bad) process.exit(1);
console.log('logical CSS OK');
