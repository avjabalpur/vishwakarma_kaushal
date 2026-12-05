"use client";

import { Ban, CircleCheck } from "lucide-react";
import { useTranslations } from "next-intl";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

export function UserStatusActions({ userId, status }: { userId: string; status: string }) {
  const t = useTranslations("admin.user");
  const { run, pending, error } = useMutation();
  const blocked = status === "blocked";

  return (
    <div className="flex flex-col gap-3">
      {!blocked && <p className="text-sm text-muted-foreground">{t("blockHelp")}</p>}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button
        variant="outline"
        loading={pending}
        className={blocked ? "self-start" : "self-start text-danger"}
        onClick={() =>
          run(() =>
            blocked
              ? browserApi.POST("/api/v1/admin/users/{id}/unblock", { params: { path: { id: userId } } })
              : browserApi.POST("/api/v1/admin/users/{id}/block", { params: { path: { id: userId } } }),
          )
        }
      >
        {blocked ? (
          <CircleCheck className="size-4" aria-hidden="true" />
        ) : (
          <Ban className="size-4" aria-hidden="true" />
        )}
        {blocked ? t("unblock") : t("block")}
      </Button>
    </div>
  );
}
