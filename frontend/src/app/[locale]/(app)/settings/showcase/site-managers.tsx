'use client';

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2, Plus, Save, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useId, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { ImagePicker } from '@/components/forms/image-picker';
import type { CategorySite, ShowcaseService } from '@/components/site/types';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { Textarea } from '@/components/ui/textarea';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { revalidateShowcase } from '@/lib/showcase-actions';

const SERVICES_KEY = ['/settings/showcase/services'];
const CATEGORIES_KEY = ['/settings/showcase/categories'];

type ServiceBody = Omit<ShowcaseService, 'id'>;
const bodyOf = (s: ShowcaseService): ServiceBody => ({
  title: s.title.trim(), titleAr: s.titleAr || null, description: s.description || null, descriptionAr: s.descriptionAr || null,
  icon: s.icon || null, sortOrder: s.sortOrder, isVisible: s.isVisible,
});

/** Records saved one by one: the public page and the preview read them, so both caches and the site cache are refreshed. */
function useRefresh() {
  const queryClient = useQueryClient();
  return async (key: string[]) => {
    await Promise.all([queryClient.invalidateQueries({ queryKey: key }), queryClient.invalidateQueries({ queryKey: ['/settings/showcase'], exact: true })]);
    await revalidateShowcase();
  };
}

/**
 * « Nos services »: real records, saved line by line. While the list still comes from the sector template, the
 * items have no id: the first edit or removal asks the API to adopt the template as the tenant's own rows, then
 * changes the row at the same position.
 */
export function ServicesManager({ icons }: { icons: string[] }) {
  const t = useTranslations('settings.showcase.servicesManager');
  const confirm = useConfirm();
  const onError = useApiErrorHandler();
  const refresh = useRefresh();
  const [adding, setAdding] = useState(false);
  const { data: items = [], isLoading } = useQuery({ queryKey: SERVICES_KEY, queryFn: () => api.get<ShowcaseService[]>('/settings/showcase/services') });
  const fromTemplate = items.some((s) => s.id == null);

  /** Adopts the template (same order as shown), then updates or deletes the row that took the template item's place. */
  const replaceTemplateItem = async (original: ShowcaseService, edited: ShowcaseService | null) => {
    const index = items.findIndex((s) => s.sortOrder === original.sortOrder && s.title === original.title);
    const rows = await api.post<ShowcaseService[]>('/settings/showcase/services/adopt');
    const row = rows[index];
    if (!row?.id) return;
    if (edited) await api.put(`/settings/showcase/services/${row.id}`, bodyOf(edited));
    else await api.delete(`/settings/showcase/services/${row.id}`);
  };

  const save = useMutation({
    mutationFn: async ({ original, edited }: { original: ShowcaseService | null; edited: ShowcaseService }) => {
      if (original && original.id == null) return replaceTemplateItem(original, edited);
      if (edited.id) return api.put(`/settings/showcase/services/${edited.id}`, bodyOf(edited));
      return api.post('/settings/showcase/services', bodyOf(edited));
    },
    onSuccess: async (_, { original }) => {
      if (!original) setAdding(false);
      toast.success(t('saved'));
    },
    onError: (e) => onError(e),
    onSettled: () => refresh(SERVICES_KEY),
  });

  const remove = useMutation({
    mutationFn: (item: ShowcaseService) => (item.id ? api.delete(`/settings/showcase/services/${item.id}`) : replaceTemplateItem(item, null)),
    onSuccess: () => toast.success(t('deleted')),
    onError: (e) => onError(e),
    onSettled: () => refresh(SERVICES_KEY),
  });

  const askRemove = async (item: ShowcaseService) => {
    if (await confirm({ title: t('confirmDelete'), description: t('confirmDeleteText'), destructive: true })) remove.mutate(item);
  };

  const busy = save.isPending || remove.isPending;
  const nextOrder = (items.at(-1)?.sortOrder ?? 0) + 10;

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">{t('title')}</CardTitle>
        <CardDescription>{t('hint')}</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-3">
        {fromTemplate && <p className="bg-info-subtle text-info rounded-md px-3 py-2 text-xs">{t('fromTemplate')}</p>}
        {isLoading && <Loader2 className="text-muted-foreground size-4 animate-spin" />}
        {!isLoading && items.length === 0 && !adding && <p className="text-muted-foreground text-sm">{t('empty')}</p>}
        {items.map((item, i) => (
          <ServiceRow key={item.id ?? `template-${i}-${item.title}`} item={item} icons={icons} busy={busy}
            onSave={(edited) => save.mutate({ original: item, edited })} onRemove={() => void askRemove(item)} />
        ))}
        {adding && (
          <ServiceRow item={{ id: null, title: '', titleAr: null, description: null, descriptionAr: null, icon: icons[0] ?? null, sortOrder: nextOrder, isVisible: true }}
            isNew icons={icons} busy={busy} onSave={(edited) => save.mutate({ original: null, edited })} onRemove={() => setAdding(false)} />
        )}
        {!adding && (
          <Button type="button" variant="outline" className="w-fit" onClick={() => setAdding(true)}><Plus className="size-4" />{t('add')}</Button>
        )}
      </CardContent>
    </Card>
  );
}

function ServiceRow({ item, icons, busy, isNew = false, onSave, onRemove }: {
  item: ShowcaseService; icons: string[]; busy: boolean; isNew?: boolean; onSave: (s: ShowcaseService) => void; onRemove: () => void;
}) {
  const t = useTranslations('settings.showcase');
  const tm = useTranslations('settings.showcase.servicesManager');
  const tc = useTranslations('common');
  const id = useId();
  const [draft, setDraft] = useState(item);
  const set = (patch: Partial<ShowcaseService>) => setDraft((d) => ({ ...d, ...patch }));
  const dirty = isNew || JSON.stringify(bodyOf(draft)) !== JSON.stringify(bodyOf(item));

  return (
    <div className="bg-muted/30 grid gap-3 rounded-lg border p-4">
      <div className="grid gap-3 md:grid-cols-2">
        <Field id={`${id}-tfr`} label={`${tm('titleField')} · ${t('lang.fr')}`}>
          <Input id={`${id}-tfr`} dir="ltr" lang="fr" maxLength={120} value={draft.title} onChange={(e) => set({ title: e.target.value })} />
        </Field>
        <Field id={`${id}-tar`} label={`${tm('titleField')} · ${t('lang.ar')}`}>
          <Input id={`${id}-tar`} dir="rtl" lang="ar" maxLength={120} value={draft.titleAr ?? ''} onChange={(e) => set({ titleAr: e.target.value })} />
        </Field>
        <Field id={`${id}-dfr`} label={`${tm('description')} · ${t('lang.fr')}`}>
          <Textarea id={`${id}-dfr`} dir="ltr" lang="fr" rows={2} value={draft.description ?? ''} onChange={(e) => set({ description: e.target.value })} />
        </Field>
        <Field id={`${id}-dar`} label={`${tm('description')} · ${t('lang.ar')}`}>
          <Textarea id={`${id}-dar`} dir="rtl" lang="ar" rows={2} value={draft.descriptionAr ?? ''} onChange={(e) => set({ descriptionAr: e.target.value })} />
        </Field>
      </div>
      <div className="flex flex-wrap items-end gap-4">
        <Field id={`${id}-icon`} label={t('fields.icon')}>
          <Select value={draft.icon ?? undefined} onValueChange={(v) => set({ icon: v })}>
            <SelectTrigger id={`${id}-icon`} className="w-44"><SelectValue /></SelectTrigger>
            <SelectContent>{icons.map((i) => <SelectItem key={i} value={i}>{t.has(`icons.${i}`) ? t(`icons.${i}`) : i}</SelectItem>)}</SelectContent>
          </Select>
        </Field>
        <Field id={`${id}-order`} label={tm('order')}>
          <Input id={`${id}-order`} type="number" min={0} max={10000} dir="ltr" className="w-24" value={draft.sortOrder}
            onChange={(e) => set({ sortOrder: Math.max(0, Math.trunc(Number(e.target.value) || 0)) })} />
        </Field>
        <div className="flex h-9 items-center gap-2">
          <Switch id={`${id}-visible`} checked={draft.isVisible} onCheckedChange={(v) => set({ isVisible: v })} />
          <Label htmlFor={`${id}-visible`}>{tm('visible')}</Label>
        </div>
        <div className="ms-auto flex gap-2">
          <Button type="button" variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={onRemove}>
            <Trash2 className="size-4" />{isNew ? tc('cancel') : tc('delete')}
          </Button>
          <Button type="button" size="sm" disabled={busy || !dirty || !draft.title.trim()} onClick={() => onSave(draft)}>
            {busy ? <Loader2 className="size-4 animate-spin" /> : <Save className="size-4" />}{tc('save')}
          </Button>
        </div>
      </div>
    </div>
  );
}

/**
 * « Catégories affichées »: the catalogue categories themselves (no second list to keep in sync), with their
 * site visibility, description, order and photo.
 */
export function CategoriesManager() {
  const t = useTranslations('settings.showcase.categoriesManager');
  const { data: items = [], isLoading } = useQuery({ queryKey: CATEGORIES_KEY, queryFn: () => api.get<CategorySite[]>('/settings/showcase/categories') });
  const sorted = [...items].sort((a, b) => Number(b.isVisibleOnSite) - Number(a.isVisibleOnSite) || a.siteOrder - b.siteOrder || a.name.localeCompare(b.name));

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">{t('title')}</CardTitle>
        <CardDescription>{t('hint')}</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-3">
        {isLoading && <Loader2 className="text-muted-foreground size-4 animate-spin" />}
        {!isLoading && items.length === 0 && <p className="text-muted-foreground text-sm">{t('empty')}</p>}
        {sorted.map((c) => <CategoryRow key={c.id} item={c} />)}
        <div className="flex flex-wrap gap-x-6 gap-y-2 pt-2 text-sm">
          <Link href="/catalog/categories" className="text-primary underline-offset-4 hover:underline">{t('manageCatalog')}</Link>
          <Link href="/catalog/products" className="text-primary underline-offset-4 hover:underline">{t('featuredLink')}</Link>
        </div>
        <p className="text-muted-foreground text-xs">{t('featuredHint')}</p>
      </CardContent>
    </Card>
  );
}

type CategoryBody = { isVisibleOnSite: boolean; siteDescription: string | null; siteDescriptionAr: string | null; siteOrder: number };
const categoryBody = (c: CategorySite): CategoryBody => ({
  isVisibleOnSite: c.isVisibleOnSite, siteDescription: c.siteDescription || null, siteDescriptionAr: c.siteDescriptionAr || null, siteOrder: c.siteOrder,
});

function CategoryRow({ item }: { item: CategorySite }) {
  const t = useTranslations('settings.showcase');
  const tm = useTranslations('settings.showcase.categoriesManager');
  const tc = useTranslations('common');
  const id = useId();
  const onError = useApiErrorHandler();
  const refresh = useRefresh();
  const [draft, setDraft] = useState(item);
  const set = (patch: Partial<CategorySite>) => setDraft((d) => ({ ...d, ...patch }));
  const dirty = JSON.stringify(categoryBody(draft)) !== JSON.stringify(categoryBody(item));

  const save = useMutation({
    mutationFn: (body: CategoryBody) => api.put<CategorySite>(`/settings/showcase/categories/${item.id}`, body),
    onSuccess: () => toast.success(tm('saved')),
    onError: (e) => onError(e),
    onSettled: () => refresh(CATEGORIES_KEY),
  });
  const image = useMutation({
    mutationFn: (file: File | null) => {
      if (!file) return api.delete(`/settings/showcase/categories/${item.id}/image`);
      const form = new FormData();
      form.append('file', file);
      return api.post<CategorySite>(`/settings/showcase/categories/${item.id}/image`, form);
    },
    onSuccess: () => toast.success(tm('saved')),
    onError: (e) => onError(e),
    onSettled: () => refresh(CATEGORIES_KEY),
  });

  // The switch is the main action: it applies at once, keeping any text typed but not yet saved.
  const toggle = (visible: boolean) => {
    set({ isVisibleOnSite: visible });
    save.mutate({ ...categoryBody(item), isVisibleOnSite: visible });
  };

  return (
    <div className="grid gap-4 rounded-lg border p-4 md:grid-cols-[9rem_1fr]">
      <ImagePicker value={item.imageFileId} busy={image.isPending} onPick={(f) => image.mutate(f)} onRemove={() => image.mutate(null)} />
      <div className="grid gap-3">
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
          <p className="me-auto font-medium">{item.name}{item.nameAr && <span className="text-muted-foreground ms-2 text-sm" dir="rtl" lang="ar">{item.nameAr}</span>}</p>
          <div className="flex items-center gap-2">
            <Switch id={`${id}-visible`} checked={draft.isVisibleOnSite} disabled={save.isPending} onCheckedChange={toggle} />
            <Label htmlFor={`${id}-visible`}>{tm('visible')}</Label>
          </div>
        </div>
        <div className="grid gap-3 md:grid-cols-2">
          <Field id={`${id}-fr`} label={`${tm('description')} · ${t('lang.fr')}`}>
            <Textarea id={`${id}-fr`} dir="ltr" lang="fr" rows={2} value={draft.siteDescription ?? ''} onChange={(e) => set({ siteDescription: e.target.value })} />
          </Field>
          <Field id={`${id}-ar`} label={`${tm('description')} · ${t('lang.ar')}`}>
            <Textarea id={`${id}-ar`} dir="rtl" lang="ar" rows={2} value={draft.siteDescriptionAr ?? ''} onChange={(e) => set({ siteDescriptionAr: e.target.value })} />
          </Field>
        </div>
        <div className="flex flex-wrap items-end gap-4">
          <Field id={`${id}-order`} label={tm('order')}>
            <Input id={`${id}-order`} type="number" min={0} max={10000} dir="ltr" className="w-24" value={draft.siteOrder}
              onChange={(e) => set({ siteOrder: Math.max(0, Math.trunc(Number(e.target.value) || 0)) })} />
          </Field>
          <Button type="button" size="sm" className="ms-auto" disabled={!dirty || save.isPending} onClick={() => save.mutate(categoryBody(draft))}>
            {save.isPending ? <Loader2 className="size-4 animate-spin" /> : <Save className="size-4" />}{tc('save')}
          </Button>
        </div>
      </div>
    </div>
  );
}

function Field({ id, label, children }: { id: string; label: string; children: React.ReactNode }) {
  return (
    <div className="grid gap-1.5">
      <Label htmlFor={id} className="text-muted-foreground text-xs font-normal">{label}</Label>
      {children}
    </div>
  );
}
