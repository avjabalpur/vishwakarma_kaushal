import { SiteFooter } from "@/components/layout/site-footer";
import { SiteHeader } from "@/components/layout/site-header";
import { UserMenu, UserMenuSkeleton } from "@/features/auth";

/** Public site shell: header + footer. */
export default function PublicLayout({ children }: LayoutProps<"/[locale]">) {
  return (
    <>
      <SiteHeader account={<UserMenu />} accountFallback={<UserMenuSkeleton />} />
      <main id="main" className="flex flex-1 flex-col">
        {children}
      </main>
      <SiteFooter />
    </>
  );
}
