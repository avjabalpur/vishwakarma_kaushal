"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { ConfirmButton } from "@/components/shared/confirm-button";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import type { RegionItem } from "@/features/catalog";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { knownAddressLabel } from "../lib/address-label";
import { addressText } from "../lib/address-text";
import type { Address } from "../types/address";
import { AddressForm } from "./address-form";

/** One saved address with its actions: change it, use it by default, delete it. */
export function AddressItem({ address, cities }: { address: Address; cities: RegionItem[] }) {
  const t = useTranslations("addresses");
  const tCommon = useTranslations("common");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const [editing, setEditing] = useState(false);
  const known = knownAddressLabel(address.label);
  const path = { id: address.id };

  if (editing) {
    return (
      <Card className="p-5">
        <AddressForm
          cities={cities}
          address={address}
          onSaved={() => setEditing(false)}
          actions={
            <Button type="button" variant="ghost" size="lg" onClick={() => setEditing(false)}>
              {tCommon("cancel")}
            </Button>
          }
        />
      </Card>
    );
  }

  return (
    <Card className="flex flex-col gap-4 p-5">
      <div className="flex flex-col gap-1">
        <p className="flex flex-wrap items-center gap-2 font-semibold wrap-anywhere">
          {known ? t(`form.labels.${known}`) : (address.label ?? address.line1)}
          {address.isDefault && <Badge>{t("list.default")}</Badge>}
        </p>
        <p className="text-sm wrap-anywhere text-muted-foreground">{addressText(address, locale)}</p>
      </div>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap items-start gap-2">
        <Button type="button" variant="outline" size="sm" disabled={pending} onClick={() => setEditing(true)}>
          {t("list.edit")}
        </Button>
        {!address.isDefault && (
          <Button
            type="button"
            variant="outline"
            size="sm"
            loading={pending}
            onClick={() =>
              void run(() =>
                browserApi.PUT("/api/v1/me/addresses/{id}", {
                  params: { path },
                  body: {
                    label: address.label,
                    line1: address.line1,
                    line2: address.line2,
                    landmark: address.landmark,
                    locality: address.locality,
                    pincode: address.pincode,
                    regionId: address.regionId,
                    latitude: address.latitude,
                    longitude: address.longitude,
                    isDefault: true,
                  },
                }),
              )
            }
          >
            {t("list.makeDefault")}
          </Button>
        )}
        <ConfirmButton
          question={t("list.deleteQuestion")}
          confirmLabel={t("list.deleteConfirm")}
          pending={pending}
          onConfirm={() => run(() => browserApi.DELETE("/api/v1/me/addresses/{id}", { params: { path } }))}
        >
          {t("list.delete")}
        </ConfirmButton>
      </div>
    </Card>
  );
}
