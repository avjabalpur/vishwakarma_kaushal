import { Check, CircleDot, Circle, X } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatBookingDate } from "../lib/dates";
import { todayInIndia } from "../lib/today";
import { toTimeSlot, type AdminBookingView } from "../types/booking";

type StepState = "done" | "current" | "todo" | "ended";
type Step = { key: string; label: string; at?: string | null; state: StepState };

const ENDED = new Set(["declined", "cancelled", "expired"]);

/**
 * Where a booking stands, for admins: the steps (booked, accepted, worker confirmed for a business, started,
 * completed) with their times, and what the booking is waiting for now.
 */
export async function AdminBookingTracker({ view }: { view: AdminBookingView }) {
  const [t, tBookings, locale] = await Promise.all([
    getTranslations("bookings.admin.tracker"),
    getTranslations("bookings"),
    getLocale(),
  ]);
  const b = view.booking;
  const isBusiness = b.providerAccountType === "business";
  const worker = b.worker ?? null;
  const workerConfirmed = worker?.status === "confirmed" || b.startedAt != null;
  const ended = ENDED.has(b.status);
  const lastEventAt = view.events.at(-1)?.createdAt ?? null;
  const slot = toTimeSlot(b.timeSlot);
  const when = [formatBookingDate(b.scheduledDate, locale), slot ? tBookings(`slots.${slot}`) : null]
    .filter(Boolean)
    .join(" · ");

  const reached: Step[] = [
    { key: "booked", label: t("steps.booked"), at: b.createdAt, state: "done" },
    {
      key: "accepted",
      label: t("steps.accepted"),
      at: b.confirmedAt,
      state: b.confirmedAt ? "done" : "todo",
    },
    ...(isBusiness
      ? [
          {
            key: "worker",
            label: worker ? t("steps.workerNamed", { name: worker.name }) : t("steps.worker"),
            at: workerConfirmed ? worker?.respondedAt : null,
            state: (workerConfirmed ? "done" : "todo") as StepState,
          },
        ]
      : []),
    { key: "started", label: t("steps.started"), at: b.startedAt, state: b.startedAt ? "done" : "todo" },
    {
      key: "completed",
      label: t("steps.completed"),
      at: b.completedAt,
      state: b.completedAt ? "done" : "todo",
    },
  ];
  // An open booking's first step not done is the current one; a closed one stops where it ended.
  const steps: Step[] = ended
    ? [
        ...reached.filter((s) => s.state === "done"),
        {
          key: "ended",
          label: tBookings(`status.${b.status as "declined" | "cancelled" | "expired"}`),
          at: b.expiredAt ?? lastEventAt,
          state: "ended",
        },
      ]
    : reached.map((s, i) =>
        s.state === "todo" && reached.slice(0, i).every((p) => p.state === "done")
          ? { ...s, state: "current" }
          : s,
      );

  return (
    <Card className="flex flex-col gap-4 p-5">
      <h2 className="font-semibold">{t("title")}</h2>
      <ol className="flex flex-col gap-0 sm:flex-row sm:gap-2">
        {steps.map((step) => (
          <li key={step.key} className="flex flex-1 gap-3 pb-3 sm:flex-col sm:gap-1 sm:pb-0">
            <span
              className={cn(
                "flex size-7 shrink-0 items-center justify-center rounded-full border",
                step.state === "done" && "border-success bg-success-soft text-success-strong",
                step.state === "current" && "border-accent bg-accent-soft text-navy-900",
                step.state === "todo" && "border-border text-muted-foreground",
                step.state === "ended" && "border-danger bg-danger-soft text-danger-strong",
              )}
              aria-hidden="true"
            >
              {step.state === "done" ? (
                <Check className="size-4" />
              ) : step.state === "current" ? (
                <CircleDot className="size-4" />
              ) : step.state === "ended" ? (
                <X className="size-4" />
              ) : (
                <Circle className="size-4" />
              )}
            </span>
            <span className="flex flex-col text-sm">
              <span className={cn("font-medium", step.state === "todo" && "text-muted-foreground")}>
                {step.label}
                <span className="sr-only"> ({t(`states.${step.state}`)})</span>
              </span>
              {step.at && <span className="text-muted-foreground">{formatDateTime(step.at, locale)}</span>}
            </span>
          </li>
        ))}
      </ol>
      <NowLine view={view} when={when} />
    </Card>
  );
}

async function NowLine({ view, when }: { view: AdminBookingView; when: string }) {
  const [t, locale] = await Promise.all([getTranslations("bookings.admin.tracker.now"), getLocale()]);
  const b = view.booking;
  const worker = b.worker ?? null;
  const overdue = (b.status === "requested" || b.status === "confirmed") && b.scheduledDate < todayInIndia();
  let text: string | null = null;
  switch (b.status) {
    case "requested":
      text = t("requested", { time: formatDateTime(b.respondBy, locale) });
      break;
    case "confirmed":
      if (b.providerAccountType === "business" && worker?.status !== "confirmed") {
        text =
          worker == null
            ? t("workerMissing")
            : worker.status === "pending"
              ? t("workerPending", { name: worker.name })
              : t("workerChange");
      } else if (!overdue) text = t("confirmed", { when });
      break;
    case "in_progress":
      text = b.quotations.some((q) => q.status === "submitted")
        ? t("quotationWaiting")
        : b.agreedAmountPaise == null
          ? t("priceMissing")
          : t("inProgress");
      break;
    case "completed":
      text = t("completed", { total: formatPaise(Number(b.totalPaise ?? 0), locale) });
      break;
  }
  if (!text && !overdue) return null;
  return (
    <div className="flex flex-col gap-1 rounded-lg bg-background p-3 text-sm">
      {overdue && <p className="font-medium text-danger-strong">{t("overdue", { when })}</p>}
      {text && (
        <p>
          <span className="font-medium">{t("label")}</span> {text}
        </p>
      )}
    </div>
  );
}
