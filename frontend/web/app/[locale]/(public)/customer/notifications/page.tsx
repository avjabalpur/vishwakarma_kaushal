import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { NotificationList } from "@/features/notifications/server";
import { readSearchParam } from "@/features/search";

type Props = PageProps<"/[locale]/customer/notifications">;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("notifications"))("title"), robots: { index: false } };
}

export default async function CustomerNotificationsPage({ searchParams }: Props) {
  const t = await getTranslations("notifications");
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-8 sm:py-12">
      <div>
        <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
        <p className="text-muted-foreground">{t("description")}</p>
      </div>
      <Suspense
        fallback={
          <div className="h-64 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Notifications searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

async function Notifications({ searchParams }: Pick<Props, "searchParams">) {
  const query = await searchParams;
  return (
    <NotificationList
      page={Number(readSearchParam(query.page)) || undefined}
      pathname="/customer/notifications"
    />
  );
}
