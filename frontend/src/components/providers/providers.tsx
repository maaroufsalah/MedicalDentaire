'use client';

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { ThemeProvider } from 'next-themes';
import { useState } from 'react';
import { ConfirmProvider } from '@/components/data/confirm';
import { Toaster } from '@/components/ui/sonner';
import { TooltipProvider } from '@/components/ui/tooltip';
import { ApiError } from '@/lib/api-client';

export function Providers({ children, dir }: { children: React.ReactNode; dir: 'ltr' | 'rtl' }) {
  const [client] = useState(
    () =>
      new QueryClient({
        defaultOptions: {
          queries: {
            staleTime: 30_000,
            refetchOnWindowFocus: false,
            // Never retry business errors (403, 404, validation): only transient failures.
            retry: (count, error) => !(error instanceof ApiError && error.status < 500) && count < 3,
          },
        },
      }),
  );

  return (
    <ThemeProvider attribute="class" defaultTheme="system" enableSystem disableTransitionOnChange>
      <QueryClientProvider client={client}>
        <TooltipProvider delayDuration={300}>
          <ConfirmProvider>{children}</ConfirmProvider>
          <Toaster position={dir === 'rtl' ? 'bottom-left' : 'bottom-right'} dir={dir} />
        </TooltipProvider>
      </QueryClientProvider>
    </ThemeProvider>
  );
}
