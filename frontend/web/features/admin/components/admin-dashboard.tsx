import {
  BadgeIndianRupee,
  Ban,
  CalendarCheck,
  ClipboardList,
  FileCheck2,
  Gift,
  Hourglass,
  MapPin,
  MessageSquareWarning,
  UserCheck,
  UserPlus,
  Users,
} from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { StatCard } from "@/components/shared/stat-card";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { getAdminStats } from "../queries/admin-queries";

export async function AdminDashboard() {
  const [stats, t, tCommon, locale] = await Promise.all([
    getAdminStats(),
    getTranslations("admin.dashboard"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!stats) return <EmptyState title={tCommon("noPermission")} />;

  const n = (value: number | string) => Number(value);
  const followUps: ReactNode[] = [];
  if (stats.joiningFeeEnabled) {
    followUps.push(
      <StatCard
        key="fee"
        label={t("feesPending")}
        value={stats.feesPending}
        icon={<BadgeIndianRupee />}
        href="/admin/providers?followUp=fee_pending"
        highlight={n(stats.feesPending) > 0}
      />,
    );
  }
  if (stats.welcomeKitEnabled) {
    followUps.push(
      <StatCard
        key="kit"
        label={t("kitsToSend")}
        value={stats.kitsToSend}
        icon={<Gift />}
        href="/admin/providers?followUp=kit_pending"
        highlight={n(stats.kitsToSend) > 0}
      />,
    );
  }

  return (
    <div className="flex flex-col gap-8">
      <Group title={t("professionals")}>
        <StatCard
          label={t("pendingApplications")}
          value={stats.pendingApplications}
          icon={<FileCheck2 />}
          href="/admin/applications"
          highlight={n(stats.pendingApplications) > 0}
        />
        <StatCard
          label={t("waitingOverTwoDays")}
          value={stats.applicationsWaitingOverTwoDays}
          icon={<Hourglass />}
          href="/admin/applications"
          highlight={n(stats.applicationsWaitingOverTwoDays) > 0}
        />
        <StatCard
          label={t("registering")}
          value={stats.registeringProviders}
          icon={<UserPlus />}
          href="/admin/providers?status=onboarding"
        />
        <StatCard
          label={t("approvedProviders")}
          value={stats.approvedProviders}
          icon={<UserCheck />}
          href="/admin/providers?status=approved"
        />
        <StatCard label={t("approvedThisWeek")} value={stats.approvedThisWeek} icon={<CalendarCheck />} />
        <StatCard
          label={t("suspended")}
          value={stats.suspendedProviders}
          icon={<Ban />}
          href="/admin/providers?status=suspended"
        />
      </Group>

      {followUps.length > 0 && <Group title={t("followUps")}>{followUps}</Group>}

      <Group title={t("marketplace")}>
        <StatCard label={t("users")} value={stats.users} icon={<Users />} href="/admin/users" />
        <StatCard label={t("openRequests")} value={stats.openRequests} icon={<ClipboardList />} />
        <StatCard label={t("activeBookings")} value={stats.activeBookings} icon={<CalendarCheck />} />
        <StatCard label={t("openComplaints")} value={stats.openComplaints} icon={<MessageSquareWarning />} />
      </Group>

      <section aria-labelledby="top-cities" className="flex flex-col gap-3">
        <h2 id="top-cities" className="text-lg font-bold">
          {t("topCities")}
        </h2>
        {!stats.topCities || stats.topCities.length === 0 ? (
          <p className="text-sm text-muted-foreground">{t("noCities")}</p>
        ) : (
          <Card className="divide-y divide-border">
            {stats.topCities.map((city) => (
              <Link
                key={city.regionId}
                href={`/admin/providers?status=approved&regionId=${city.regionId}`}
                className="flex min-h-12 items-center justify-between gap-3 px-5 py-3 text-sm hover:bg-background focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
              >
                <span className="flex items-center gap-2 font-medium">
                  <MapPin className="size-4 text-muted-foreground" aria-hidden="true" />
                  {locale === "hi" ? city.nameHi : city.nameEn}
                </span>
                <span className="text-muted-foreground">
                  {t("cityProviders", { count: n(city.approvedProviders) })}
                </span>
              </Link>
            ))}
          </Card>
        )}
      </section>
    </div>
  );
}

function Group({ title, children }: { title: string; children: ReactNode }) {
  const items = Array.isArray(children) ? children : [children];
  return (
    <section className="flex flex-col gap-3">
      <h2 className="text-lg font-bold">{title}</h2>
      <ul className="grid grid-cols-2 gap-3 sm:gap-4 lg:grid-cols-3">
        {items.map((child, i) => (
          <li key={i}>{child}</li>
        ))}
      </ul>
    </section>
  );
}
