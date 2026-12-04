'use client';

import { useQuery } from '@tanstack/react-query';
import { Search } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useState } from 'react';
import { Button } from '@/components/ui/button';
import { CommandDialog, CommandEmpty, CommandGroup, CommandInput, CommandItem, CommandList } from '@/components/ui/command';
import { useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { navigation } from '@/lib/navigation';
import { useCan } from '@/lib/session';

type SearchHit = { kind: 'product' | 'customer' | 'supplier' | 'document'; id: string; label: string; sub?: string; href: string };

/** Ctrl/⌘+K: products by name, SKU or barcode, partners, documents by number, and screens. */
export function GlobalSearch() {
  const t = useTranslations('search');
  const tn = useTranslations('nav');
  const router = useRouter();
  const can = useCan();
  const [open, setOpen] = useState(false);
  const [q, setQ] = useState('');
  const [debounced, setDebounced] = useState('');

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key.toLowerCase() === 'k' && (e.metaKey || e.ctrlKey)) {
        e.preventDefault();
        setOpen((v) => !v);
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, []);

  useEffect(() => {
    const id = setTimeout(() => setDebounced(q.trim()), 200);
    return () => clearTimeout(id);
  }, [q]);

  const { data: hits = [] } = useQuery({
    queryKey: ['search', debounced],
    queryFn: () => api.get<SearchHit[]>('/search', { q: debounced }),
    enabled: open && debounced.length >= 2,
  });

  const screens = navigation.flatMap((s) => s.items).filter((i) => can(i.permission));
  const go = (href: string) => {
    setOpen(false);
    setQ('');
    router.push(href);
  };

  return (
    <>
      <Button variant="outline" className="text-muted-foreground h-9 w-full min-w-0 max-w-md shrink justify-start gap-2 font-normal" onClick={() => setOpen(true)}>
        <Search className="size-4" />
        <span className="truncate">{t('placeholder')}</span>
        <kbd className="bg-muted ms-auto hidden rounded px-1.5 font-mono text-[10px] sm:inline" dir="ltr">Ctrl K</kbd>
      </Button>
      <CommandDialog open={open} onOpenChange={setOpen} title={t('title')} description={t('placeholder')}>
        <CommandInput value={q} onValueChange={setQ} placeholder={t('placeholder')} />
        <CommandList>
          <CommandEmpty>{t('empty')}</CommandEmpty>
          {hits.length > 0 && (
            <CommandGroup heading={t('results')}>
              {hits.map((hit) => (
                <CommandItem key={`${hit.kind}-${hit.id}`} value={`${hit.label} ${hit.sub ?? ''} ${hit.id}`} onSelect={() => go(hit.href)}>
                  <span className="truncate">{hit.label}</span>
                  {hit.sub && <span className="text-muted-foreground ms-auto font-mono text-xs" dir="ltr">{hit.sub}</span>}
                </CommandItem>
              ))}
            </CommandGroup>
          )}
          <CommandGroup heading={t('screens')}>
            {screens.map((item) => (
              <CommandItem key={item.key} value={tn(item.key)} onSelect={() => go(item.href)}>
                <item.icon className="size-4" />
                {tn(item.key)}
              </CommandItem>
            ))}
          </CommandGroup>
        </CommandList>
      </CommandDialog>
    </>
  );
}
