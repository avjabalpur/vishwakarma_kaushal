"use client";

import { CloudOff } from "lucide-react";
import { useTranslations } from "next-intl";
import { useEffect } from "react";
import { Button } from "@/components/ui/button";
import { EmptyState } from "./empty-state";

/** What an area's error.tsx shows when a page could not be loaded, usually because the API did not answer. */
export function ErrorMessage({ error, retry }: { error: unknown; retry: () => void }) {
  const t = useTranslations("common");
  useEffect(() => console.error(error), [error]);
  return (
    <div role="alert">
      <EmptyState
        icon={<CloudOff />}
        title={t("loadFailed.title")}
        titleAs="h1"
        text={t("loadFailed.text")}
        action={<Button onClick={retry}>{t("tryAgain")}</Button>}
      />
    </div>
  );
}
