"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

type UserRolesFormProps = {
  userId: string;
  allRoles: { code: string; name: string; description?: string | null }[];
  currentRoles: string[];
};

export function UserRolesForm({ userId, allRoles, currentRoles }: UserRolesFormProps) {
  const t = useTranslations("admin.user");
  const tCommon = useTranslations("common");
  const [selected, setSelected] = useState<string[]>(currentRoles);
  const [saved, setSaved] = useState(false);
  const { run, pending, error } = useMutation();

  const toggle = (code: string) => {
    setSaved(false);
    setSelected((list) => (list.includes(code) ? list.filter((c) => c !== code) : [...list, code]));
  };

  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/admin/users/{id}/roles", {
              params: { path: { id: userId } },
              body: { roles: selected },
            }),
          { onSuccess: () => setSaved(true) },
        );
      }}
    >
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm text-muted-foreground">{t("rolesHelp")}</legend>
        {allRoles.map((role) => (
          <label
            key={role.code}
            className="flex cursor-pointer items-start gap-3 rounded-lg border border-border p-3 hover:bg-background"
          >
            <input
              type="checkbox"
              className="mt-1 size-4 accent-primary"
              checked={selected.includes(role.code)}
              onChange={() => toggle(role.code)}
            />
            <span className="flex min-w-0 flex-col wrap-anywhere">
              <span className="font-semibold">{role.name}</span>
              {role.description && <span className="text-sm text-muted-foreground">{role.description}</span>}
            </span>
          </label>
        ))}
      </fieldset>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      {saved && <FormMessage tone="success">{tCommon("saved")}</FormMessage>}
      <Button type="submit" loading={pending} className="self-start">
        {t("saveRoles")}
      </Button>
    </form>
  );
}
