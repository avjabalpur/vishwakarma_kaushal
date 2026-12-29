"use client";

import { Lock, Plus, Trash2 } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { ConfirmButton } from "@/components/shared/confirm-button";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { permissionKey, SUPER_ADMIN_ROLE } from "../lib/access";
import type { PermissionDto, RoleDto } from "../types/admin";

export function RolesManager({ roles, permissions }: { roles: RoleDto[]; permissions: PermissionDto[] }) {
  return (
    <div className="flex flex-col gap-6">
      {roles.map((role) => (
        <RoleCard key={role.code} role={role} permissions={permissions} />
      ))}
      <CreateRoleForm permissions={permissions} />
    </div>
  );
}

function usePermissionLabel() {
  const t = useTranslations("admin.permissions");
  return (p: PermissionDto) =>
    t.has(permissionKey(p.code) as never) ? t(permissionKey(p.code) as never) : p.description;
}

function PermissionChecklist({
  permissions,
  selected,
  onToggle,
  locked = false,
}: {
  permissions: PermissionDto[];
  selected: string[];
  onToggle: (code: string) => void;
  locked?: boolean;
}) {
  const t = useTranslations("admin.roles");
  const label = usePermissionLabel();
  return (
    <div className="grid gap-2 sm:grid-cols-2">
      {permissions.map((p) => (
        <label
          key={p.code}
          className="flex items-start gap-2 rounded-lg p-2 text-sm has-enabled:cursor-pointer has-enabled:hover:bg-background"
        >
          <input
            type="checkbox"
            className="mt-0.5 size-4 accent-primary"
            checked={selected.includes(p.code)}
            disabled={locked || p.reserved}
            onChange={() => onToggle(p.code)}
          />
          <span className="flex flex-col">
            <span>{label(p)}</span>
            <code className="text-xs text-muted-foreground">{p.code}</code>
            {p.reserved && !locked && (
              <span className="text-xs text-muted-foreground">{t("superAdminOnly")}</span>
            )}
          </span>
        </label>
      ))}
    </div>
  );
}

function RoleCard({ role, permissions }: { role: RoleDto; permissions: PermissionDto[] }) {
  const t = useTranslations("admin.roles");
  const tCommon = useTranslations("common");
  const [selected, setSelected] = useState<string[]>(role.permissions);
  const [saved, setSaved] = useState(false);
  const locked = role.code === SUPER_ADMIN_ROLE;
  const save = useMutation();
  const remove = useMutation();
  const toggle = (code: string) => {
    setSaved(false);
    setSelected((list) => (list.includes(code) ? list.filter((c) => c !== code) : [...list, code]));
  };

  return (
    <Card className="flex flex-col gap-4 p-5">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex min-w-0 flex-col wrap-anywhere">
          <h2 className="flex flex-wrap items-center gap-2 text-lg font-bold">
            {role.name}
            {role.isSystem && (
              <Badge>
                <Lock className="size-3" aria-hidden="true" />
                {t("system")}
              </Badge>
            )}
          </h2>
          <p className="text-sm text-muted-foreground">
            <code>{role.code}</code> · {t("users", { count: Number(role.userCount) })}
          </p>
        </div>
        {!role.isSystem && (
          <ConfirmButton
            question={t("deleteConfirm", { name: role.name })}
            confirmLabel={t("deleteRole")}
            pending={remove.pending}
            onConfirm={() =>
              remove.run(() =>
                browserApi.DELETE("/api/v1/admin/roles/{code}", { params: { path: { code: role.code } } }),
              )
            }
          >
            <Trash2 className="size-4" aria-hidden="true" />
            {t("deleteRole")}
          </ConfirmButton>
        )}
      </div>
      {locked && <p className="text-sm text-muted-foreground">{t("superAdminLocked")}</p>}
      <PermissionChecklist permissions={permissions} selected={selected} onToggle={toggle} locked={locked} />
      {(save.error || remove.error) && <FormMessage tone="error">{save.error ?? remove.error}</FormMessage>}
      {saved && <FormMessage tone="success">{tCommon("saved")}</FormMessage>}
      {!locked && (
        <Button
          className="self-start"
          loading={save.pending}
          onClick={() =>
            save.run(
              () =>
                browserApi.PUT("/api/v1/admin/roles/{code}/permissions", {
                  params: { path: { code: role.code } },
                  body: { permissions: selected },
                }),
              { onSuccess: () => setSaved(true) },
            )
          }
        >
          {t("savePermissions")}
        </Button>
      )}
    </Card>
  );
}

function CreateRoleForm({ permissions }: { permissions: PermissionDto[] }) {
  const t = useTranslations("admin.roles");
  const [code, setCode] = useState("");
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [selected, setSelected] = useState<string[]>([]);
  const { run, pending, error } = useMutation();

  return (
    <Card className="flex flex-col gap-4 p-5">
      <h2 className="flex items-center gap-2 text-lg font-bold">
        <Plus className="size-5" aria-hidden="true" />
        {t("createTitle")}
      </h2>
      <form
        className="flex flex-col gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void run(
            () =>
              browserApi.POST("/api/v1/admin/roles", {
                body: { code, name, description, permissions: selected },
              }),
            {
              onSuccess: () => {
                setCode("");
                setName("");
                setDescription("");
                setSelected([]);
              },
            },
          );
        }}
      >
        <div className="grid gap-4 sm:grid-cols-2">
          <Input
            label={t("code")}
            hint={t("codeHint")}
            maxLength={60}
            value={code}
            onChange={(e) => setCode(e.target.value)}
            required
          />
          <Input
            label={t("name")}
            maxLength={60}
            value={name}
            onChange={(e) => setName(e.target.value)}
            required
          />
        </div>
        <Input
          label={t("roleDescription")}
          maxLength={500}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
        />
        <PermissionChecklist
          permissions={permissions}
          selected={selected}
          onToggle={(c) => setSelected((l) => (l.includes(c) ? l.filter((x) => x !== c) : [...l, c]))}
        />
        {error && <FormMessage tone="error">{error}</FormMessage>}
        <Button type="submit" loading={pending} className="self-start">
          {t("create")}
        </Button>
      </form>
    </Card>
  );
}
