"use client";

import { Lock, Pencil, Plus } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import type { AdminEvidenceType } from "../types/admin";
import { HindiReviewedCheckbox } from "./hindi-reviewed-checkbox";

const CATEGORIES = ["identity", "community", "skill", "business"] as const;

const fieldClass =
  "border-border bg-surface h-12 rounded-(--radius-control) border px-3 text-base focus-visible:outline-2 focus-visible:outline-ring";

/** The documents professionals upload, grouped by kind. Locked types (the full Aadhaar card) always stay required. */
export function EvidenceTypesManager({ types }: { types: AdminEvidenceType[] }) {
  const t = useTranslations("admin.documentTypes");
  const [adding, setAdding] = useState(false);

  return (
    <div className="flex flex-col gap-6">
      {CATEGORIES.map((category) => {
        const items = types.filter((type) => type.category === category);
        return (
          <section key={category} aria-labelledby={`types-${category}`} className="flex flex-col gap-3">
            <h2 id={`types-${category}`} className="text-lg font-bold">
              {t(`categories.${category}`)}
            </h2>
            {items.length === 0 ? (
              <p className="text-sm text-muted-foreground">{t("none")}</p>
            ) : (
              <Card className="divide-y divide-border">
                {items.map((type) => (
                  <TypeRow key={type.id} type={type} />
                ))}
              </Card>
            )}
          </section>
        );
      })}

      {adding ? (
        <Card className="flex flex-col gap-3 p-5">
          <h2 className="font-bold">{t("add")}</h2>
          <TypeForm onDone={() => setAdding(false)} />
        </Card>
      ) : (
        <Button variant="outline" className="self-start" onClick={() => setAdding(true)}>
          <Plus className="size-4" aria-hidden="true" />
          {t("add")}
        </Button>
      )}
    </div>
  );
}

function TypeRow({ type }: { type: AdminEvidenceType }) {
  const t = useTranslations("admin.documentTypes");
  const locale = useLocale();
  const [editing, setEditing] = useState(false);
  const name = locale === "hi" ? type.nameHi : type.nameEn;
  const help = locale === "hi" ? (type.helpHi ?? type.helpEn) : type.helpEn;

  return (
    <div className="flex flex-col gap-3 p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <span className="flex flex-wrap items-center gap-2 font-semibold">
            {name}
            {type.isLocked && (
              <Badge className="[&>svg]:size-3">
                <Lock aria-hidden="true" />
                {t("locked")}
              </Badge>
            )}
          </span>
          <span className="text-xs text-muted-foreground">
            {locale === "hi" ? type.nameEn : type.nameHi} ·{" "}
            {t("documents", { count: Number(type.documentCount) })}
          </span>
          {help && <span className="text-sm text-muted-foreground">{help}</span>}
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Badge variant={type.isRequired ? "accent" : "neutral"}>
            {type.isRequired ? t("required") : t("optional")}
          </Badge>
          {!type.isActive && <Badge variant="danger">{t("off")}</Badge>}
          {!type.hindiReviewed && <Badge>{t("hindiDraft")}</Badge>}
          <Button
            variant="ghost"
            size="icon"
            aria-label={t("edit", { name })}
            aria-expanded={editing}
            onClick={() => setEditing((v) => !v)}
          >
            <Pencil className="size-4" aria-hidden="true" />
          </Button>
        </div>
      </div>
      {editing && <TypeForm type={type} onDone={() => setEditing(false)} />}
    </div>
  );
}

function TypeForm({ type, onDone }: { type?: AdminEvidenceType; onDone: () => void }) {
  const t = useTranslations("admin.documentTypes");
  const { run, pending, error } = useMutation();
  const [category, setCategory] = useState(type?.category ?? "community");
  const [nameEn, setNameEn] = useState(type?.nameEn ?? "");
  const [nameHi, setNameHi] = useState(type?.nameHi ?? "");
  const [helpEn, setHelpEn] = useState(type?.helpEn ?? "");
  const [helpHi, setHelpHi] = useState(type?.helpHi ?? "");
  const [sortOrder, setSortOrder] = useState(String(type?.sortOrder ?? 100));
  const [isRequired, setIsRequired] = useState(type?.isRequired ?? false);
  const [isActive, setIsActive] = useState(type?.isActive ?? true);
  const [hindiReviewed, setHindiReviewed] = useState(false);
  const locked = Boolean(type?.isLocked);
  const valid = nameEn.trim() !== "" && nameHi.trim() !== "";

  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (!valid) return;
        const body = {
          category,
          nameEn,
          nameHi,
          helpEn,
          helpHi,
          sortOrder: Number(sortOrder) || 0,
          isRequired,
          isActive,
          hindiReviewed,
        };
        void run(
          () =>
            type
              ? browserApi.PUT("/api/v1/admin/evidence-types/{id}", {
                  params: { path: { id: type.id } },
                  body,
                })
              : browserApi.POST("/api/v1/admin/evidence-types", { body }),
          { onSuccess: onDone },
        );
      }}
    >
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          label={t("nameEn")}
          required
          maxLength={120}
          value={nameEn}
          onChange={(e) => setNameEn(e.target.value)}
        />
        <Input
          label={t("nameHi")}
          required
          maxLength={120}
          lang="hi"
          value={nameHi}
          onChange={(e) => setNameHi(e.target.value)}
        />
        <Textarea
          label={t("helpEn")}
          hint={t("helpHint")}
          maxLength={500}
          value={helpEn}
          onChange={(e) => setHelpEn(e.target.value)}
        />
        <Textarea
          label={t("helpHi")}
          maxLength={500}
          lang="hi"
          value={helpHi}
          onChange={(e) => setHelpHi(e.target.value)}
        />
        <label className="flex flex-col gap-1.5 text-sm font-medium">
          {t("category")}
          <select value={category} onChange={(e) => setCategory(e.target.value)} className={fieldClass}>
            {CATEGORIES.map((c) => (
              <option key={c} value={c}>
                {t(`categories.${c}`)}
              </option>
            ))}
          </select>
        </label>
        <Input
          label={t("order")}
          hint={t("orderHint")}
          type="number"
          min={0}
          max={10000}
          inputMode="numeric"
          value={sortOrder}
          onChange={(e) => setSortOrder(e.target.value)}
        />
      </div>
      <div className="flex flex-wrap gap-5">
        <label className="flex min-h-11 items-center gap-2 text-sm font-medium">
          <input
            type="checkbox"
            className="size-4"
            checked={isRequired}
            disabled={locked}
            onChange={(e) => setIsRequired(e.target.checked)}
          />
          {t("requiredLabel")}
        </label>
        <label className="flex min-h-11 items-center gap-2 text-sm font-medium">
          <input
            type="checkbox"
            className="size-4"
            checked={isActive}
            disabled={locked}
            onChange={(e) => setIsActive(e.target.checked)}
          />
          {t("activeLabel")}
        </label>
      </div>
      {type && !type.hindiReviewed && (
        <HindiReviewedCheckbox checked={hindiReviewed} onChange={setHindiReviewed} />
      )}
      <p className="text-xs text-muted-foreground">{locked ? t("lockedHelp") : t("changesHelp")}</p>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={!valid}>
          {type ? t("save") : t("create")}
        </Button>
        <Button type="button" variant="ghost" onClick={onDone}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
