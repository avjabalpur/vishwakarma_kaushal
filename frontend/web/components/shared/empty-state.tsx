import type { ReactNode } from "react";

/** Shown when a list has nothing to display: explains why and, optionally, what to do next. */
export function EmptyState({
  title,
  text,
  action,
  icon,
}: {
  title: string;
  text?: string;
  action?: ReactNode;
  icon?: ReactNode;
}) {
  return (
    <div className="flex flex-col items-center gap-2 rounded-(--radius-card) border border-dashed border-border bg-surface px-6 py-12 text-center">
      {icon && (
        <span aria-hidden="true" className="mb-1 text-muted-foreground [&>svg]:size-8">
          {icon}
        </span>
      )}
      <p className="font-semibold">{title}</p>
      {text && <p className="max-w-md text-sm text-muted-foreground">{text}</p>}
      {action && <div className="mt-2">{action}</div>}
    </div>
  );
}
