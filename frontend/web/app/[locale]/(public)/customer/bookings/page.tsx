import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { BookingList } from "@/features/bookings/server";
import { readSearchParam } from "@/features/search";
import { readListParams } from "@/lib/list-query";

type Props = PageProps<"/[locale]/customer/bookings">;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.list"))("customerTitle"), robots: { index: false } };
}

export default async function CustomerBookingsPage({ searchParams }: Props) {
  const t = await getTranslations("bookings.list");
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-8 sm:py-12">
      <div>
        <h1 className="text-3xl font-bold tracking-tight">{t("customerTitle")}</h1>
        <p className="text-muted-foreground">{t("customerDescription")}</p>
      </div>
      <Suspense
        fallback={
          <div className="h-64 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <List searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

async function List({ searchParams }: Pick<Props, "searchParams">) {
  const query = await searchParams;
  return (
    <BookingList
      viewer="customer"
      past={readSearchParam(query.past) === "true"}
      list={readListParams(query)}
    />
  );
}
