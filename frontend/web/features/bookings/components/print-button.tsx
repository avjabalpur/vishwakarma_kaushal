"use client";

import { Download } from "lucide-react";
import { Button } from "@/components/ui/button";

/** Opens the browser's print dialog, where the receipt can also be saved as a PDF. */
export function PrintButton({ label }: { label: string }) {
  return (
    <Button size="lg" onClick={() => window.print()}>
      <Download aria-hidden="true" />
      {label}
    </Button>
  );
}
