import { HardHat, KeyRound, Phone } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { formatIndianPhone } from "@/lib/format-phone";
import type { BookingDetail, BookingWorker } from "../types/booking";
import { AssignWorkerForm, StartWorkWithCode, WorkerAnswer } from "./booking-actions";

type WorkerStatus = "pending" | "confirmed" | "change_requested" | "replaced";
type Viewer = "customer" | "provider" | "admin";

function workerStatus(status: string): WorkerStatus {
  return status === "confirmed" || status === "change_requested" || status === "replaced"
    ? status
    : "pending";
}

const STATUS_BADGE = {
  pending: "accent",
  confirmed: "success",
  change_requested: "danger",
  replaced: "neutral",
} as const;

/**
 * The worker a business sends to a booking (docs/architecture/business-accounts.md). The business names one after
 * accepting; the customer confirms or asks for someone else; the work starts with the customer's start code. Shown
 * only for bookings with a business. Admins see the history without actions.
 */
export async function BookingWorkerSection({ booking, viewer }: { booking: BookingDetail; viewer: Viewer }) {
  if (booking.providerAccountType !== "business") return null;
  const t = await getTranslations("bookings.worker");
  const status = booking.status;
  const confirmed = status === "confirmed";
  if (status === "requested" || status === "declined" || status === "expired") return null;

  const worker = booking.worker ?? null;
  const current = worker ? workerStatus(worker.status) : null;
  const earlier = (booking.workerHistory ?? []).slice(0, -1);
  const changesLeft = Number(booking.workerChangesLeft ?? 0);

  return (
    <Card className="flex flex-col gap-3 p-5">
      <h2 className="flex items-center gap-2 font-semibold [&_svg]:size-5 [&_svg]:text-primary">
        <HardHat aria-hidden="true" />
        {t("title")}
      </h2>

      {worker ? (
        <WorkerLine
          worker={worker}
          label={t(`${viewer === "customer" ? "statusForCustomer" : "status"}.${current!}`)}
          badge={STATUS_BADGE[current!]}
        />
      ) : (
        <p className="text-sm text-muted-foreground">
          {viewer === "provider" ? t("providerNone") : t("customerNone")}
        </p>
      )}
      {current === "change_requested" && worker?.customerNote && (
        <p className="text-sm text-muted-foreground">
          {t(viewer === "customer" ? "yourReason" : "customerReason", { reason: worker.customerNote })}
        </p>
      )}

      {viewer === "customer" && confirmed && (
        <>
          {current === "pending" && (
            <>
              <p className="font-medium">{t("customerAsk")}</p>
              <WorkerAnswer bookingId={booking.id} changesLeft={changesLeft} />
            </>
          )}
          {current === "change_requested" && <p className="text-sm">{t("customerWaiting")}</p>}
        </>
      )}

      {viewer === "provider" && confirmed && (
        <>
          {current === "pending" && <p className="text-sm">{t("providerWaiting")}</p>}
          {current === "change_requested" && <p className="text-sm">{t("providerChangeRequested")}</p>}
          <AssignWorkerForm
            bookingId={booking.id}
            replacing={current === "pending" || current === "confirmed"}
          />
          {current === "confirmed" ? (
            <StartWorkWithCode bookingId={booking.id} />
          ) : (
            <p className="text-sm text-muted-foreground">{t("startNeedsConfirmation")}</p>
          )}
        </>
      )}

      {viewer !== "customer" && earlier.length > 0 && (
        <details className="text-sm">
          <summary className="cursor-pointer font-medium">{t("history", { count: earlier.length })}</summary>
          <ul className="mt-2 flex flex-col gap-2">
            {earlier.map((w) => (
              <li key={w.id}>
                <WorkerLine
                  worker={w}
                  label={t(`status.${workerStatus(w.status)}`)}
                  badge={STATUS_BADGE[workerStatus(w.status)]}
                />
                {w.customerNote && (
                  <p className="text-muted-foreground">{t("customerReason", { reason: w.customerNote })}</p>
                )}
              </li>
            ))}
          </ul>
        </details>
      )}
    </Card>
  );
}

/** The customer's start code, shown once they have confirmed who is coming and until the work starts. */
export async function StartCodeCard({ code }: { code: string }) {
  const t = await getTranslations("bookings.worker");
  return (
    <Card className="flex flex-col items-start gap-2 border-accent/60 bg-accent-soft p-5">
      <h2 className="flex items-center gap-2 font-semibold">
        <KeyRound className="size-5 text-primary" aria-hidden="true" />
        {t("startCodeTitle")}
      </h2>
      <p className="font-mono text-4xl font-bold tracking-[0.3em]">{code}</p>
      <p className="text-sm text-muted-foreground">{t("startCodeText")}</p>
    </Card>
  );
}

function WorkerLine({
  worker,
  label,
  badge,
}: {
  worker: BookingWorker;
  label: string;
  badge: (typeof STATUS_BADGE)[WorkerStatus];
}) {
  return (
    <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
      <span className="font-medium">{worker.name}</span>
      {worker.phone && (
        <a
          href={`tel:${worker.phone}`}
          className="tap-area inline-flex items-center gap-1 text-sm text-primary underline-offset-2 hover:underline"
        >
          <Phone className="size-4" aria-hidden="true" />
          {formatIndianPhone(worker.phone)}
        </a>
      )}
      <Badge variant={badge}>{label}</Badge>
    </div>
  );
}
