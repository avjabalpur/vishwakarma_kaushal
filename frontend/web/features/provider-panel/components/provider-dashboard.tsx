import {
  Bell,
  BriefcaseBusiness,
  CalendarCheck,
  CheckCircle2,
  ClipboardList,
  FileText,
  Star,
} from "lucide-react";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { StatCard } from "@/components/shared/stat-card";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { getProviderDashboard } from "../queries/get-dashboard";
import { AvailabilityToggle } from "./availability-toggle";

export async function ProviderDashboard() {
  const [dashboard, t, tCommon] = await Promise.all([
    getProviderDashboard(),
    getTranslations("providerPanel.dashboard"),
    getTranslations("common"),
  ]);
  if (!dashboard) return <EmptyState title={tCommon("tryAgain")} />;

  const { profile, counts } = dashboard;
  const ratingCount = Number(profile.ratingCount);

  return (
    <div className="flex flex-col gap-6">
      <Card className="flex flex-col gap-4 p-5 sm:flex-row sm:items-center sm:justify-between sm:p-6">
        <div className="flex flex-col gap-2">
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="text-lg font-bold">{t("availabilityTitle")}</h2>
            <Badge variant={profile.isAvailable ? "success" : "accent"}>
              {profile.isAvailable ? t("available") : t("paused")}
            </Badge>
          </div>
          <p className="text-sm text-muted-foreground">
            {profile.isAvailable ? t("availableText") : t("pausedText")}
          </p>
        </div>
        <AvailabilityToggle isAvailable={profile.isAvailable} />
      </Card>

      <ul className="grid grid-cols-2 gap-3 sm:gap-4 lg:grid-cols-3">
        <li>
          <StatCard
            label={t("newLeads")}
            value={counts.newLeads}
            icon={<ClipboardList />}
            highlight={Number(counts.newLeads) > 0}
          />
        </li>
        <li>
          <StatCard label={t("openQuotes")} value={counts.openQuotes} icon={<FileText />} />
        </li>
        <li>
          <StatCard label={t("upcomingBookings")} value={counts.upcomingBookings} icon={<CalendarCheck />} />
        </li>
        <li>
          <StatCard
            label={t("activeServices")}
            value={counts.activeServices}
            icon={<BriefcaseBusiness />}
            href="/provider/services"
          />
        </li>
        <li>
          <StatCard
            label={t("unreadNotifications")}
            value={counts.unreadNotifications}
            icon={<Bell />}
            href="/provider/notifications"
            highlight={Number(counts.unreadNotifications) > 0}
          />
        </li>
        <li>
          <StatCard label={t("completedJobs")} value={profile.completedJobsCount} icon={<CheckCircle2 />} />
        </li>
      </ul>

      <Card className="flex items-center gap-4 p-5">
        <span
          aria-hidden="true"
          className="grid size-11 place-items-center rounded-xl bg-accent-soft text-accent-hover [&>svg]:size-5"
        >
          <Star />
        </span>
        <p className="text-sm">
          {ratingCount > 0
            ? t("rating", { rating: Number(profile.ratingAvg).toFixed(1), count: ratingCount })
            : t("noRatings")}
        </p>
      </Card>
    </div>
  );
}
