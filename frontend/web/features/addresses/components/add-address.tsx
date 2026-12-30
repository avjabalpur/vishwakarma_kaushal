"use client";

import { Plus } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import type { RegionItem } from "@/features/catalog";
import { AddressForm } from "./address-form";

/** The "Add an address" button, which opens the form in its place. */
export function AddAddress({
  cities,
  defaultRegionId,
}: {
  cities: RegionItem[];
  defaultRegionId?: string | null;
}) {
  const t = useTranslations("addresses.list");
  const tCommon = useTranslations("common");
  const [open, setOpen] = useState(false);

  if (!open) {
    return (
      <Button type="button" className="self-start" onClick={() => setOpen(true)}>
        <Plus className="size-4" aria-hidden="true" />
        {t("add")}
      </Button>
    );
  }
  return (
    <Card className="p-5">
      <AddressForm
        cities={cities}
        defaultRegionId={defaultRegionId}
        onSaved={() => setOpen(false)}
        actions={
          <Button type="button" variant="ghost" size="lg" onClick={() => setOpen(false)}>
            {tCommon("cancel")}
          </Button>
        }
      />
    </Card>
  );
}
