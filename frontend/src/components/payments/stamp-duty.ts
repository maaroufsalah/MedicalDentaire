'use client';

import { useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api-client';
import { useCan } from '@/lib/session';

export type StampDutyRule = { enabled: boolean; rate: number; rounding: 'Cent' | 'DirhamUp' | 'DirhamNearest'; minimum: number | null; chargedToCustomer: boolean };

const roundHalfAway = (n: number, digits: number) => {
  const f = 10 ** digits;
  return (Math.sign(n) * Math.round((Math.abs(n) + Number.EPSILON) * f)) / f;
};

/** Same formula as the server (StampDutyRule.Compute): amount × rate / 100, rounded per the setting, at least the minimum. */
export function computeStampDuty(rule: StampDutyRule | undefined, amount: number): number {
  if (!rule?.enabled || amount <= 0 || rule.rate <= 0) return 0;
  const raw = (amount * rule.rate) / 100;
  const duty = rule.rounding === 'DirhamUp' ? Math.ceil(raw - 1e-9) : rule.rounding === 'DirhamNearest' ? roundHalfAway(raw, 0) : roundHalfAway(raw, 2);
  return rule.minimum && rule.minimum > 0 && duty < rule.minimum ? rule.minimum : duty;
}

/** Droit de timbre settings needed to preview the duty of a cash collection (payment screen, POS). */
export function useStampDutyRule() {
  const can = useCan();
  const { data } = useQuery({
    queryKey: ['/accounting/stamp-duty-rule'],
    queryFn: () => api.get<StampDutyRule>('/accounting/stamp-duty-rule'),
    enabled: can('Payments.View'),
    staleTime: 5 * 60_000,
  });
  return data;
}
