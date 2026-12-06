"use client";

import { LogOut } from "lucide-react";
import { useTranslations } from "next-intl";
import { Button } from "@/components/ui/button";
import { useSignOut } from "../hooks/use-sign-out";

type SignOutButtonProps = {
  /** "device": this login only. "everywhere": every device, effective immediately. */
  scope?: "device" | "everywhere";
  variant?: "ghost" | "outline" | "onDark";
};

export function SignOutButton({ scope = "device", variant = "ghost" }: SignOutButtonProps) {
  const t = useTranslations();
  const { signOut, pending } = useSignOut(scope);

  return (
    <Button variant={variant} size="sm" loading={pending} onClick={signOut}>
      {!pending && <LogOut className="size-4" aria-hidden="true" />}
      {scope === "everywhere" ? t("auth.account.signOutEverywhere") : t("layout.signOut")}
    </Button>
  );
}
