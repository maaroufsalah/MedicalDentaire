// `--record` first runs the demo (extra arguments go to Playwright), then collects even when a module failed:
// the video of a failed module is exactly what is needed to see what went wrong.
// Gathers the videos of a demo run (playwright.demo.config.ts) into _demos/<YYYY-MM-DD>/videos/<NN-module>.webm.
// Playwright writes one folder per test under _demos/.runs, named after the spec file ("01-utilisateurs-…-chromium");
// the main page's recording is video.webm (pages opened later, such as a PDF tab, get video-1.webm and are skipped).
import { spawnSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, readdirSync, statSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

let exitCode = 0;
if (process.argv[2] === '--record') {
  const run = spawnSync('pnpm', ['exec', 'playwright', 'test', '-c', 'playwright.demo.config.ts', ...process.argv.slice(3)], { stdio: 'inherit', shell: true, env: { DEMO_SLOWMO: '400', ...process.env, DEMO_VIDEO: '1' } });
  exitCode = run.status ?? 1;
}

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '_demos');
const runs = join(root, '.runs');
if (!existsSync(runs)) {
  console.error(`No demo run found in ${runs}: run "pnpm demo:record" first.`);
  process.exit(1);
}

const now = new Date();
const date = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
const target = join(root, date, 'videos');
mkdirSync(target, { recursive: true });

// Newest recording per module, in case the folder holds several runs.
const latest = new Map();
for (const folder of readdirSync(runs)) {
  const video = join(runs, folder, 'video.webm');
  const name = /^(\d{2}-[a-z]+)/.exec(folder)?.[1];
  if (!name || !existsSync(video)) continue;
  const time = statSync(video).mtimeMs;
  if (!latest.has(name) || latest.get(name).time < time) latest.set(name, { video, time });
}

if (latest.size === 0) {
  console.error(`No video.webm under ${runs}.`);
  process.exit(1);
}
for (const [name, { video }] of [...latest].sort(([a], [b]) => a.localeCompare(b))) {
  const out = join(target, `${name}.webm`);
  copyFileSync(video, out);
  console.log(`${name}.webm  ${(statSync(out).size / 1024 / 1024).toFixed(1)} MB`);
}
console.log(`→ ${target}`);
process.exit(exitCode);
