import { cn } from "@/lib/cn";

/** Inline result of a form action: an error (announced to screen readers) or a success note. */
export function FormMessage({
  tone,
  children,
  className,
}: {
  tone: "error" | "success";
  children: React.ReactNode;
  className?: string;
}) {
  return (
    <p
      role={tone === "error" ? "alert" : "status"}
      className={cn(
        "rounded-lg px-3 py-2 text-sm",
        tone === "error" ? "bg-danger-soft text-danger-strong" : "bg-success-soft text-success-strong",
        className,
      )}
    >
      {children}
    </p>
  );
}
