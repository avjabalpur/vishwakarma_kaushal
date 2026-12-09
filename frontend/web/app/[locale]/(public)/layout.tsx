import { SiteFooter } from "@/components/layout/site-footer";
import { SiteHeader } from "@/components/layout/site-header";
import { Suspense } from "react";
import { SiteAnnouncement } from "@/features/announcements/server";
import { UserMenu, UserMenuSkeleton } from "@/features/auth";
import { NotificationBell } from "@/features/notifications/server";

/** Public site shell: announcement banner, header, footer. */
export default function PublicLayout({ children }: LayoutProps<"/[locale]">) {
  return (
    <>
      <Suspense>
        <SiteAnnouncement />
      </Suspense>
      <SiteHeader
        account={
          <div className="flex items-center gap-1">
            <NotificationBell href="/customer/notifications" />
            <UserMenu />
          </div>
        }
        accountFallback={<UserMenuSkeleton />}
      />
      <main id="main" className="flex flex-1 flex-col">
        {children}
      </main>
      <SiteFooter />
    </>
  );
}
