'use client';

import { useTranslations } from 'next-intl';
import type { FieldValues, Path, UseFormReturn } from 'react-hook-form';
import { toast } from 'sonner';
import { ApiError, type ErrorParams } from './api-client';

const placeholders = (raw: unknown) =>
  typeof raw === 'string' ? [...raw.matchAll(/\{(\w+)[,}]/g)].map((m) => m[1]) : [];

/** ICU number/date arguments would localise digits; params are shown verbatim (Western digits). */
const asText = (params?: ErrorParams | null) =>
  Object.fromEntries(Object.entries(params ?? {}).filter(([, v]) => v != null).map(([k, v]) => [k, String(v)]));

/** API field paths (`lines[0].quantity`) to react-hook-form paths (`lines.0.quantity`). */
export const toFormPath = (field: string) => field.replace(/\[(\d+)\]/g, '.$1');

/**
 * Translates a stable error code. Tries `errorDetails.<CODE>` (message using the API params), then
 * `errors.<CODE>`, and only falls back to the API's English text when neither fits the params.
 */
export function useErrorText() {
  const t = useTranslations('errors');
  const td = useTranslations('errorDetails');
  return (code: string | undefined, params?: ErrorParams | null, fallback?: string): string => {
    const values = asText(params);
    const fits = (raw: unknown) => placeholders(raw).every((p) => !!p && p in values);
    if (code && td.has(code) && fits(td.raw(code))) return td(code, values);
    if (code && t.has(code) && fits(t.raw(code))) return t(code, values);
    return fallback ?? t('UNKNOWN');
  };
}

/**
 * Turns an API error into user feedback: field errors go onto the form (translated from their
 * codes, first invalid field focused), business errors become a toast.
 */
export function useApiErrorHandler() {
  const text = useErrorText();
  return <T extends FieldValues>(error: unknown, form?: UseFormReturn<T>) => {
    if (!(error instanceof ApiError)) {
      toast.error(text('UNKNOWN'));
      return;
    }
    const fields = Object.keys({ ...error.errors, ...error.errorCodes });
    const fieldMessage = (field: string) => {
      const first = error.errorCodes?.[field]?.[0];
      return text(first?.code, first?.params, error.errors?.[field]?.[0] ?? error.message);
    };
    // Commands often wrap the form (`partner.ice` for a form whose field is `ice`): drop that prefix.
    const values: Record<string, unknown> = form?.getValues() ?? {};
    const formPath = (field: string) => {
      const path = toFormPath(field);
      const [top, ...rest] = path.split('.');
      if (top! in values) return path;
      return rest.length && rest[0]! in values ? rest.join('.') : null;
    };
    const onForm = form ? fields.filter((f) => formPath(f) !== null) : [];
    onForm.forEach((field) => form!.setError(formPath(field) as Path<T>, { message: fieldMessage(field) }));
    if (onForm[0]) form!.setFocus(formPath(onForm[0]) as Path<T>);
    // A field the user cannot see in red is reported by its own message rather than "check the fields".
    const hidden = fields.find((f) => !onForm.includes(f));
    if (error.code === 'VALIDATION_FAILED' && hidden && !onForm.length) toast.error(fieldMessage(hidden));
    else toast.error(text(error.code, error.params, error.message));
  };
}
