'use client';

import { Eye, EyeOff } from 'lucide-react';
import { useTranslations } from 'next-intl';
import * as React from 'react';
import { cn } from '@/lib/utils';
import { Input } from './input';

/**
 * Password field with an eye button to show or hide what was typed. Every prop goes to the input itself, so form
 * labels, ids and aria attributes from FormControl keep pointing at it. The wrapper takes the input's direction so
 * the button sits at the end of the text in both French and Arabic pages.
 */
function PasswordInput({ className, dir, disabled, ...props }: Omit<React.ComponentProps<'input'>, 'type'>) {
  const t = useTranslations('common');
  const [visible, setVisible] = React.useState(false);
  return (
    <div className="relative" dir={dir}>
      <Input {...props} dir={dir} disabled={disabled} type={visible ? 'text' : 'password'} className={cn('pe-10', className)} />
      <button
        type="button"
        onClick={() => setVisible((v) => !v)}
        disabled={disabled}
        aria-label={t(visible ? 'hidePassword' : 'showPassword')}
        aria-pressed={visible}
        title={t(visible ? 'hidePassword' : 'showPassword')}
        className="text-muted-foreground hover:text-foreground focus-visible:ring-ring/50 absolute inset-y-0 end-0 grid w-10 place-items-center rounded-e-md outline-none focus-visible:ring-[3px]"
      >
        {visible ? <EyeOff className="size-4" aria-hidden /> : <Eye className="size-4" aria-hidden />}
      </button>
    </div>
  );
}

export { PasswordInput };
