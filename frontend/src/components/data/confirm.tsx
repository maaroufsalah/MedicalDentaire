'use client';

import { useTranslations } from 'next-intl';
import { createContext, useCallback, useContext, useRef, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';

type Options = { title: string; description?: string; confirmLabel?: string; destructive?: boolean };
const ConfirmContext = createContext<(options: Options) => Promise<boolean>>(async () => false);

/** `const confirm = useConfirm(); if (await confirm({ title })) ...` — one dialog for the whole app. */
export function ConfirmProvider({ children }: { children: React.ReactNode }) {
  const t = useTranslations('common');
  const [options, setOptions] = useState<Options | null>(null);
  const resolver = useRef<(value: boolean) => void>(() => undefined);

  const confirm = useCallback((o: Options) => {
    setOptions(o);
    return new Promise<boolean>((resolve) => {
      resolver.current = resolve;
    });
  }, []);

  const close = (value: boolean) => {
    resolver.current(value);
    setOptions(null);
  };

  return (
    <ConfirmContext.Provider value={confirm}>
      {children}
      <Dialog open={options !== null} onOpenChange={(open) => !open && close(false)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>{options?.title}</DialogTitle>
            {options?.description && <DialogDescription>{options.description}</DialogDescription>}
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => close(false)}>{t('cancel')}</Button>
            <Button variant={options?.destructive ? 'destructive' : 'default'} onClick={() => close(true)} autoFocus>
              {options?.confirmLabel ?? t('confirm')}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </ConfirmContext.Provider>
  );
}

export const useConfirm = () => useContext(ConfirmContext);
