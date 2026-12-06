"use client";

import { useState } from "react";
import { useRouter } from "@/i18n/navigation";
import { browserApi } from "@/services/api/browser-client";

/** Ends the session ("device": this login, "everywhere": every device). The API clears the httpOnly cookies. */
export function useSignOut(scope: "device" | "everywhere" = "device") {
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

  return { signOut, pending };
}
