'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { KeyRound, Pencil, Plus, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { useConfirm } from '@/components/data/confirm';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { SelectField, SwitchField, TextField } from '@/components/forms/fields';
import { FormDialog } from '@/components/forms/form-dialog';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { FormField, FormItem, FormLabel } from '@/components/ui/form';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useCrud } from '@/hooks/use-crud';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';
import { passwordSchema } from '@/lib/validation';

type User = { id: string; email: string; fullName: string; isActive: boolean; preferredLocale: string; lastLoginAt: string | null; roleIds: string[]; roleNames: string[] };
type Role = { id: string; name: string; description: string | null; isSystem: boolean; permissions: string[]; userCount: number };

const LOCALES = [{ value: 'fr', label: 'Français' }, { value: 'ar', label: 'العربية' }, { value: 'en', label: 'English' }];

/** Seeded system roles carry a stable English name: show it translated, custom roles as typed. */
function useRoleLabel() {
  const t = useTranslations('settings.users.roleNames');
  return (name: string) => (t.has(name) ? t(name) : name);
}

export default function UsersPage() {
  const t = useTranslations('settings.users');
  return (
    <>
      <PageHeader title={t('title')} />
      <Tabs defaultValue="users">
        <TabsList>
          <TabsTrigger value="users">{t('tabs.users')}</TabsTrigger>
          <TabsTrigger value="roles">{t('tabs.roles')}</TabsTrigger>
        </TabsList>
        <TabsContent value="users"><Users /></TabsContent>
        <TabsContent value="roles"><Roles /></TabsContent>
      </Tabs>
    </>
  );
}

function RoleChecks({ control, roles }: { control: never; roles: Role[] }) {
  const t = useTranslations('settings.users');
  const roleLabel = useRoleLabel();
  return (
    <FormField control={control} name="roleIds" render={({ field }) => (
      <FormItem>
        <FormLabel>{t('roles')}</FormLabel>
        <div className="grid grid-cols-2 gap-2">
          {roles.map((role) => {
            const value: string[] = field.value ?? [];
            return (
              <label key={role.id} className="flex items-center gap-2 text-sm">
                <Checkbox checked={value.includes(role.id)} onCheckedChange={(c) => field.onChange(c ? [...value, role.id] : value.filter((v) => v !== role.id))} />
                {roleLabel(role.name)}
              </label>
            );
          })}
        </div>
      </FormItem>
    )} />
  );
}

const userSchema = z.object({
  email: z.string().email('email'), fullName: z.string().min(1, 'required'), password: z.string().optional().refine((v) => !v || passwordSchema.safeParse(v).success, 'passwordPolicy'),
  preferredLocale: z.string(), isActive: z.boolean(), roleIds: z.array(z.string()),
});

function Users() {
  const t = useTranslations('settings.users');
  const tc = useTranslations('common');
  const roleLabel = useRoleLabel();
  const fmt = useFormat();
  const manage = useCan()('Users.Manage');
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: ['/users', params], queryFn: () => api.get<Paged<User>>('/users', params) });
  const { data: roles = [] } = useQuery({ queryKey: ['/roles'], queryFn: () => api.get<Role[]>('/roles') });
  const { save, onError } = useCrud<unknown>('/users');
  const [editing, setEditing] = useState<User | null | undefined>(undefined);
  const [resetting, setResetting] = useState<User | null>(null);
  const form = useForm({ resolver: zodResolver(userSchema) });
  const pwForm = useForm({ resolver: zodResolver(z.object({ password: passwordSchema })), defaultValues: { password: '' } });

  const open = (u: User | null) => {
    form.reset({ email: u?.email ?? '', fullName: u?.fullName ?? '', password: '', preferredLocale: u?.preferredLocale ?? 'fr', isActive: u?.isActive ?? true, roleIds: u?.roleIds ?? [] });
    setEditing(u);
  };

  const columns: ColumnDef<User, unknown>[] = [
    { accessorKey: 'fullName', header: tc('name'), cell: ({ row }) => (
      <div><div className="font-medium">{row.original.fullName}</div><div className="text-muted-foreground text-xs" dir="ltr">{row.original.email}</div></div>
    ) },
    { accessorKey: 'roleNames', header: t('roles'), cell: ({ row }) => <div className="flex flex-wrap gap-1">{row.original.roleNames.map((r) => <StatusBadge key={r} tone="info">{roleLabel(r)}</StatusBadge>)}</div> },
    { accessorKey: 'lastLoginAt', header: t('lastLogin'), cell: ({ row }) => fmt.dateTime(row.original.lastLoginAt) },
    { accessorKey: 'isActive', header: tc('status'), cell: ({ row }) => <StatusBadge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? tc('active') : tc('inactive')}</StatusBadge> },
    { id: 'a', header: '', cell: ({ row }) => manage && (
      <div className="flex justify-end gap-1">
        <Button variant="ghost" size="icon" className="size-8" onClick={() => open(row.original)} aria-label={tc('edit')}><Pencil className="size-4" /></Button>
        <Button variant="ghost" size="icon" className="size-8" onClick={() => { pwForm.reset({ password: '' }); setResetting(row.original); }} aria-label={t('resetPassword')}><KeyRound className="size-4" /></Button>
      </div>
    ) },
  ];

  return (
    <>
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={manage && <Button size="sm" className="ms-auto" onClick={() => open(null)}><Plus className="size-4" />{t('newUser')}</Button>} />
      <FormDialog open={editing !== undefined} onOpenChange={(o) => !o && setEditing(undefined)} title={editing ? editing.fullName : t('newUser')} form={form}
        onSubmit={async (v) => {
          try {
            await save.mutateAsync({ id: editing?.id, body: editing ? { fullName: v.fullName, isActive: v.isActive, preferredLocale: v.preferredLocale, roleIds: v.roleIds } : v });
            setEditing(undefined);
          } catch (e) { onError(e, form); }
        }}>
        <TextField control={form.control} name="email" required label={t('email')} ltr disabled={!!editing} />
        <TextField control={form.control} name="fullName" required label={tc('name')} />
        {!editing && <TextField control={form.control} name="password" required label={t('password')} type="password" ltr />}
        <SelectField control={form.control} name="preferredLocale" label={t('language')} options={LOCALES} />
        {editing && <SwitchField control={form.control} name="isActive" label={tc('active')} />}
        <RoleChecks control={form.control as never} roles={roles} />
      </FormDialog>
      <FormDialog open={!!resetting} onOpenChange={(o) => !o && setResetting(null)} title={t('resetPassword')} description={resetting?.email} form={pwForm}
        onSubmit={async (v) => {
          try { await api.put(`/users/${resetting!.id}/password`, v); toast.success(tc('saved')); setResetting(null); } catch (e) { onError(e, pwForm); }
        }}>
        <TextField control={pwForm.control} name="password" required label={t('password')} type="password" ltr />
      </FormDialog>
    </>
  );
}

const roleSchema = z.object({ name: z.string().min(1, 'required'), description: z.string().optional().nullable(), permissions: z.array(z.string()) });

function Roles() {
  const t = useTranslations('settings.users');
  const roleLabel = useRoleLabel();
  const tp = useTranslations('permissions');
  const tc = useTranslations('common');
  const manage = useCan()('Users.ManageRoles');
  const confirm = useConfirm();
  const { data: roles = [], isLoading } = useQuery({ queryKey: ['/roles'], queryFn: () => api.get<Role[]>('/roles') });
  const { data: all = [] } = useQuery({ queryKey: ['/roles/permissions'], queryFn: () => api.get<string[]>('/roles/permissions') });
  const { save, remove, onError } = useCrud<z.infer<typeof roleSchema>>('/roles');
  const [editing, setEditing] = useState<Role | null | undefined>(undefined);
  const form = useForm({ resolver: zodResolver(roleSchema) });
  const modules = [...new Set(all.map((p) => p.split('.')[0]!))];

  const columns: ColumnDef<Role, unknown>[] = [
    { accessorKey: 'name', header: tc('name'), cell: ({ row }) => <span className="font-medium">{roleLabel(row.original.name)}</span> },
    { id: 'p', header: t('permissions'), cell: ({ row }) => (row.original.isSystem ? <StatusBadge tone="success">{t('allPermissions')}</StatusBadge> : row.original.permissions.length) },
    { accessorKey: 'userCount', header: t('tabs.users'), meta: { align: 'end' } },
    { id: 'a', header: '', cell: ({ row }) => manage && !row.original.isSystem && (
      <div className="flex justify-end gap-1">
        <Button variant="ghost" size="icon" className="size-8" onClick={() => { form.reset(row.original); setEditing(row.original); }} aria-label={tc('edit')}><Pencil className="size-4" /></Button>
        <Button variant="ghost" size="icon" className="text-destructive size-8" aria-label={tc('delete')}
          onClick={async () => { if (await confirm({ title: tc('confirmDelete'), destructive: true })) remove.mutate(row.original.id); }}><Trash2 className="size-4" /></Button>
      </div>
    ) },
  ];

  return (
    <>
      <DataTable columns={columns} data={roles} loading={isLoading}
        toolbar={manage && <Button size="sm" className="ms-auto" onClick={() => { form.reset({ name: '', description: '', permissions: [] }); setEditing(null); }}><Plus className="size-4" />{t('newRole')}</Button>} />
      <FormDialog wide open={editing !== undefined} onOpenChange={(o) => !o && setEditing(undefined)} title={editing ? roleLabel(editing.name) : t('newRole')} form={form}
        onSubmit={async (v) => { try { await save.mutateAsync({ id: editing?.id, body: v }); setEditing(undefined); } catch (e) { onError(e, form); } }}>
        <TextField control={form.control} name="name" required label={tc('name')} />
        <FormField control={form.control} name="permissions" render={({ field }) => {
          const value: string[] = field.value ?? [];
          return (
            <div className="grid gap-3 sm:grid-cols-2">
              {modules.map((module) => (
                <div key={module} className="rounded-lg border p-3">
                  <div className="mb-2 text-sm font-semibold">{tp(`modules.${module}`)}</div>
                  <div className="flex flex-col gap-1.5">
                    {all.filter((p) => p.startsWith(module + '.')).map((p) => (
                      <label key={p} className="flex items-center gap-2 text-sm">
                        <Checkbox checked={value.includes(p)} onCheckedChange={(c) => field.onChange(c ? [...value, p] : value.filter((x) => x !== p))} />
                        {tp(`actions.${p.replace('.', '_')}`)}
                      </label>
                    ))}
                  </div>
                </div>
              ))}
            </div>
          );
        }} />
      </FormDialog>
    </>
  );
}
