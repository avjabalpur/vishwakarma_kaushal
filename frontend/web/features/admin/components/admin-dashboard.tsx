import {
  CalendarCheck,
  ClipboardList,
  FileCheck2,
  MessageSquareWarning,
  UserCheck,
  Users,
} from "lucide-react";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { StatCard } from "@/components/shared/stat-card";
import { getAdminStats } from "../queries/admin-queries";

export async function AdminDashboard() {
  const [stats, t, tCommon] = await Promise.all([
    getAdminStats(),
    getTranslations("admin.dashboard"),
    getTranslations("common"),
  ]);
  if (!stats) return <EmptyState title={tCommon("noPermission")} />;

  return (
    <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      <li>
        <StatCard
          label={t("pendingApplications")}
          value={stats.pendingApplications}
          icon={<FileCheck2 />}
          href="/admin/applications"
          highlight={Number(stats.pendingApplications) > 0}
        />
      </li>
      <li>
        <StatCard label={t("users")} value={stats.users} icon={<Users />} href="/admin/users" />
      </li>
      <li>
        <StatCard
          label={t("approvedProviders")}
          value={stats.approvedProviders}
          icon={<UserCheck />}
          href="/admin/users?role=provider"
        />
      </li>
      <li>
        <StatCard label={t("openRequests")} value={stats.openRequests} icon={<ClipboardList />} />
      </li>
      <li>
        <StatCard label={t("activeBookings")} value={stats.activeBookings} icon={<CalendarCheck />} />
      </li>
      <li>
        <StatCard label={t("openComplaints")} value={stats.openComplaints} icon={<MessageSquareWarning />} />
      </li>
    </ul>
  );
}
