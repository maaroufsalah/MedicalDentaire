/**
 * GS1-128 / GS1 DataMatrix parser for the application identifiers used on medical packaging:
 * (01) GTIN, (10) lot, (17) expiry YYMMDD, (21) serial. Variable-length fields end with the FNC1
 * separator (ASCII 29, "GS") or at the end of the data. Scanners may also send the human-readable
 * form with parentheses: "(01)03453120000011(17)261231(10)AB12".
 */
export type Gs1Data = { gtin?: string; lot?: string; expiry?: string; serial?: string };

const GS = String.fromCharCode(29);
const FIXED: Record<string, number> = { '01': 14, '17': 6, '11': 6, '15': 6 };
const VARIABLE = new Set(['10', '21']);

export function parseGs1(raw: string): Gs1Data | null {
  let input = raw.replace(/^\][A-Za-z]\d/, ''); // symbology identifier prefix (e.g. "]d2", "]C1")
  if (input.startsWith('(')) {
    const parts = [...input.matchAll(/\((\d{2})\)([^(]+)/g)];
    if (parts.length === 0) return null;
    input = parts.map(([, ai, value]) => (VARIABLE.has(ai!) ? `${ai}${value}${GS}` : `${ai}${value}`)).join('');
  }
  if (!/^(01|10|17|21)/.test(input)) return null;

  const out: Gs1Data = {};
  let i = 0;
  while (i < input.length) {
    if (input[i] === GS) { i++; continue; }
    const ai = input.slice(i, i + 2);
    i += 2;
    let value: string;
    if (FIXED[ai]) {
      value = input.slice(i, i + FIXED[ai]);
      i += FIXED[ai];
    } else if (VARIABLE.has(ai)) {
      const end = input.indexOf(GS, i);
      value = input.slice(i, end === -1 ? undefined : end);
      i = end === -1 ? input.length : end + 1;
    } else {
      break; // unknown AI: stop rather than mis-read the rest
    }
    if (ai === '01') out.gtin = value;
    else if (ai === '10') out.lot = value;
    else if (ai === '21') out.serial = value;
    else if (ai === '17' && /^\d{6}$/.test(value)) {
      const yy = Number(value.slice(0, 2));
      const mm = value.slice(2, 4);
      let dd = value.slice(4, 6);
      const year = 2000 + yy;
      // GS1: day "00" means the last day of the month.
      if (dd === '00') dd = String(new Date(year, Number(mm), 0).getDate()).padStart(2, '0');
      out.expiry = `${year}-${mm}-${dd}`;
    }
  }
  return out.gtin || out.lot || out.serial ? out : null;
}

/** GTIN-14 from a GS1 label → the EAN-13 printed on the box (drop the leading packaging indicator 0). */
export function gtinToEan13(gtin: string): string {
  return gtin.length === 14 && gtin.startsWith('0') ? gtin.slice(1) : gtin;
}

export type ScanResult = { code: string; gs1: Gs1Data | null; raw: string };

export function interpretScan(raw: string): ScanResult {
  const gs1 = parseGs1(raw);
  return { raw, gs1, code: gs1?.gtin ? gtinToEan13(gs1.gtin) : raw.trim() };
}
