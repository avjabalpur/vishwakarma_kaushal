"use client";

import { MapPin, Search } from "lucide-react";
import { useTranslations } from "next-intl";
import { useState, type FormEvent } from "react";
import { Button } from "@/components/ui/button";
import { useRouter } from "@/i18n/navigation";
import { buildSearchQuery } from "../lib/search-params";

/**
 * Service + location search. Static inputs for now (no maps/geocoding API); it navigates to the services page
 * with the search in the URL, so results pages can be shared and work without JavaScript later.
 */
export function SearchForm() {
  const t = useTranslations("search");
  const router = useRouter();
  const [service, setService] = useState("");
  const [location, setLocation] = useState("");

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    router.push({ pathname: "/services", query: buildSearchQuery({ service, location }) });
  }

  return (
    <form
      role="search"
      aria-label={t("label")}
      onSubmit={submit}
      className="flex w-full flex-col gap-2 rounded-(--radius-card) bg-surface p-2 shadow-(--shadow-card) sm:flex-row sm:items-center"
    >
      <label className="flex h-12 shrink-0 items-center gap-2 rounded-(--radius-control) px-3 focus-within:bg-background sm:flex-1 sm:shrink">
        <Search className="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
        <span className="sr-only">{t("serviceLabel")}</span>
        <input
          value={service}
          onChange={(event) => setService(event.target.value)}
          placeholder={t("servicePlaceholder")}
          className="h-full w-full min-w-0 bg-transparent text-base text-foreground placeholder:text-muted-foreground focus:outline-none"
        />
      </label>
      <span className="hidden h-8 w-px bg-border sm:block" aria-hidden="true" />
      <label className="flex h-12 shrink-0 items-center gap-2 rounded-(--radius-control) px-3 focus-within:bg-background sm:flex-1 sm:shrink">
        <MapPin className="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
        <span className="sr-only">{t("locationLabel")}</span>
        <input
          value={location}
          onChange={(event) => setLocation(event.target.value)}
          placeholder={t("locationPlaceholder")}
          autoComplete="address-level2"
          className="h-full w-full min-w-0 bg-transparent text-base text-foreground placeholder:text-muted-foreground focus:outline-none"
        />
      </label>
      <Button type="submit" variant="accent" size="lg" className="sm:px-8">
        {t("submit")}
      </Button>
    </form>
  );
}
