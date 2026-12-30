import { CalendarCog } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { getProviderSchedule } from "../queries/get-schedule";
import { BlockedDates, SlotCapacityForm } from "./schedule-settings";

/** The professional's working times: jobs per 2-hour slot and days away. Reads the session: render inside <Suspense>. */
export async function ProviderSchedule() {
  const [schedule, t] = await Promise.all([getProviderSchedule(), getTranslations("bookings.schedule")]);
  return (
    <Card className="flex flex-col gap-5 p-5 sm:p-6">
      <div className="flex flex-col gap-1">
        <h2 className="flex items-center gap-2 text-lg font-bold">
          <CalendarCog className="size-5 text-primary" aria-hidden="true" />
          {t("title")}
        </h2>
        <p className="text-sm text-muted-foreground">{t("intro")}</p>
      </div>
      {!schedule ? (
        <p role="alert" className="text-sm text-danger-strong">
          {t("unavailable")}
        </p>
      ) : (
        <>
          <SlotCapacityForm key={schedule.slotCapacity} capacity={Number(schedule.slotCapacity)} />
          <div className="flex flex-col gap-3 border-t border-border pt-4">
            <h3 className="font-semibold">{t("blockedTitle")}</h3>
            <BlockedDates dates={schedule.blockedDates} />
          </div>
        </>
      )}
    </Card>
  );
}
