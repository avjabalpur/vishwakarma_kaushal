import { SiteFooter } from "@/components/layout/site-footer";
import { SiteHeader } from "@/components/layout/site-header";
import { Suspense } from "react";
import { SiteAnnouncement, SiteAnnouncementFallback } from "@/features/announcements/server";
import { UserMenu, UserMenuSkeleton } from "@/features/auth";
import { NotificationBell } from "@/features/notifications/server";

/** Public site shell: announcement banner, header, footer. */
export default function PublicLayout({ children }: LayoutProps<"/[locale]">) {
  return (
    <>
      {/* Site chrome is left out when printing (e.g. a booking receipt). */}
      <div className="contents print:hidden">
        <Suspense fallback={<SiteAnnouncementFallback />}>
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
      </div>
      {/* At least one screen high, so the footer is never seen first and then pushed down while a page streams in. */}
      <main id="main" className="flex min-h-svh flex-1 flex-col print:min-h-0">
        {children}
      </main>
      <div className="contents print:hidden">
        <SiteFooter />
      </div>
    </>
  );
}
