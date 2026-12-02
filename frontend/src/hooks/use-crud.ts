'use client';

import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { toast } from 'sonner';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';

/** Create / update / delete against a REST collection, with toasts and list invalidation. */
export function useCrud<TBody, TResult = unknown>(endpoint: string, invalidate: string[] = [endpoint]) {
  const t = useTranslations('common');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const refresh = () => Promise.all(invalidate.map((key) => queryClient.invalidateQueries({ queryKey: [key] })));

  const save = useMutation({
    mutationFn: ({ id, body }: { id?: string | null; body: TBody }) =>
      id ? api.put<TResult>(`${endpoint}/${id}`, body) : api.post<TResult>(endpoint, body),
    onSuccess: async () => {
      await refresh();
      toast.success(t('saved'));
    },
  });

  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`${endpoint}/${id}`),
    onSuccess: async () => {
      await refresh();
      toast.success(t('deleted'));
    },
    onError: (e) => onError(e),
  });

  return { save, remove, onError };
}
