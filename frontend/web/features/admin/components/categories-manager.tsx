"use client";

import { ChevronDown, Eye, EyeOff, Plus } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { withCatalogRefresh } from "../lib/with-catalog-refresh";
import type { AdminCategory } from "../types/admin";
import { HindiReviewedCheckbox } from "./hindi-reviewed-checkbox";

const MAX_SORT_ORDER = 10000;

/** Trades with their services: rename in both languages, show/hide, reorder, and add new ones. */
export function CategoriesManager({ categories }: { categories: AdminCategory[] }) {
  const t = useTranslations("admin.categories");
  const trades = categories.filter((c) => !c.parentId);
  const childrenOf = (id: string) => categories.filter((c) => c.parentId === id);

  return (
    <div className="flex flex-col gap-4">
      {trades.map((trade) => (
        <TradeCard key={trade.id} trade={trade} services={childrenOf(trade.id)} />
      ))}
      <Card className="flex flex-col gap-3 p-5">
        <h2 className="flex items-center gap-2 font-bold">
          <Plus className="size-5" aria-hidden="true" />
          {t("addTrade")}
        </h2>
        <NewCategoryForm parentId={null} />
      </Card>
    </div>
  );
}

function TradeCard({ trade, services }: { trade: AdminCategory; services: AdminCategory[] }) {
  const t = useTranslations("admin.categories");
  const [open, setOpen] = useState(false);

  return (
    <Card className="flex flex-col">
      <div className="flex flex-wrap items-center gap-3 p-4">
        <button
          type="button"
          aria-expanded={open}
          onClick={() => setOpen((v) => !v)}
          className="flex min-w-0 flex-1 items-center gap-2 text-left"
        >
          <ChevronDown
            className={open ? "size-5 rotate-180 transition" : "size-5 transition"}
            aria-hidden="true"
          />
          <span className="flex min-w-0 flex-col">
            <span className="truncate font-bold">{trade.nameEn}</span>
            <span className="truncate text-sm text-muted-foreground">
              {trade.nameHi} · {t("services", { count: services.length })}
            </span>
          </span>
        </button>
        {!trade.isActive && <Badge variant="danger">{t("inactive")}</Badge>}
      </div>
      {open && (
        <div className="flex flex-col gap-3 border-t border-border p-4">
          <CategoryEditor category={trade} />
          <ul className="flex flex-col gap-2">
            {services.map((service) => (
              <li key={service.id} className="rounded-lg border border-border p-3">
                <CategoryEditor category={service} />
              </li>
            ))}
          </ul>
          <div className="flex flex-col gap-2 rounded-lg bg-background p-3">
            <p className="text-sm font-semibold">{t("addService")}</p>
            <NewCategoryForm parentId={trade.id} />
          </div>
        </div>
      )}
    </Card>
  );
}

function CategoryEditor({ category }: { category: AdminCategory }) {
  const t = useTranslations("admin.categories");
  const tCommon = useTranslations("common");
  const [nameEn, setNameEn] = useState(category.nameEn);
  const [nameHi, setNameHi] = useState(category.nameHi);
  const [sortOrder, setSortOrder] = useState(String(category.sortOrder));
  const [hindiReviewed, setHindiReviewed] = useState(false);
  const { run, pending, error } = useMutation();
  const orderValid = /^\d+$/.test(sortOrder.trim()) && Number(sortOrder) <= MAX_SORT_ORDER;
  const update = (body: {
    nameEn?: string;
    nameHi?: string;
    sortOrder?: number;
    isActive?: boolean;
    hindiReviewed?: boolean;
  }) =>
    run(() =>
      withCatalogRefresh(
        browserApi.PUT("/api/v1/admin/categories/{id}", { params: { path: { id: category.id } }, body }),
      ),
    );

  return (
    <form
      className="flex flex-col gap-2"
      onSubmit={(event) => {
        event.preventDefault();
        if (orderValid) void update({ nameEn, nameHi, sortOrder: Number(sortOrder), hindiReviewed });
      }}
    >
      <div className="flex flex-wrap items-center gap-2 text-xs">
        <code className="text-muted-foreground">{category.slug}</code>
        {!category.hindiReviewed && <Badge variant="accent">{t("hindiDraft")}</Badge>}
        {!category.isActive && <Badge variant="danger">{t("inactive")}</Badge>}
      </div>
      <div className="grid gap-2 sm:grid-cols-[1fr_1fr_6rem]">
        <Input label={t("nameEn")} value={nameEn} onChange={(e) => setNameEn(e.target.value)} />
        <Input label={t("nameHi")} lang="hi" value={nameHi} onChange={(e) => setNameHi(e.target.value)} />
        <Input
          label={t("sortOrder")}
          inputMode="numeric"
          value={sortOrder}
          error={orderValid ? undefined : t("invalidOrder", { max: MAX_SORT_ORDER })}
          onChange={(e) => setSortOrder(e.target.value)}
        />
      </div>
      {!category.hindiReviewed && (
        <HindiReviewedCheckbox checked={hindiReviewed} onChange={setHindiReviewed} />
      )}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" size="sm" loading={pending}>
          {tCommon("save")}
        </Button>
        <Button
          type="button"
          size="sm"
          variant="outline"
          onClick={() => update({ isActive: !category.isActive })}
        >
          {category.isActive ? (
            <EyeOff className="size-4" aria-hidden="true" />
          ) : (
            <Eye className="size-4" aria-hidden="true" />
          )}
          {category.isActive ? t("hide") : t("show")}
        </Button>
      </div>
    </form>
  );
}

function NewCategoryForm({ parentId }: { parentId: string | null }) {
  const t = useTranslations("admin.categories");
  const [slug, setSlug] = useState("");
  const [nameEn, setNameEn] = useState("");
  const [nameHi, setNameHi] = useState("");
  const { run, pending, error } = useMutation();

  return (
    <form
      className="flex flex-col gap-2"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            withCatalogRefresh(
              browserApi.POST("/api/v1/admin/categories", { body: { parentId, slug, nameEn, nameHi } }),
            ),
          {
            onSuccess: () => {
              setSlug("");
              setNameEn("");
              setNameHi("");
            },
          },
        );
      }}
    >
      <div className="grid gap-2 sm:grid-cols-3">
        <Input
          label={t("slug")}
          hint={t("slugHint")}
          value={slug}
          onChange={(e) => setSlug(e.target.value)}
          required
        />
        <Input label={t("nameEn")} value={nameEn} onChange={(e) => setNameEn(e.target.value)} required />
        <Input
          label={t("nameHi")}
          lang="hi"
          value={nameHi}
          onChange={(e) => setNameHi(e.target.value)}
          required
        />
      </div>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button type="submit" size="sm" loading={pending} className="self-start">
        <Plus className="size-4" aria-hidden="true" />
        {t("create")}
      </Button>
    </form>
  );
}
