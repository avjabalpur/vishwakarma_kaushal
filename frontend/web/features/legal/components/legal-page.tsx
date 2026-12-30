import { Mail, Phone, TriangleAlert } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Container } from "@/components/shared/container";
import { getPublicSettings } from "@/features/settings/server";
import { formatDate } from "@/lib/format-date";
import type { LegalDocument } from "../data/types";

/** A legal page: draft notice, title, last update, sections, and how to contact us (support settings). */
export async function LegalPage({ title, document }: { title: string; document: LegalDocument }) {
  const [t, locale, { support }] = await Promise.all([
    getTranslations("legal"),
    getLocale(),
    getPublicSettings(),
  ]);

  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-10 sm:py-14">
      <div className="flex flex-col gap-2">
        <h1 className="text-3xl font-bold tracking-tight">{title}</h1>
        <p className="text-sm text-muted-foreground">
          {t("updated", { date: formatDate(`${document.updated}T00:00:00+05:30`, locale) })}
        </p>
      </div>

      <div
        role="note"
        className="flex gap-3 rounded-(--radius-card) border border-accent/50 bg-accent-soft p-4 text-sm"
      >
        <TriangleAlert className="mt-0.5 size-5 shrink-0 text-accent-hover" aria-hidden="true" />
        <div className="flex flex-col gap-1">
          <p>{t("draft")}</p>
          {locale !== "en" && <p>{t("englishOnly")}</p>}
        </div>
      </div>

      <div lang="en" className="flex flex-col gap-6">
        {document.sections.map((section) => (
          <section key={section.title} className="flex flex-col gap-2">
            <h2 className="text-lg font-bold">{section.title}</h2>
            {section.paragraphs?.map((text) => (
              <p key={text} className="text-foreground/90">
                {text}
              </p>
            ))}
            {section.items && (
              <ul className="flex list-disc flex-col gap-1.5 pl-5 text-foreground/90">
                {section.items.map((text) => (
                  <li key={text}>{text}</li>
                ))}
              </ul>
            )}
          </section>
        ))}
      </div>

      <section className="flex flex-col gap-2 border-t border-border pt-6">
        <h2 className="text-lg font-bold">{t("contactTitle")}</h2>
        {support.phone || support.email ? (
          <ul className="flex flex-col gap-2">
            {support.phone && (
              <li>
                <a
                  href={`tel:${support.phone.replace(/[^\d+]/g, "")}`}
                  className="tap-area inline-flex items-center gap-2 font-medium text-primary hover:underline"
                >
                  <Phone className="size-4" aria-hidden="true" />
                  {support.phone}
                </a>
              </li>
            )}
            {support.email && (
              <li>
                <a
                  href={`mailto:${support.email}`}
                  className="tap-area inline-flex items-center gap-2 font-medium break-all text-primary hover:underline"
                >
                  <Mail className="size-4 shrink-0" aria-hidden="true" />
                  {support.email}
                </a>
              </li>
            )}
          </ul>
        ) : (
          <p className="text-muted-foreground">{t("contactFeedback")}</p>
        )}
      </section>
    </Container>
  );
}
