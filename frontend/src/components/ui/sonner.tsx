'use client';

import {
  CircleCheckIcon,
  InfoIcon,
  Loader2Icon,
  OctagonXIcon,
  TriangleAlertIcon,
} from 'lucide-react';
import { useTheme } from 'next-themes';
import { Toaster as Sonner, type ToasterProps } from 'sonner';

const tint = (token: string) => ({
  bg: `color-mix(in oklab, var(--${token}) 14%, var(--popover))`,
  border: `color-mix(in oklab, var(--${token}) 55%, var(--popover))`,
  text: 'var(--popover-foreground)',
});

const success = tint('success');
const warning = tint('warning');
const error = tint('destructive');
const info = tint('primary');

const Toaster = ({ ...props }: ToasterProps) => {
  const { theme = 'light' } = useTheme();

  return (
    <Sonner
      theme={theme as ToasterProps['theme']}
      className="toaster group"
      richColors
      icons={{
        success: <CircleCheckIcon className="size-5" style={{ color: 'var(--success)' }} />,
        info: <InfoIcon className="size-5" style={{ color: 'var(--primary)' }} />,
        warning: <TriangleAlertIcon className="size-5" style={{ color: 'var(--warning)' }} />,
        error: <OctagonXIcon className="size-5" style={{ color: 'var(--destructive)' }} />,
        loading: <Loader2Icon className="size-5 animate-spin" />,
      }}
      toastOptions={{
        classNames: {
          toast: 'gap-3! px-4! py-3.5! text-[15px]! border-s-4!',
          title: 'font-medium! leading-snug!',
          description: 'text-sm!',
        },
      }}
      style={
        {
          '--width': '400px',
          '--normal-bg': 'var(--popover)',
          '--normal-text': 'var(--popover-foreground)',
          '--normal-border': 'var(--border)',
          '--success-bg': success.bg,
          '--success-border': success.border,
          '--success-text': success.text,
          '--warning-bg': warning.bg,
          '--warning-border': warning.border,
          '--warning-text': warning.text,
          '--error-bg': error.bg,
          '--error-border': error.border,
          '--error-text': error.text,
          '--info-bg': info.bg,
          '--info-border': info.border,
          '--info-text': info.text,
          '--border-radius': 'var(--radius)',
        } as React.CSSProperties
      }
      {...props}
    />
  );
};

export { Toaster };
