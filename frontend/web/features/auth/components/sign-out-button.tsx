"use client";

import { LogOut } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { useRouter } from "@/i18n/navigation";
import { browserApi } from "@/services/api/browser-client";

type SignOutButtonProps = {
  /** "device": this login only. "everywhere": every device, effective immediately. */
  scope?: "device" | "everywhere";
  variant?: "ghost" | "outline" | "onDark";
};

/** Asks the API to end the session; the API clears the httpOnly cookies. */
export function SignOutButton({ scope = "device", variant = "ghost" }: SignOutButtonProps) {
  const t = useTranslations();
  const router = useRouter();
  const [pending, setPending] = useState(false);

  async function signOut() {
    setPending(true);
    try {
      await browserApi.POST(scope === "everywhere" ? "/api/v1/auth/logout-all" : "/api/v1/auth/logout");
    } finally {
      // Even if the call fails, leave the signed-in area; the server state is the source of truth.
      router.replace("/");
      router.refresh();
      setPending(false);
    }
  }

  return (
    <Button variant={variant} size="sm" loading={pending} onClick={signOut}>
      {!pending && <LogOut className="size-4" aria-hidden="true" />}
      {scope === "everywhere" ? t("auth.account.signOutEverywhere") : t("layout.signOut")}
    </Button>
  );
}
