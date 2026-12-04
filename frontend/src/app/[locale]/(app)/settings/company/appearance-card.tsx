'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { PaletteGrid } from '@/components/layout/appearance';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Switch } from '@/components/ui/switch';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { type PaletteId, toPalette } from '@/lib/palettes';

type Appearance = { defaultPalette: string; allowUserPalette: boolean };

/**
 * Paramètres → Société → Identité visuelle: palette of the ERP for everyone who has not picked one, and whether users
 * may pick their own (off: the Apparence button and menu entry disappear). The public site keeps the brand colour.
 */
export function AppearanceCard({ readOnly }: { readOnly: boolean }) {
  const t = useTranslations('settings.appearance');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { data } = useQuery({ queryKey: ['/settings/appearance'], queryFn: () => api.get<Appearance>('/settings/appearance') });
  const [draft, setDraft] = useState<{ palette: PaletteId; allow: boolean } | null>(null);
  const [saving, setSaving] = useState(false);

  const palette = draft?.palette ?? toPalette(data?.defaultPalette);
  const allow = draft?.allow ?? data?.allowUserPalette ?? true;

  const save = async () => {
    setSaving(true);
    try {
      await api.put('/settings/appearance', { defaultPalette: palette, allowUserPalette: allow });
      await queryClient.invalidateQueries({ queryKey: ['/settings/appearance'] });
      await queryClient.invalidateQueries({ queryKey: ['session'] });
      setDraft(null);
      toast.success(t('saved'));
    } catch (error) {
      onError(error);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Card className="lg:col-span-2">
      <CardHeader>
        <CardTitle className="text-base">{t('title')}</CardTitle>
        <p className="text-muted-foreground text-sm">{t('hint')}</p>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        <PaletteGrid value={palette} disabled={readOnly || !data} className="sm:grid-cols-4"
          onSelect={(id) => setDraft({ palette: id, allow })} />
        <label className="flex items-start justify-between gap-4 text-sm">
          <span className="flex flex-col gap-0.5">
            <span className="font-medium">{t('allowUser')}</span>
            <span className="text-muted-foreground text-xs">{t('allowUserHint')}</span>
          </span>
          <Switch checked={allow} disabled={readOnly || !data} onCheckedChange={(checked) => setDraft({ palette, allow: checked })} />
        </label>
        {!readOnly && (
          <div className="flex justify-end">
            <Button type="button" onClick={save} disabled={!draft || saving}>{t('save')}</Button>
          </div>
        )}
      </CardContent>
    </Card>
  );
}
