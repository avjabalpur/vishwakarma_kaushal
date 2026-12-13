import { useTranslations } from "next-intl";

/** The team's answer under a feedback message. */
export function FeedbackReply({ reply, meta }: { reply: string; meta: string }) {
  const t = useTranslations("feedback");
  return (
    <div className="flex flex-col gap-1 rounded-(--radius-control) border-l-4 border-accent bg-accent-soft/40 px-4 py-3">
      <p className="text-sm font-semibold">{t("reply")}</p>
      <p className="text-sm whitespace-pre-line">{reply}</p>
      <p className="text-xs text-muted-foreground">{meta}</p>
    </div>
  );
}
