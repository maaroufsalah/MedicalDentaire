'use client';

import { useQuery } from '@tanstack/react-query';
import { api } from './api-client';

export type SessionUser = {
  id: string;
  tenantId: string;
  email: string;
  fullName: string;
  locale: string;
  theme: string;
  tenantName: string;
  permissions: string[];
};

export function useSession() {
  return useQuery({
    queryKey: ['session'],
    queryFn: () => api.get<SessionUser>('/auth/me'),
    staleTime: 5 * 60_000,
  });
}

/** UI-side permission check (hides what the API would refuse anyway). */
export function useCan() {
  const { data } = useSession();
  const set = new Set(data?.permissions ?? []);
  return (permission?: string) => !permission || set.has(permission);
}
