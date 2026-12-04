'use client';

import { useQueryClient } from '@tanstack/react-query';
import { LogOut, Palette, Volume2, VolumeX } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Button } from '@/components/ui/button';
import {
  DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { api } from '@/lib/api-client';
import { setMuted, useMuted } from '@/lib/scan/feedback';
import { useSession } from '@/lib/session';

/** `onAppearance`: opens the Apparence panel (entry hidden when absent or when the tenant imposes its palette). */
export function UserMenu({ onAppearance }: { onAppearance?: () => void }) {
  const t = useTranslations('shell');
  const tAppearance = useTranslations('appearance');
  const { data: user } = useSession();
  const queryClient = useQueryClient();
  const muted = useMuted();
  const initials = (user?.fullName ?? '?').split(' ').map((p) => p[0]).slice(0, 2).join('').toUpperCase();

  const logout = async () => {
    await api.post('/auth/logout').catch(() => undefined);
    queryClient.clear();
    window.location.assign('/login');
  };

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="icon" className="rounded-full" aria-label={t('account')}>
          <Avatar className="size-8">
            <AvatarFallback className="bg-primary-subtle text-accent-foreground text-xs font-semibold">{initials}</AvatarFallback>
          </Avatar>
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-60">
        <DropdownMenuLabel>
          <div className="truncate text-sm font-medium">{user?.fullName}</div>
          <div className="text-muted-foreground truncate text-xs font-normal" dir="ltr">{user?.email}</div>
          <div className="text-muted-foreground truncate text-xs font-normal">{user?.tenantName}</div>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        {/* Keeps the menu open so the new state is visible; the preference is per device (localStorage). */}
        <DropdownMenuItem onSelect={(e) => { e.preventDefault(); setMuted(!muted); }} role="menuitemcheckbox" aria-checked={!muted}>
          {muted ? <VolumeX className="size-4" /> : <Volume2 className="size-4" />}
          {muted ? t('sound.off') : t('sound.on')}
        </DropdownMenuItem>
        {onAppearance && user?.allowUserPalette !== false && (
          <DropdownMenuItem onSelect={onAppearance}>
            <Palette className="size-4" />
            {tAppearance('title')}
          </DropdownMenuItem>
        )}
        <DropdownMenuSeparator />
        <DropdownMenuItem onSelect={logout}>
          <LogOut className="size-4 rtl:-scale-x-100" />
          {t('logout')}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
