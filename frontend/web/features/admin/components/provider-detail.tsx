import { ArrowLeft, Award, BadgeIndianRupee, Gift, ShieldAlert, Users } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { type ReactNode, Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { getCurrentUser } from "@/features/auth/server";
import { AdminPortfolio } from "@/features/portfolio/server";
import { VisitCharge } from "@/features/bookings";
import { Link } from "@/i18n/navigation";
import { formatDate, formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { isTeamSizeBand } from "@/lib/team-size";
import { AccountTypeChange } from "./account-type-change";
import { VisitFeeChange } from "./visit-fee-change";
import { applicationStatusVariant } from "../lib/application-status";
import { providerStatusVariant } from "../lib/provider-status";
import { getAdminProvider } from "../queries/admin-queries";
import { ProviderAvatar } from "@/features/providers";
import {
  JoiningFeeForm,
  PmVishwakarmaAction,
  ProviderStatusActions,
  RemovePhotoButton,
  WelcomeKitForm,
} from "./provider-admin-actions";

/** Everything about one professional: account, profile, services, applications, status, joining fee and welcome kit. */
export async function ProviderDetail({ id }: { id: string }) {
  const [detail, user, t, tApps, tPricing, tCommon, locale] = await Promise.all([
    getAdminProvider(id),
    getCurrentUser(),
    getTranslations("admin.provider"),
    getTranslations("admin.applications"),
    getTranslations("providerOnboarding.services.pricing"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!detail) return <EmptyState title={tCommon("noPermission")} />;

  const { account, profile } = detail;
  const can = (permission: string) => Boolean(user?.permissions.includes(permission));
  const city = (locale === "hi" ? account.cityNameHi : account.cityNameEn) ?? "—";
  const price = (min: number | string | null | undefined, max: number | string | null | undefined) =>
    min == null
      ? tApps("onInspection")
      : max == null
        ? formatPaise(Number(min), locale)
        : `${formatPaise(Number(min), locale)} – ${formatPaise(Number(max), locale)}`;
  const showFee = detail.joiningFeeEnabled || detail.joiningFee != null;
  const showKit = profile.status === "approved" && (detail.welcomeKitEnabled || detail.welcomeKit != null);

  return (
    <div className="flex flex-col gap-6">
      <Link
        href="/admin/providers"
        className="inline-flex min-h-11 w-fit items-center gap-1.5 text-sm font-semibold text-primary hover:underline"
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        {t("back")}
      </Link>
      <PageHeader
        title={profile.displayName || formatIndianPhone(account.phone)}
        description={`${formatIndianPhone(account.phone)} · ${city}`}
        leading={
          <ProviderAvatar
            providerId={profile.id}
            photoId={profile.photoId}
            name={profile.displayName}
            size="lg"
          />
        }
        actions={
          <span className="flex flex-wrap gap-2">
            <Badge variant={providerStatusVariant(profile.status)}>
              {t(`statuses.${profile.status}` as never)}
            </Badge>
            {profile.status === "approved" && (
              <Badge>{profile.isAvailable ? t("available") : t("paused")}</Badge>
            )}
            {account.userStatus === "blocked" && <Badge variant="danger">{t("accountBlocked")}</Badge>}
            {profile.photoId && can("providers.manage") && <RemovePhotoButton providerId={profile.id} />}
          </span>
        }
      />

      {profile.status === "suspended" && profile.suspensionReason && (
        <div
          role="note"
          className="flex gap-3 rounded-(--radius-card) border border-danger/30 bg-danger-soft p-4 text-sm"
        >
          <ShieldAlert className="size-5 shrink-0 text-danger-strong" aria-hidden="true" />
          <p>
            <span className="font-semibold">
              {t("suspendedSince", { date: formatDate(account.suspendedAt, locale) })}
            </span>{" "}
            {profile.suspensionReason}
          </p>
        </div>
      )}

      <div className="grid gap-6 lg:grid-cols-[3fr_2fr]">
        <div className="flex flex-col gap-6">
          <Section title={t("account")}>
            <dl className="grid gap-3 sm:grid-cols-2">
              <Field label={t("phone")} value={formatIndianPhone(account.phone)} />
              <Field label={t("city")} value={city} />
              <Field label={t("joined")} value={formatDate(account.createdAt, locale)} />
              <Field label={t("approvedOn")} value={formatDate(account.approvedAt, locale)} />
              <Field
                label={t("experience")}
                value={
                  profile.experienceYears == null
                    ? "—"
                    : t("years", { count: Number(profile.experienceYears) })
                }
              />
              <Field label={t("radius")} value={t("km", { km: Number(profile.serviceRadiusKm) })} />
            </dl>
            {profile.bio && <p className="mt-3 text-sm whitespace-pre-line">{profile.bio}</p>}
            <div className="mt-3 flex flex-wrap gap-x-5">
              <Link
                href={`/admin/users/${account.userId}`}
                className="inline-flex min-h-11 items-center text-sm font-semibold text-primary hover:underline"
              >
                {t("openUser")}
              </Link>
              {can("commission.view") && (
                <Link
                  href={`/admin/commission/${account.providerId}`}
                  className="inline-flex min-h-11 items-center text-sm font-semibold text-primary hover:underline"
                >
                  {t("openCommission")}
                </Link>
              )}
            </div>
          </Section>

          <Section title={t("services")}>
            <VisitCharge
              visitFeePaise={profile.visitFeePaise}
              visitFeeWaivedAbovePaise={profile.visitFeeWaivedAbovePaise}
            />
            {can("providers.manage") && (
              <VisitFeeChange
                key={`${profile.visitFeePaise ?? "free"}-${profile.visitFeeWaivedAbovePaise ?? ""}`}
                providerId={account.providerId}
                visitFeePaise={profile.visitFeePaise}
                waivedAbovePaise={profile.visitFeeWaivedAbovePaise}
              />
            )}
            {detail.services.length === 0 ? (
              <p className="text-sm text-muted-foreground">{t("noServices")}</p>
            ) : (
              <ul className="divide-y divide-border">
                {detail.services.map((s) => (
                  <li key={s.id} className="flex flex-wrap justify-between gap-2 py-2 text-sm">
                    <span className="font-medium">
                      {locale === "hi" ? s.categoryNameHi : s.categoryNameEn}
                      {!s.isActive && <Badge className="ml-2">{t("serviceOff")}</Badge>}
                    </span>
                    <span className="text-muted-foreground">
                      {price(s.priceMinPaise, s.priceMaxPaise)}
                      {s.priceMinPaise != null && ` · ${tPricing(s.pricingType as never)}`}
                      {s.unit && ` / ${s.unit}`}
                    </span>
                  </li>
                ))}
              </ul>
            )}
          </Section>

          <Section title={t("applications")}>
            {detail.applications.length === 0 ? (
              <p className="text-sm text-muted-foreground">{t("noApplications")}</p>
            ) : (
              <ul className="divide-y divide-border">
                {detail.applications.map((a) => (
                  <li key={a.id} className="flex flex-wrap items-center justify-between gap-2 py-2 text-sm">
                    <span className="flex flex-col">
                      <span>
                        <Badge variant={applicationStatusVariant(a.status)}>
                          {tApps(`statuses.${a.status}` as never)}
                        </Badge>
                      </span>
                      <span className="text-xs text-muted-foreground">
                        {t("applicationDates", {
                          submitted: formatDateTime(a.submittedAt, locale),
                          decided: formatDateTime(a.decidedAt, locale),
                        })}
                      </span>
                      {a.decisionReason && (
                        <span className="text-xs text-muted-foreground">{a.decisionReason}</span>
                      )}
                    </span>
                    <Link
                      href={`/admin/applications/${a.id}`}
                      className="tap-area font-semibold text-primary hover:underline"
                    >
                      {tApps("open")}
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </Section>
        </div>

        <div className="flex flex-col gap-6">
          <Section title={t("statusTitle")}>
            {can("provider.suspend") ? (
              <ProviderStatusActions providerId={account.providerId} status={profile.status} />
            ) : (
              <p className="text-sm text-muted-foreground">{t("noPermission")}</p>
            )}
          </Section>

          <Section title={t("accountType.title")} icon={<Users />}>
            <p className="mb-3 text-sm">
              {profile.accountType === "business"
                ? t("accountType.business", {
                    name: profile.businessName ?? "—",
                    size: isTeamSizeBand(profile.teamSizeBand)
                      ? tCommon(`teamSize.${profile.teamSizeBand}`)
                      : "—",
                  })
                : t("accountType.individual")}
            </p>
            {can("providers.manage") && (
              <AccountTypeChange
                key={profile.accountType}
                providerId={account.providerId}
                accountType={profile.accountType}
                businessName={profile.businessName ?? null}
              />
            )}
          </Section>

          <Section title={t("pm.title")} icon={<Award />}>
            {detail.pmVishwakarma?.verifiedAt ? (
              <p className="text-sm">
                <Badge variant="accent">{t("pm.verified")}</Badge>{" "}
                {t("pm.verifiedBy", {
                  name: detail.pmVishwakarma.verifiedByName ?? "—",
                  date: formatDate(detail.pmVishwakarma.verifiedAt, locale),
                })}
              </p>
            ) : (
              <p className="text-sm text-muted-foreground">
                {detail.pmVishwakarma?.hasCertificate ? t("pm.uploaded") : t("pm.none")}
              </p>
            )}
            {can("verification.review") &&
              (detail.pmVishwakarma?.verifiedAt || detail.pmVishwakarma?.hasCertificate) && (
                <div className="mt-3">
                  <PmVishwakarmaAction
                    providerId={account.providerId}
                    verified={Boolean(detail.pmVishwakarma?.verifiedAt)}
                  />
                </div>
              )}
          </Section>

          {showFee && (
            <Section title={t("joiningFee")} icon={<BadgeIndianRupee />}>
              {can("providers.manage") ? (
                <JoiningFeeForm providerId={account.providerId} fee={detail.joiningFee} />
              ) : (
                <p className="text-sm text-muted-foreground">
                  {detail.joiningFee ? t(`fee.${detail.joiningFee.status}` as never) : t("fee.pending")}
                </p>
              )}
            </Section>
          )}

          {showKit && (
            <Section title={t("welcomeKit")} icon={<Gift />}>
              {can("providers.manage") ? (
                <WelcomeKitForm providerId={account.providerId} kit={detail.welcomeKit} />
              ) : (
                <p className="text-sm text-muted-foreground">
                  {detail.welcomeKit ? t(`kit.${detail.welcomeKit.status}` as never) : t("kit.pending")}
                </p>
              )}
            </Section>
          )}
        </div>
      </div>
      <Suspense
        fallback={
          <div className="h-40 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <AdminPortfolio providerId={profile.id} canModerate={can("providers.manage")} />
      </Suspense>
    </div>
  );
}

function Section({ title, icon, children }: { title: string; icon?: ReactNode; children: ReactNode }) {
  return (
    <Card className="flex flex-col p-5">
      <h2 className="mb-3 flex items-center gap-2 font-bold [&>svg]:size-5 [&>svg]:text-muted-foreground">
        {icon}
        {title}
      </h2>
      {children}
    </Card>
  );
}

function Field({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex flex-col">
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd className="font-medium">{value}</dd>
    </div>
  );
}
