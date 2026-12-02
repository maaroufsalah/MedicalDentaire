'use client';

import { useFormatter } from 'next-intl';

/** Number and date formatting with Western digits in every locale (see i18n/request.ts). */
export function useFormat() {
  const f = useFormatter();
  return {
    money: (value: number | null | undefined) => (value == null ? '—' : f.number(value, 'money')),
    amount: (value: number | null | undefined) =>
      value == null ? '—' : f.number(value, { minimumFractionDigits: 2, maximumFractionDigits: 2, numberingSystem: 'latn' }),
    qty: (value: number | null | undefined) => (value == null ? '—' : f.number(value, 'qty')),
    percent: (value: number) => f.number(value / 100, { style: 'percent', maximumFractionDigits: 2, numberingSystem: 'latn' }),
    date: (value: string | Date | null | undefined) => (value ? f.dateTime(new Date(value), 'short') : '—'),
    dateTime: (value: string | Date | null | undefined) => (value ? f.dateTime(new Date(value), 'long') : '—'),
  };
}

export const todayIso = () => new Date().toISOString().slice(0, 10);
