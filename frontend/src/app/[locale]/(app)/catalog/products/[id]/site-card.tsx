'use client';

import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useId, useState } from 'react';
import { toast } from 'sonner';
import { ImagePicker } from '@/components/forms/image-picker';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
import { Label } from '@/components/ui/label';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { revalidateShowcase } from '@/lib/showcase-actions';

/**
 * « Site vitrine » of a product: featured on the public homepage, and its photo (also shown at the POS). Both apply
 * at once, apart from the product form, so they never wait for (nor reset) unsaved edits of the form.
 */
export function ProductSiteCard({ productId, featured, imageFileId }: { productId: string; featured: boolean; imageFileId: string | null }) {
  const t = useTranslations('products.site');
  const id = useId();
  const onError = useApiErrorHandler();
  const queryClient = useQueryClient();
  const [isFeatured, setFeatured] = useState(featured);
  const [image, setImage] = useState(imageFileId);

  // Marked stale without refetching now: a refetch of this product would reset the form being edited.
  const done = async () => {
    await queryClient.invalidateQueries({ queryKey: ['/catalog/products'], refetchType: 'none' });
    await revalidateShowcase();
  };

  const feature = useMutation({
    mutationFn: (value: boolean) => api.put(`/catalog/products/${productId}/site`, { isFeaturedOnSite: value }),
    onSuccess: async (_, value) => {
      setFeatured(value);
      toast.success(value ? t('featuredOn') : t('featuredOff'));
      await done();
    },
    onError: (e) => onError(e),
  });

  const photo = useMutation({
    mutationFn: async (file: File | null) => {
      if (!file) {
        await api.delete(`/catalog/products/${productId}/image`);
        return null;
      }
      const form = new FormData();
      form.append('file', file);
      return (await api.post<{ productId: string; imageFileId: string | null }>(`/catalog/products/${productId}/image`, form)).imageFileId;
    },
    onSuccess: async (fileId) => {
      setImage(fileId);
      toast.success(fileId ? t('photoSaved') : t('photoRemoved'));
      await done();
    },
    onError: (e) => onError(e),
  });

  return (
    <Card>
      <CardHeader><CardTitle className="text-base">{t('title')}</CardTitle></CardHeader>
      <CardContent className="grid gap-4">
        <div className="flex items-start gap-3">
          <Checkbox id={`${id}-featured`} checked={isFeatured} disabled={feature.isPending} onCheckedChange={(v) => feature.mutate(v === true)} className="mt-0.5" />
          <div>
            <Label htmlFor={`${id}-featured`}>{t('featured')}</Label>
            <p className="text-muted-foreground text-xs">{t('featuredHint')}</p>
          </div>
        </div>
        <div className="grid gap-1.5">
          <p className="text-sm font-medium">{t('photo')}</p>
          <ImagePicker value={image} busy={photo.isPending} onPick={(f) => photo.mutate(f)} onRemove={() => photo.mutate(null)} hint={t('photoHint')} />
        </div>
      </CardContent>
    </Card>
  );
}
