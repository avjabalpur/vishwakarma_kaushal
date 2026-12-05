import type { ReactNode } from "react";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";

type StatCardProps = {
  label: string;
  value: number | string;
  icon: ReactNode;
  href?: string;
  highlight?: boolean;
};

/** A single number with a label. Becomes a link when href is given. */
export function StatCard({ label, value, icon, href, highlight }: StatCardProps) {
  const content = (
    <Card
      className={
        highlight ? "flex items-center gap-4 border-accent bg-accent-soft p-5" : "flex items-center gap-4 p-5"
      }
    >
      <span
        aria-hidden="true"
        className="grid size-11 shrink-0 place-items-center rounded-xl bg-primary text-primary-foreground [&>svg]:size-5"
      >
        {icon}
      </span>
      <div className="flex flex-col">
        <span className="text-2xl font-bold">{value}</span>
        <span className="text-sm text-muted-foreground">{label}</span>
      </div>
    </Card>
  );

  return href ? (
    <Link href={href} className="rounded-(--radius-card) transition hover:-translate-y-0.5">
      {content}
    </Link>
  ) : (
    content
  );
}
