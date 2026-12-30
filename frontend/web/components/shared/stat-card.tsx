import type { ReactNode } from "react";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";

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
      className={cn(
        "flex h-full flex-col gap-3 p-4 sm:flex-row sm:items-center sm:gap-4 sm:p-5",
        highlight && "border-accent bg-accent-soft",
      )}
    >
      <span
        aria-hidden="true"
        className="grid size-11 shrink-0 place-items-center rounded-xl bg-primary text-primary-foreground [&>svg]:size-5"
      >
        {icon}
      </span>
      <div className="flex min-w-0 flex-col">
        <span className="text-2xl font-bold">{value}</span>
        <span className="text-sm text-muted-foreground">{label}</span>
      </div>
    </Card>
  );

  return href ? (
    <Link href={href} className="block h-full rounded-(--radius-card) transition hover:-translate-y-0.5">
      {content}
    </Link>
  ) : (
    content
  );
}
