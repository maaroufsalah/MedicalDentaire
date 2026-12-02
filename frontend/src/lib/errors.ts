'use client';

import { useTranslations } from 'next-intl';
import type { FieldValues, Path, UseFormReturn } from 'react-hook-form';
import { toast } from 'sonner';
import { ApiError } from './api-client';

/**
 * Turns an API error into user feedback: field errors go onto the form, business errors
 * become a toast. Messages come from `errors.<CODE>` when translated, else the API detail.
 */
export function useApiErrorHandler() {
  const t = useTranslations('errors');
  return <T extends FieldValues>(error: unknown, form?: UseFormReturn<T>) => {
    if (!(error instanceof ApiError)) {
      toast.error(t('UNKNOWN'));
      return;
    }
    if (form && error.errors) {
      for (const [field, messages] of Object.entries(error.errors)) {
        form.setError(field as Path<T>, { message: messages[0] });
      }
    }
    toast.error(t.has(error.code) ? t(error.code) : error.message);
  };
}
