'use client';

import { useQuery } from '@tanstack/react-query';
import { Check, ChevronsUpDown } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import type { Control, FieldPath, FieldValues } from 'react-hook-form';
import { Button } from '@/components/ui/button';
import { Command, CommandEmpty, CommandGroup, CommandInput, CommandItem, CommandList } from '@/components/ui/command';
import { FormControl, FormDescription, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { PasswordInput } from '@/components/ui/password-input';
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { Textarea } from '@/components/ui/textarea';
import { api, type Paged } from '@/lib/api-client';
import { cn } from '@/lib/utils';

type Base<T extends FieldValues> = { control: Control<T>; name: FieldPath<T>; label: string; description?: string; className?: string; disabled?: boolean; required?: boolean };

export function TextField<T extends FieldValues>({ control, name, label, required, description, className, disabled, type = 'text', ltr, placeholder, autoFocus }:
  Base<T> & { type?: string; ltr?: boolean; placeholder?: string; autoFocus?: boolean }) {
  return (
    <FormField control={control} name={name} render={({ field }) => (
      <FormItem className={className}>
        <FormLabel required={required}>{label}</FormLabel>
        <FormControl>
          {type === 'password'
            ? <PasswordInput {...field} value={field.value ?? ''} aria-required={required} dir={ltr ? 'ltr' : undefined} placeholder={placeholder} disabled={disabled} autoFocus={autoFocus} autoComplete="new-password" />
            : <Input {...field} value={field.value ?? ''} type={type} aria-required={required} dir={ltr ? 'ltr' : undefined} placeholder={placeholder} disabled={disabled} autoFocus={autoFocus} />}
        </FormControl>
        {description && <FormDescription>{description}</FormDescription>}
        <FormMessage />
      </FormItem>
    )} />
  );
}

/** Numbers are typed as text and parsed, so "12,5" (French decimal comma) is accepted too. */
export function NumberField<T extends FieldValues>({ control, name, label, required, description, className, disabled, step = 'any' }: Base<T> & { step?: string }) {
  return (
    <FormField control={control} name={name} render={({ field }) => (
      <FormItem className={className}>
        <FormLabel required={required}>{label}</FormLabel>
        <FormControl>
          <Input
            inputMode="decimal"
            dir="ltr"
            className="tabular text-end"
            disabled={disabled}
            step={step}
            value={field.value ?? ''}
            onChange={(e) => {
              const raw = e.target.value.replace(',', '.');
              field.onChange(raw === '' ? null : raw.endsWith('.') || raw === '-' ? raw : Number.isNaN(Number(raw)) ? field.value : Number(raw));
            }}
            onBlur={() => {
              if (typeof field.value === 'string') field.onChange(field.value === '' ? null : Number(field.value));
              field.onBlur();
            }}
          />
        </FormControl>
        {description && <FormDescription>{description}</FormDescription>}
        <FormMessage />
      </FormItem>
    )} />
  );
}

export function TextareaField<T extends FieldValues>({ control, name, label, required, className, disabled }: Base<T>) {
  return (
    <FormField control={control} name={name} render={({ field }) => (
      <FormItem className={className}>
        <FormLabel required={required}>{label}</FormLabel>
        <FormControl><Textarea {...field} value={field.value ?? ''} disabled={disabled} rows={3} /></FormControl>
        <FormMessage />
      </FormItem>
    )} />
  );
}

export function SwitchField<T extends FieldValues>({ control, name, label, description, className, disabled }: Base<T>) {
  return (
    <FormField control={control} name={name} render={({ field }) => (
      <FormItem className={cn('flex items-center justify-between gap-3 rounded-lg border p-3', className)}>
        <div>
          <FormLabel>{label}</FormLabel>
          {description && <FormDescription>{description}</FormDescription>}
        </div>
        <FormControl><Switch checked={!!field.value} onCheckedChange={field.onChange} disabled={disabled} /></FormControl>
      </FormItem>
    )} />
  );
}

export type Choice = { value: string; label: string };

export function SelectField<T extends FieldValues>({ control, name, label, required, className, disabled, options, placeholder, allowEmpty }:
  Base<T> & { options: Choice[]; placeholder?: string; allowEmpty?: boolean }) {
  const t = useTranslations('common');
  return (
    <FormField control={control} name={name} render={({ field }) => (
      <FormItem className={className}>
        <FormLabel required={required}>{label}</FormLabel>
        <Select value={field.value ?? (allowEmpty ? '__none' : undefined)} onValueChange={(v) => field.onChange(v === '__none' ? null : v)} disabled={disabled}>
          <FormControl><SelectTrigger className="w-full"><SelectValue placeholder={placeholder ?? '—'} /></SelectTrigger></FormControl>
          <SelectContent>
            {allowEmpty && <SelectItem value="__none">— {t('none')} —</SelectItem>}
            {options.map((o) => <SelectItem key={o.value} value={o.value}>{o.label}</SelectItem>)}
          </SelectContent>
        </Select>
        <FormMessage />
      </FormItem>
    )} />
  );
}

type RemoteRow = Record<string, unknown>;
const rowId = (row: RemoteRow) => String(row.id ?? row.variantId);

/**
 * Searchable select backed by a paged API list (customers, products, categories...).
 * `toLabel` renders a row; the current label is passed in when editing so no extra fetch is needed.
 */
export function RemoteSelect({ endpoint, value, onChange, toLabel, placeholder, initialLabel, disabled, className, extraQuery }: {
  endpoint: string; value?: string | null; onChange: (id: string | null, row?: RemoteRow) => void; toLabel: (row: RemoteRow) => string;
  placeholder?: string; initialLabel?: string | null; disabled?: boolean; className?: string; extraQuery?: Record<string, string>;
}) {
  const t = useTranslations('common');
  const [open, setOpen] = useState(false);
  const [q, setQ] = useState('');
  const [label, setLabel] = useState<string | null>(null);
  const { data } = useQuery({
    queryKey: [endpoint, 'options', q, extraQuery],
    queryFn: () => api.get<Paged<RemoteRow> | RemoteRow[]>(endpoint, { q, pageSize: 30, ...extraQuery }),
    enabled: open,
  });
  const rows = Array.isArray(data) ? data : (data?.items ?? []);
  const current = rows.find((r) => rowId(r) === value);
  // The label of the current value comes from the loaded options, the last pick, or the caller (edit forms).
  const shown = current ? toLabel(current) : value ? (label ?? initialLabel ?? null) : null;

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button type="button" variant="outline" role="combobox" disabled={disabled} className={cn('w-full justify-between font-normal', !shown && 'text-muted-foreground', className)}>
          <span className="truncate">{shown ?? placeholder ?? t('select')}</span>
          <ChevronsUpDown className="size-4 opacity-50" />
        </Button>
      </PopoverTrigger>
      <PopoverContent className="w-[--radix-popover-trigger-width] min-w-64 p-0" align="start">
        <Command shouldFilter={false}>
          <CommandInput value={q} onValueChange={setQ} placeholder={t('search')} />
          <CommandList>
            <CommandEmpty>{t('noData')}</CommandEmpty>
            <CommandGroup>
              {value && (
                <CommandItem value="__clear" onSelect={() => { onChange(null); setLabel(null); setOpen(false); }}>
                  <span className="text-muted-foreground">— {t('none')} —</span>
                </CommandItem>
              )}
              {rows.map((row) => (
                <CommandItem key={rowId(row)} value={rowId(row)} onSelect={() => { onChange(rowId(row), row); setLabel(toLabel(row)); setOpen(false); }}>
                  <Check className={cn('size-4', rowId(row) === value ? 'opacity-100' : 'opacity-0')} />
                  <span className="truncate">{toLabel(row)}</span>
                </CommandItem>
              ))}
            </CommandGroup>
          </CommandList>
        </Command>
      </PopoverContent>
    </Popover>
  );
}

export function RemoteSelectField<T extends FieldValues>({ control, name, label, required, className, disabled, ...rest }:
  Base<T> & Omit<Parameters<typeof RemoteSelect>[0], 'value' | 'onChange'>) {
  return (
    <FormField control={control} name={name} render={({ field }) => (
      <FormItem className={className}>
        <FormLabel required={required}>{label}</FormLabel>
        <RemoteSelect {...rest} disabled={disabled} value={field.value} onChange={(id) => field.onChange(id)} />
        <FormMessage />
      </FormItem>
    )} />
  );
}
