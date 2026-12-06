"use client";

import { useTranslations } from "next-intl";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";

export function MarkAllReadButton() {
  const t = useTranslations("notifications");
  const { run, pending, error } = useMutation();
  return (
    <div className="flex flex-col items-end gap-2">
      <Button
        variant="outline"
        size="sm"
        loading={pending}
        onClick={() => run(() => browserApi.POST("/api/v1/me/notifications/read-all"))}
      >
        {t("markAllRead")}
      </Button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </div>
  );
}

export function MarkReadButton({ id }: { id: string }) {
  const t = useTranslations("notifications");
  const { run, pending } = useMutation();
  return (
    <Button
      variant="ghost"
      size="sm"
      loading={pending}
      onClick={() =>
        run(() => browserApi.POST("/api/v1/me/notifications/{id}/read", { params: { path: { id } } }))
      }
    >
      {t("markRead")}
    </Button>
  );
}
