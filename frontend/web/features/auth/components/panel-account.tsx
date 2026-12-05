import { CircleUserRound } from "lucide-react";
import { formatIndianPhone } from "@/lib/format-phone";
import { getCurrentUser } from "../queries/get-current-user";
import { SignOutButton } from "./sign-out-button";

/** Signed-in user + sign out, styled for the dark panel sidebar. Reads the session: render inside <Suspense>. */
export async function PanelAccount() {
  const user = await getCurrentUser();
  if (!user) return null;

  return (
    <div className="flex flex-col gap-1">
      <p className="flex items-center gap-2 px-3 text-sm text-white/80">
        <CircleUserRound className="size-4 shrink-0" aria-hidden="true" />
        <span className="truncate">{user.displayName ?? formatIndianPhone(user.phone)}</span>
      </p>
      <SignOutButton variant="onDark" />
    </div>
  );
}
