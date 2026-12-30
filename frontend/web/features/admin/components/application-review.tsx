import { ArrowLeft, ExternalLink } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { publicEnv } from "@/config/env";
import { VisitCharge } from "@/features/bookings";
import { Link } from "@/i18n/navigation";
import { formatDate, formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { applicationStatusVariant } from "../lib/application-status";
import { getApplication } from "../queries/admin-queries";
import type { ApplicationDetail } from "../types/admin";
import { ProviderAvatar } from "@/features/providers";
import { ReviewActions } from "./review-actions";
import { isTeamSizeBand } from "@/lib/team-size";

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Card className="flex flex-col gap-3 p-5">
      <h2 className="text-lg font-bold">{title}</h2>
      {children}
    </Card>
  );
}

function Field({ label, value }: { label: string; value: ReactNode }) {
  return (
    <div className="flex flex-col">
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd className="font-medium">{value}</dd>
    </div>
  );
}

/** Everything a reviewer needs for one application, plus the decision form while it awaits a decision. */
export async function ApplicationReview({ id }: { id: string }) {
  const [detail, t, tCommon, locale] = await Promise.all([
    getApplication(id),
    getTranslations("admin.applications"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!detail) return <EmptyState title={tCommon("noPermission")} />;

  const { application, profile } = detail;
  const awaiting = application.status === "submitted" || application.status === "under_review";

  return (
    <>
      <Link
        href="/admin/applications"
        className={buttonVariants({ variant: "ghost", size: "sm", className: "self-start" })}
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        {t("backToList")}
      </Link>
      <PageHeader
        title={profile.displayName}
        description={formatIndianPhone(detail.phoneE164)}
        leading={
          <ProviderAvatar
            providerId={profile.id}
            photoId={profile.photoId}
            name={profile.displayName}
            size="lg"
          />
        }
        actions={
          <Badge variant={applicationStatusVariant(application.status)}>
            {t(`statuses.${application.status}` as never)}
          </Badge>
        }
      />
      <div className="grid gap-5 lg:grid-cols-[1fr_22rem]">
        <div className="flex flex-col gap-5">
          <ProfileSection detail={detail} />
          <ServicesSection detail={detail} locale={locale} />
          <CommunitySection detail={detail} />
          <DocumentsSection detail={detail} locale={locale} />
        </div>
        <div className="flex flex-col gap-5">
          {awaiting && (
            <Section title={t("decision")}>
              <ReviewActions applicationId={application.id} status={application.status} />
            </Section>
          )}
          {application.decisionReason && !awaiting && (
            <Section title={t("reason")}>
              <p>{application.decisionReason}</p>
            </Section>
          )}
          <Section title={t("history")}>
            <ol className="flex flex-col gap-3">
              {detail.events.map((event, index) => (
                <li key={index} className="flex flex-col border-l-2 border-border pl-3 text-sm">
                  <span className="font-semibold">{t(`statuses.${event.toStatus}` as never)}</span>
                  <span className="text-muted-foreground">
                    {formatDateTime(event.createdAt, locale)}
                    {event.actorPhone && ` · ${t("by", { who: formatIndianPhone(event.actorPhone) })}`}
                  </span>
                  {event.note && <span>{event.note}</span>}
                </li>
              ))}
            </ol>
          </Section>
        </div>
      </div>
    </>
  );
}

async function ProfileSection({ detail }: { detail: ApplicationDetail }) {
  const [t, tLang, tCommon] = await Promise.all([
    getTranslations("admin.applications"),
    getTranslations("providerOnboarding.profile.lang"),
    getTranslations("common"),
  ]);
  const p = detail.profile;
  const isBusiness = p.accountType === "business";
  return (
    <Section title={t("profile")}>
      <dl className="grid gap-3 sm:grid-cols-2">
        <Field
          label={t("accountType")}
          value={
            isBusiness
              ? t("businessAccount", {
                  size: isTeamSizeBand(p.teamSizeBand) ? tCommon(`teamSize.${p.teamSizeBand}`) : "—",
                })
              : t("individualAccount")
          }
        />
        {p.businessName && <Field label={t("name")} value={p.businessName} />}
        <Field
          label={t("experience", { years: Number(p.experienceYears ?? 0) })}
          value={t("radius", { km: Number(p.serviceRadiusKm) })}
        />
        <Field
          label={t("languages")}
          value={p.languages.map((l) => (tLang.has(l as never) ? tLang(l as never) : l)).join(", ") || "—"}
        />
        <Field label={t("location")} value={p.latitude != null ? t("locationSet") : t("notSet")} />
      </dl>
      {p.bio && <p className="text-sm whitespace-pre-line">{p.bio}</p>}
    </Section>
  );
}

async function ServicesSection({ detail, locale }: { detail: ApplicationDetail; locale: string }) {
  const [t, tPricing] = await Promise.all([
    getTranslations("admin.applications"),
    getTranslations("providerOnboarding.services.pricing"),
  ]);
  const price = (min: number | string | null | undefined, max: number | string | null | undefined) =>
    min == null
      ? t("onInspection")
      : max == null
        ? formatPaise(Number(min), locale)
        : `${formatPaise(Number(min), locale)} – ${formatPaise(Number(max), locale)}`;

  return (
    <Section title={t("services")}>
      {detail.profile && (
        <VisitCharge
          visitFeePaise={detail.profile.visitFeePaise}
          visitFeeWaivedAbovePaise={detail.profile.visitFeeWaivedAbovePaise}
        />
      )}
      <ul className="divide-y divide-border">
        {detail.services
          .filter((s) => s.isActive)
          .map((s) => (
            <li key={s.id} className="flex flex-wrap justify-between gap-2 py-2 text-sm">
              <span className="font-medium">{locale === "hi" ? s.categoryNameHi : s.categoryNameEn}</span>
              <span className="text-muted-foreground">
                {price(s.priceMinPaise, s.priceMaxPaise)}
                {s.priceMinPaise != null && ` · ${tPricing(s.pricingType as never)}`}
                {s.unit && ` / ${s.unit}`}
              </span>
            </li>
          ))}
      </ul>
    </Section>
  );
}

async function CommunitySection({ detail }: { detail: ApplicationDetail }) {
  const t = await getTranslations("admin.applications");
  const c = detail.community;
  return (
    <Section title={t("community")}>
      <dl className="grid gap-3 sm:grid-cols-2">
        <Field label={t("subCommunity")} value={c?.subCommunity ?? "—"} />
        <Field label={t("samajName")} value={c?.samajName ?? "—"} />
        <Field label={t("samajCity")} value={c?.samajCity ?? "—"} />
        <Field
          label={t("reference")}
          value={
            [c?.referenceName, c?.referencePhone ? formatIndianPhone(c.referencePhone) : null]
              .filter(Boolean)
              .join(" · ") || "—"
          }
        />
      </dl>
    </Section>
  );
}

async function DocumentsSection({ detail, locale }: { detail: ApplicationDetail; locale: string }) {
  const t = await getTranslations("admin.applications");
  return (
    <Section title={t("documentsTitle")}>
      <p className="text-sm text-muted-foreground">{t("documentsNote")}</p>
      <ul className="flex flex-col gap-2">
        {detail.evidenceTypes.map((type) => {
          const doc = detail.documents.find((d) => d.evidenceTypeCode === type.code);
          if (!doc && !type.isRequired) return null;
          return (
            <li
              key={type.code}
              className="flex flex-wrap items-center gap-2 rounded-lg border border-border p-3 text-sm"
            >
              <span className="flex-1 font-medium">{locale === "hi" ? type.nameHi : type.nameEn}</span>
              {type.isRequired && <Badge variant="accent">{t("required")}</Badge>}
              {doc ? (
                <>
                  <span className="text-muted-foreground">{formatDate(doc.uploadedAt, locale)}</span>
                  <a
                    href={`${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/admin/verification/documents/${doc.id}`}
                    target="_blank"
                    rel="noopener noreferrer"
                    className={buttonVariants({ variant: "outline", size: "sm" })}
                  >
                    <ExternalLink className="size-4" aria-hidden="true" />
                    {t("viewDocument")}
                  </a>
                </>
              ) : (
                <Badge variant="danger">{t("noDocument")}</Badge>
              )}
            </li>
          );
        })}
      </ul>
      {detail.earlierDocuments.length > 0 && (
        <details className="text-sm">
          <summary className="cursor-pointer font-medium">
            {t("earlierDocuments", { count: detail.earlierDocuments.length })}
          </summary>
          <p className="mt-2 text-muted-foreground">{t("earlierDocumentsNote")}</p>
          <ul className="mt-2 flex flex-col gap-2">
            {detail.earlierDocuments.map((doc) => (
              <li
                key={doc.id}
                className="flex flex-wrap items-center gap-2 rounded-lg border border-border p-3"
              >
                <span className="flex-1 font-medium">{locale === "hi" ? doc.nameHi : doc.nameEn}</span>
                <span className="text-muted-foreground">
                  {t("earlierDates", {
                    uploaded: formatDate(doc.uploadedAt, locale),
                    removed: formatDate(doc.removedAt, locale),
                  })}
                </span>
                <a
                  href={`${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/admin/verification/documents/${doc.id}`}
                  target="_blank"
                  rel="noopener noreferrer"
                  className={buttonVariants({ variant: "outline", size: "sm" })}
                >
                  <ExternalLink className="size-4" aria-hidden="true" />
                  {t("viewDocument")}
                </a>
              </li>
            ))}
          </ul>
        </details>
      )}
    </Section>
  );
}
