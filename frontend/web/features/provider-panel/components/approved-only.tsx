import { Ban } from "lucide-react";
import { getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { buttonVariants } from "@/components/ui/button";
import { Link } from "@/i18n/navigation";
import { getProviderDashboard } from "../queries/get-dashboard";

/**
 * Panel pages about getting new work (dashboard, services, profile, portfolio). A suspended professional is pointed to
 * their bookings instead.
 */
export async function ApprovedOnly({ children }: { children: ReactNode }) {
  const [dashboard, t] = await Promise.all([getProviderDashboard(), getTranslations("providerPanel.gate")]);
  if (dashboard?.profile.status !== "suspended") return children;
  return (
    <EmptyState
      icon={<Ban />}
      title={t("suspendedPageTitle")}
      text={t("suspendedPageText")}
      action={
        <Link href="/provider/bookings" className={buttonVariants({ variant: "primary" })}>
          {t("openBookings")}
        </Link>
      }
    />
  );
}
