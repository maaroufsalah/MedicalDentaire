'use client';

import { useFormatter, useLocale, useTranslations } from 'next-intl';
import { Area, AreaChart, CartesianGrid, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { localeDirection } from '@/i18n/routing';
import type { Channel } from './types';

// Colours are CSS variables, so the charts follow the light/dark theme without re-rendering (DESIGN_SYSTEM §2).
const tooltipStyle = {
  backgroundColor: 'var(--popover)', color: 'var(--popover-foreground)', border: '1px solid var(--border)', borderRadius: 'var(--radius)', fontSize: 12,
};
const tick = { fill: 'var(--muted-foreground)', fontSize: 11 };
const CHANNEL_COLOR: Record<Channel, string> = { Direct: 'var(--chart-1)', Pos: 'var(--chart-2)', WooCommerce: 'var(--chart-3)' };

export function useDh() {
  const t = useTranslations('dashboard');
  const f = useFormatter();
  return (value: number) => t('money', { amount: f.number(value, { minimumFractionDigits: 2, maximumFractionDigits: 2, numberingSystem: 'latn' }) });
}

/** Daily revenue, oldest day at the reading start: the time axis runs right-to-left in Arabic. */
export function RevenueChart({ data }: { data: { date: string; amount: number }[] }) {
  const t = useTranslations('dashboard');
  const f = useFormatter();
  const dh = useDh();
  const rtl = localeDirection(useLocale()) === 'rtl';
  const day = (iso: string) => f.dateTime(new Date(iso), { day: '2-digit', month: '2-digit', numberingSystem: 'latn' });
  return (
    <div className="h-64 w-full" dir="ltr">
      <ResponsiveContainer width="100%" height="100%">
        <AreaChart data={data} margin={{ top: 8, right: 8, bottom: 0, left: 8 }}>
          <defs>
            <linearGradient id="revenueFill" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="var(--chart-1)" stopOpacity={0.35} />
              <stop offset="100%" stopColor="var(--chart-1)" stopOpacity={0.02} />
            </linearGradient>
          </defs>
          <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" vertical={false} />
          <XAxis dataKey="date" reversed={rtl} tickFormatter={day} tick={tick} tickLine={false} axisLine={{ stroke: 'var(--border)' }} minTickGap={24} />
          <YAxis orientation={rtl ? 'right' : 'left'} width={56} tick={tick} tickLine={false} axisLine={false}
            tickFormatter={(v: number) => f.number(v, { notation: 'compact', maximumFractionDigits: 1, numberingSystem: 'latn' })} />
          <Tooltip contentStyle={tooltipStyle} labelFormatter={(l) => day(String(l))} formatter={(v) => [dh(Number(v)), t('chart.revenue')]}
            cursor={{ stroke: 'var(--border)' }} />
          <Area type="monotone" dataKey="amount" stroke="var(--chart-1)" strokeWidth={2} fill="url(#revenueFill)" />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  );
}

/** Channel split as a donut with its legend beside it (legend text follows the page direction). */
export function ChannelChart({ data }: { data: { channel: Channel; amount: number }[] }) {
  const t = useTranslations('dashboard');
  const f = useFormatter();
  const dh = useDh();
  const total = data.reduce((s, d) => s + Math.max(d.amount, 0), 0);
  if (total <= 0) return <p className="text-muted-foreground py-12 text-center text-sm">{t('chart.noSales')}</p>;
  return (
    <div className="flex flex-col items-center gap-4">
      <div className="h-44 w-44" dir="ltr">
        <ResponsiveContainer width="100%" height="100%">
          <PieChart>
            <Pie data={data.filter((d) => d.amount > 0)} dataKey="amount" nameKey="channel" innerRadius="60%" outerRadius="100%" stroke="var(--card)" strokeWidth={2}>
              {data.filter((d) => d.amount > 0).map((d) => <Cell key={d.channel} fill={CHANNEL_COLOR[d.channel]} />)}
            </Pie>
            <Tooltip contentStyle={tooltipStyle} formatter={(v, name) => [dh(Number(v)), t(`channels.${name as Channel}`)]} />
          </PieChart>
        </ResponsiveContainer>
      </div>
      <ul className="flex w-full flex-col gap-2 text-sm">
        {data.map((d) => (
          <li key={d.channel} className="flex items-center gap-2">
            <span className="size-2.5 shrink-0 rounded-full" style={{ backgroundColor: CHANNEL_COLOR[d.channel] }} />
            <span className="flex-1">{t(`channels.${d.channel}`)}</span>
            <span className="tabular font-medium">{dh(d.amount)}</span>
            <span className="text-muted-foreground tabular w-12 text-end">
              {f.number(total ? Math.max(d.amount, 0) / total : 0, { style: 'percent', maximumFractionDigits: 0, numberingSystem: 'latn' })}
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}
