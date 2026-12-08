import { PanelAnnouncement } from "@/features/announcements/server";
import { getProviderDashboard } from "../queries/get-dashboard";

/** The professional panel's announcement, including those for the professional's own city. */
export async function ProviderAnnouncement() {
  const dashboard = await getProviderDashboard();
  return <PanelAnnouncement regionId={dashboard?.profile.baseRegionId} />;
}
