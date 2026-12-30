import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { AddressBook } from "@/features/addresses/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("addresses.list");
  return { title: t("title"), robots: { index: false } };
}

export default async function AccountAddressesPage() {
  const t = await getTranslations("addresses.list");
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-10 sm:py-14">
      <div>
        <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
        <p className="text-muted-foreground">{t("description")}</p>
      </div>
      <Suspense
        fallback={
          <div className="h-64 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <AddressBook />
      </Suspense>
    </Container>
  );
}
