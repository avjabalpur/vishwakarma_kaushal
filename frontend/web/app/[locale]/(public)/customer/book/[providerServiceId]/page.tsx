import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { BookService } from "@/features/bookings/server";
import { readSearchParam } from "@/features/search";

type Props = PageProps<"/[locale]/customer/book/[providerServiceId]">;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.book"))("metaTitle"), robots: { index: false } };
}

/** Book one professional's service (from search results). */
export default function BookServicePage({ params, searchParams }: Props) {
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-8 sm:py-12">
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Book params={params} searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

async function Book({ params, searchParams }: Pick<Props, "params" | "searchParams">) {
  const [{ providerServiceId }, query] = await Promise.all([params, searchParams]);
  return (
    <BookService
      providerServiceId={providerServiceId}
      addAddress={readSearchParam(query.address) === "new"}
    />
  );
}
