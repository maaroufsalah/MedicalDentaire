'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowDown, ArrowUp, ExternalLink, ImageUp, Loader2, Plus, RotateCcw, Trash2 } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useId, useRef, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StateMessage } from '@/components/data/query-state';
import { PageHeader } from '@/components/layout/page-header';
import {
  PREVIEW_KEY, type CardItem, type Localized, type SectionKey, type ShowcaseContent, type ShowcaseSettings, publicFileUrl,
} from '@/components/site/types';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Textarea } from '@/components/ui/textarea';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { revalidateShowcase } from '@/lib/showcase-actions';
import { useCan, useSession } from '@/lib/session';

const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const IMAGE_MAX_BYTES = 4 * 1024 * 1024;
const empty: Localized = { fr: '', ar: '' };

export default function ShowcaseSettingsPage() {
  const t = useTranslations('settings.showcase');
  const tc = useTranslations('common');
  const ts = useTranslations('settings.sectors');
  const can = useCan();
  const session = useSession();
  const locale = useLocale();
  const confirm = useConfirm();
  const onError = useApiErrorHandler();
  const queryClient = useQueryClient();
  const allowed = can('Showcase.Manage');
  const { data, isLoading, error } = useQuery({
    queryKey: ['/settings/showcase'], queryFn: () => api.get<ShowcaseSettings>('/settings/showcase'), enabled: allowed,
  });
  // Unsaved edits live apart from the record: a refetch never wipes what was typed.
  const [draft, setDraft] = useState<ShowcaseContent | null>(null);
  const [publishedDraft, setPublishedDraft] = useState<boolean | null>(null);
  const [saving, setSaving] = useState(false);
  const content = draft ?? data?.content ?? null;
  const published = publishedDraft ?? data?.isPublished ?? true;

  if (!session.data) return null;
  if (!allowed) return <StateMessage title={tc('forbidden')} />;
  if (error) return <StateMessage title={tc('loadError')} />;
  if (isLoading || !data || !content) return <p className="text-muted-foreground p-6 text-sm">{tc('loading')}</p>;

  /** Immutable edit of the draft: the callback mutates a copy. */
  const edit = (fn: (draft: ShowcaseContent) => void) => {
    setDraft((current) => {
      const next = structuredClone(current ?? data.content);
      fn(next);
      return next;
    });
  };

  const save = async () => {
    setSaving(true);
    try {
      const saved = await api.put<ShowcaseSettings>('/settings/showcase', { isPublished: published, content });
      queryClient.setQueryData(['/settings/showcase'], saved);
      setDraft(null);
      setPublishedDraft(null);
      await revalidateShowcase();
      toast.success(t('saved'));
    } catch (e) {
      onError(e);
    } finally {
      setSaving(false);
    }
  };

  const preview = () => {
    localStorage.setItem(PREVIEW_KEY, JSON.stringify({ content, savedAt: Date.now() }));
    window.open(`/${locale}/site-preview`, '_blank', 'noopener');
  };

  const applyTemplate = async () => {
    const ok = await confirm({ title: t('template.confirmTitle'), description: t('template.confirmText'), confirmLabel: t('template.apply'), destructive: true });
    if (!ok) return;
    try {
      const reset = await api.post<ShowcaseSettings>('/settings/showcase/reset');
      queryClient.setQueryData(['/settings/showcase'], reset);
      setDraft(null);
      await revalidateShowcase();
      toast.success(t('template.applied'));
    } catch (e) {
      onError(e);
    }
  };

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} actions={
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" asChild>
            <a href={`/${locale}`} target="_blank" rel="noopener"><ExternalLink className="size-4 rtl:-scale-x-100" />{t('open')}</a>
          </Button>
          <Button variant="outline" onClick={preview}>{t('preview')}</Button>
          <Button onClick={() => void save()} disabled={saving}>{saving && <Loader2 className="size-4 animate-spin" />}{tc('save')}</Button>
        </div>
      } />

      <div className="grid gap-4">
        <Card>
          <CardContent className="flex flex-wrap items-center justify-between gap-4 pt-6">
            <div className="flex items-center gap-3">
              <Switch id="published" checked={published} onCheckedChange={setPublishedDraft} />
              <div>
                <Label htmlFor="published">{t('published')}</Label>
                <p className="text-muted-foreground text-xs">{published ? t('publishedOn') : t('publishedOff')}</p>
              </div>
            </div>
            <div className="flex flex-wrap items-center gap-3 text-sm">
              <span className="text-muted-foreground">{t('template.sector')} :</span>
              <span className="font-medium">{ts.has(data.sector) ? ts(data.sector) : data.sector}</span>
              <Link href="/settings/company" className="text-primary text-xs underline-offset-4 hover:underline">{t('template.change')}</Link>
              <Button variant="outline" size="sm" onClick={() => void applyTemplate()}><RotateCcw className="size-4" />{t('template.apply')}</Button>
            </div>
          </CardContent>
          {data.fromTemplate && <p className="text-muted-foreground px-6 pb-4 text-xs">{t('template.notSaved')}</p>}
        </Card>

        <Tabs defaultValue="sections">
          <TabsList className="h-auto flex-wrap justify-start">
            {(['sections', 'hero', 'products', 'services', 'why', 'brands', 'about', 'contact', 'seo'] as const).map((k) => (
              <TabsTrigger key={k} value={k}>{t(`tabs.${k}`)}</TabsTrigger>
            ))}
          </TabsList>

          <TabsContent value="sections"><SectionsEditor content={content} edit={edit} /></TabsContent>

          <TabsContent value="hero">
            <Panel title={t('tabs.hero')}>
              <LocalizedInput label={t('fields.title')} value={content.hero.title} onChange={(v) => edit((d) => { d.hero.title = v; })} />
              <LocalizedInput label={t('fields.text')} multiline value={content.hero.text} onChange={(v) => edit((d) => { d.hero.text = v; })} />
              <LocalizedInput label={t('fields.primaryCta')} value={content.hero.primaryCta} onChange={(v) => edit((d) => { d.hero.primaryCta = v; })} />
              <LocalizedInput label={t('fields.secondaryCta')} value={content.hero.secondaryCta} onChange={(v) => edit((d) => { d.hero.secondaryCta = v; })} />
              <ImageInput label={t('fields.image')} hint={t('fields.heroImageHint')} value={content.hero.imageId} onChange={(id) => edit((d) => { d.hero.imageId = id; })} />
            </Panel>
          </TabsContent>

          <TabsContent value="products">
            <Panel title={t('tabs.products')}>
              <IntroInputs block={content.products} onChange={(b) => edit((d) => { d.products = b; })} />
              <TextInput label={t('fields.shopUrl')} hint={t('fields.shopUrlHint')} ltr value={content.shopUrl} onChange={(v) => edit((d) => { d.shopUrl = v; })} />
              <CardList items={content.categories} withImage onChange={(items) => edit((d) => { d.categories = items; })} addLabel={t('lists.addCategory')} />
            </Panel>
          </TabsContent>

          <TabsContent value="services">
            <Panel title={t('tabs.services')}>
              <IntroInputs block={content.services} onChange={(b) => edit((d) => { d.services = b; })} />
              <CardList items={content.serviceItems} icons={data.icons} onChange={(items) => edit((d) => { d.serviceItems = items; })} addLabel={t('lists.addService')} />
            </Panel>
          </TabsContent>

          <TabsContent value="why">
            <Panel title={t('tabs.why')} description={t('lists.figuresHint')}>
              <IntroInputs block={content.why} onChange={(b) => edit((d) => { d.why = b; })} />
              <Rows items={content.figures} max={4} addLabel={t('lists.addFigure')} make={() => ({ value: '', label: empty })}
                onChange={(items) => edit((d) => { d.figures = items; })}
                render={(f, set) => (
                  <div className="grid gap-3 sm:grid-cols-[10rem_1fr]">
                    <TextInput label={t('fields.figureValue')} ltr value={f.value} onChange={(v) => set({ ...f, value: v ?? '' })} />
                    <LocalizedInput label={t('fields.figureLabel')} value={f.label} onChange={(v) => set({ ...f, label: v })} />
                  </div>
                )} />
            </Panel>
          </TabsContent>

          <TabsContent value="brands">
            <Panel title={t('tabs.brands')}>
              <LocalizedInput label={t('fields.title')} value={content.brands.title} onChange={(v) => edit((d) => { d.brands.title = v; })} />
              <Rows items={content.brandItems} max={24} addLabel={t('lists.addBrand')} make={() => ({ name: '', logoId: null, url: null })}
                onChange={(items) => edit((d) => { d.brandItems = items; })}
                render={(b, set) => (
                  <div className="grid gap-3 sm:grid-cols-2">
                    <TextInput label={t('fields.brandName')} value={b.name} onChange={(v) => set({ ...b, name: v ?? '' })} />
                    <TextInput label={t('fields.brandUrl')} ltr value={b.url} onChange={(v) => set({ ...b, url: v })} />
                    <div className="sm:col-span-2"><ImageInput label={t('fields.brandLogo')} compact value={b.logoId} onChange={(id) => set({ ...b, logoId: id })} /></div>
                  </div>
                )} />
            </Panel>
          </TabsContent>

          <TabsContent value="about">
            <Panel title={t('tabs.about')}>
              <LocalizedInput label={t('fields.title')} value={content.about.title} onChange={(v) => edit((d) => { d.about.title = v; })} />
              <LocalizedInput label={t('fields.text')} multiline rows={8} hint={t('fields.paragraphsHint')} value={content.about.text} onChange={(v) => edit((d) => { d.about.text = v; })} />
              <ImageInput label={t('fields.image')} value={content.about.imageId} onChange={(id) => edit((d) => { d.about.imageId = id; })} />
            </Panel>
          </TabsContent>

          <TabsContent value="contact">
            <Panel title={t('tabs.contact')} description={t('fields.contactHint')}>
              <LocalizedInput label={t('fields.title')} value={content.contact.title} onChange={(v) => edit((d) => { d.contact.title = v; })} />
              <LocalizedInput label={t('fields.text')} multiline value={content.contact.text} onChange={(v) => edit((d) => { d.contact.text = v; })} />
              <LocalizedInput label={t('fields.address')} multiline value={content.contact.address} onChange={(v) => edit((d) => { d.contact.address = v; })} />
              <div className="grid gap-4 sm:grid-cols-3">
                <TextInput label={t('fields.phone')} ltr value={content.contact.phone} onChange={(v) => edit((d) => { d.contact.phone = v; })} />
                <TextInput label={t('fields.whatsapp')} hint={t('fields.whatsappHint')} ltr value={content.contact.whatsapp} onChange={(v) => edit((d) => { d.contact.whatsapp = v; })} />
                <TextInput label={t('fields.email')} hint={t('fields.emailHint')} ltr value={content.contact.email} onChange={(v) => edit((d) => { d.contact.email = v; })} />
              </div>
              <LocalizedInput label={t('fields.hours')} value={content.contact.hours} onChange={(v) => edit((d) => { d.contact.hours = v; })} />
              <TextInput label={t('fields.mapsUrl')} ltr value={content.contact.mapsUrl} onChange={(v) => edit((d) => { d.contact.mapsUrl = v; })} />
              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {(['facebook', 'instagram', 'linkedin', 'youtube', 'tiktok', 'x'] as const).map((k) => (
                  <TextInput key={k} label={t(`networks.${k}`)} ltr value={content.contact.social[k]} onChange={(v) => edit((d) => { d.contact.social[k] = v; })} />
                ))}
              </div>
            </Panel>
          </TabsContent>

          <TabsContent value="seo">
            <Panel title={t('tabs.seo')} description={t('fields.seoHint')}>
              <LocalizedInput label={t('fields.seoTitle')} max={70} value={content.seo.title} onChange={(v) => edit((d) => { d.seo.title = v; })} />
              <LocalizedInput label={t('fields.seoDescription')} max={300} multiline value={content.seo.description} onChange={(v) => edit((d) => { d.seo.description = v; })} />
              <ImageInput label={t('fields.seoImage')} hint={t('fields.seoImageHint')} value={content.seo.imageId} onChange={(id) => edit((d) => { d.seo.imageId = id; })} />
            </Panel>
          </TabsContent>
        </Tabs>
      </div>
    </>
  );
}

function Panel({ title, description, children }: { title: string; description?: string; children: React.ReactNode }) {
  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">{title}</CardTitle>
        {description && <CardDescription>{description}</CardDescription>}
      </CardHeader>
      <CardContent className="grid gap-5">{children}</CardContent>
    </Card>
  );
}

/** Order and switches of the page sections; header and footer are always shown. */
function SectionsEditor({ content, edit }: { content: ShowcaseContent; edit: (fn: (d: ShowcaseContent) => void) => void }) {
  const t = useTranslations('settings.showcase');
  const move = (index: number, delta: number) => edit((d) => {
    const [item] = d.sections.splice(index, 1);
    d.sections.splice(index + delta, 0, item!);
  });
  return (
    <Panel title={t('tabs.sections')} description={t('sectionsHint')}>
      <ol className="divide-y rounded-lg border">
        {content.sections.map((s, i) => (
          <li key={s.key} className="flex items-center gap-3 px-4 py-3">
            <span className="text-muted-foreground w-5 text-xs tabular-nums">{i + 1}</span>
            <Switch id={`section-${s.key}`} checked={s.enabled} onCheckedChange={(v) => edit((d) => { d.sections[i]!.enabled = v; })} />
            <Label htmlFor={`section-${s.key}`} className="flex-1">{t(`sections.${s.key as SectionKey}`)}</Label>
            <Button type="button" variant="ghost" size="icon-sm" disabled={i === 0} onClick={() => move(i, -1)} aria-label={t('moveUp')}><ArrowUp className="size-4" /></Button>
            <Button type="button" variant="ghost" size="icon-sm" disabled={i === content.sections.length - 1} onClick={() => move(i, 1)} aria-label={t('moveDown')}><ArrowDown className="size-4" /></Button>
          </li>
        ))}
      </ol>
    </Panel>
  );
}

function TextInput({ label, hint, value, onChange, ltr }: { label: string; hint?: string; value?: string | null; onChange: (v: string | null) => void; ltr?: boolean }) {
  const id = useId();
  return (
    <div className="grid gap-1.5">
      <Label htmlFor={id}>{label}</Label>
      <Input id={id} dir={ltr ? 'ltr' : undefined} value={value ?? ''} onChange={(e) => onChange(e.target.value === '' ? null : e.target.value)} />
      {hint && <p className="text-muted-foreground text-xs">{hint}</p>}
    </div>
  );
}

/** Same text in French and in Arabic, side by side (the Arabic field is right-to-left). */
function LocalizedInput({ label, value, onChange, multiline, rows = 3, hint, max }: {
  label: string; value: Localized; onChange: (v: Localized) => void; multiline?: boolean; rows?: number; hint?: string; max?: number;
}) {
  const t = useTranslations('settings.showcase');
  const id = useId();
  const field = (lang: 'fr' | 'ar') => {
    const props = {
      id: `${id}-${lang}`, dir: lang === 'ar' ? 'rtl' : 'ltr', lang, maxLength: max, value: value[lang] ?? '',
      onChange: (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => onChange({ ...value, [lang]: e.target.value }),
    } as const;
    return (
      <div className="grid gap-1">
        <Label htmlFor={`${id}-${lang}`} className="text-muted-foreground text-xs font-normal">{t(`lang.${lang}`)}</Label>
        {multiline ? <Textarea rows={rows} {...props} /> : <Input {...props} />}
      </div>
    );
  };
  return (
    <fieldset className="grid gap-2">
      <legend className="mb-1 text-sm font-medium">{label}</legend>
      <div className="grid gap-3 md:grid-cols-2">{field('fr')}{field('ar')}</div>
      {hint && <p className="text-muted-foreground text-xs">{hint}</p>}
    </fieldset>
  );
}

function IntroInputs({ block, onChange }: { block: { title: Localized; text: Localized }; onChange: (b: { title: Localized; text: Localized }) => void }) {
  const t = useTranslations('settings.showcase');
  return (
    <>
      <LocalizedInput label={t('fields.title')} value={block.title} onChange={(v) => onChange({ ...block, title: v })} />
      <LocalizedInput label={t('fields.intro')} multiline rows={2} value={block.text} onChange={(v) => onChange({ ...block, text: v })} />
    </>
  );
}

/** Editable list: add, remove, reorder. */
function Rows<T>({ items, onChange, render, make, max, addLabel }: {
  items: T[]; onChange: (items: T[]) => void; render: (item: T, set: (item: T) => void) => React.ReactNode; make: () => T; max: number; addLabel: string;
}) {
  const t = useTranslations('settings.showcase');
  const set = (i: number, item: T) => onChange(items.map((x, j) => (j === i ? item : x)));
  const move = (i: number, delta: number) => {
    const next = [...items];
    const [item] = next.splice(i, 1);
    next.splice(i + delta, 0, item!);
    onChange(next);
  };
  return (
    <div className="grid gap-3">
      {items.map((item, i) => (
        <div key={i} className="bg-muted/30 grid gap-3 rounded-lg border p-4">
          <div className="flex items-center justify-between">
            <span className="text-muted-foreground text-xs font-medium tabular-nums">{t('item', { n: i + 1 })}</span>
            <div className="flex gap-1">
              <Button type="button" variant="ghost" size="icon-sm" disabled={i === 0} onClick={() => move(i, -1)} aria-label={t('moveUp')}><ArrowUp className="size-4" /></Button>
              <Button type="button" variant="ghost" size="icon-sm" disabled={i === items.length - 1} onClick={() => move(i, 1)} aria-label={t('moveDown')}><ArrowDown className="size-4" /></Button>
              <Button type="button" variant="ghost" size="icon-sm" className="text-destructive" onClick={() => onChange(items.filter((_, j) => j !== i))} aria-label={t('remove')}><Trash2 className="size-4" /></Button>
            </div>
          </div>
          {render(item, (next) => set(i, next))}
        </div>
      ))}
      {items.length < max && (
        <Button type="button" variant="outline" className="w-fit" onClick={() => onChange([...items, make()])}><Plus className="size-4" />{addLabel}</Button>
      )}
    </div>
  );
}

function CardList({ items, onChange, withImage, icons, addLabel }: { items: CardItem[]; onChange: (items: CardItem[]) => void; withImage?: boolean; icons?: string[]; addLabel: string }) {
  const t = useTranslations('settings.showcase');
  return (
    <Rows items={items} onChange={onChange} max={12} addLabel={addLabel} make={() => ({ title: empty, text: empty, imageId: null, icon: icons?.[0] ?? null })}
      render={(c, set) => (
        <>
          <LocalizedInput label={t('fields.title')} value={c.title} onChange={(v) => set({ ...c, title: v })} />
          <LocalizedInput label={t('fields.line')} value={c.text} onChange={(v) => set({ ...c, text: v })} />
          {icons && (
            <div className="grid max-w-xs gap-1.5">
              <Label>{t('fields.icon')}</Label>
              <Select value={c.icon ?? icons[0]} onValueChange={(v) => set({ ...c, icon: v })}>
                <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
                <SelectContent>{icons.map((i) => <SelectItem key={i} value={i}>{t(`icons.${i}`)}</SelectItem>)}</SelectContent>
              </Select>
            </div>
          )}
          {withImage && <ImageInput label={t('fields.image')} compact value={c.imageId} onChange={(id) => set({ ...c, imageId: id })} />}
        </>
      )} />
  );
}

/** Upload of a public site image (JPEG, PNG, WebP, 4 MB), previewed, replaceable, removable. */
function ImageInput({ label, hint, value, onChange, compact }: { label: string; hint?: string; value?: string | null; onChange: (id: string | null) => void; compact?: boolean }) {
  const t = useTranslations('settings.showcase');
  const onError = useApiErrorHandler();
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);

  const upload = async (file: File) => {
    if (!IMAGE_TYPES.includes(file.type)) return toast.error(t('image.type'));
    if (file.size > IMAGE_MAX_BYTES) return toast.error(t('image.size'));
    setBusy(true);
    try {
      const form = new FormData();
      form.append('file', file);
      onChange((await api.post<{ id: string }>('/settings/showcase/images', form)).id);
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  };

  return (
    <div className="grid gap-1.5">
      <Label>{label}</Label>
      <div className="flex flex-wrap items-center gap-4">
        <div className={`site-placeholder flex items-center justify-center overflow-hidden rounded-md ${compact ? 'h-16 w-28' : 'h-28 w-44'}`}>
          {/* eslint-disable-next-line @next/next/no-img-element -- public tenant image served by the API */}
          {value && <img src={publicFileUrl(value)} alt="" className="h-full w-full object-cover" />}
        </div>
        <div className="flex flex-col gap-2">
          <div className="flex flex-wrap gap-2">
            <input ref={input} type="file" accept={IMAGE_TYPES.join(',')} className="hidden" onChange={(e) => e.target.files?.[0] && void upload(e.target.files[0])} />
            <Button type="button" variant="outline" size="sm" disabled={busy} onClick={() => input.current?.click()}>
              {busy ? <Loader2 className="size-4 animate-spin" /> : <ImageUp className="size-4" />}{value ? t('image.replace') : t('image.upload')}
            </Button>
            {value && <Button type="button" variant="outline" size="sm" className="text-destructive" onClick={() => onChange(null)}><Trash2 className="size-4" />{t('image.remove')}</Button>}
          </div>
          <p className="text-muted-foreground text-xs">{hint ?? t('image.hint')}</p>
        </div>
      </div>
    </div>
  );
}
