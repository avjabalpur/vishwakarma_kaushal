import type { Locale } from "./routing";

import sharedEn from "@/messages/en.json";
import sharedHi from "@/messages/hi.json";
import homeEn from "@/features/home/i18n/en.json";
import homeHi from "@/features/home/i18n/hi.json";
import searchEn from "@/features/search/i18n/en.json";
import searchHi from "@/features/search/i18n/hi.json";
import servicesEn from "@/features/services/i18n/en.json";
import servicesHi from "@/features/services/i18n/hi.json";
import providersEn from "@/features/providers/i18n/en.json";
import providersHi from "@/features/providers/i18n/hi.json";
import authEn from "@/features/auth/i18n/en.json";
import authHi from "@/features/auth/i18n/hi.json";
import adminEn from "@/features/admin/i18n/en.json";
import adminHi from "@/features/admin/i18n/hi.json";
import providerOnboardingEn from "@/features/provider-onboarding/i18n/en.json";
import providerOnboardingHi from "@/features/provider-onboarding/i18n/hi.json";
import providerPanelEn from "@/features/provider-panel/i18n/en.json";
import providerPanelHi from "@/features/provider-panel/i18n/hi.json";
import notificationsEn from "@/features/notifications/i18n/en.json";
import notificationsHi from "@/features/notifications/i18n/hi.json";
import settingsEn from "@/features/settings/i18n/en.json";
import settingsHi from "@/features/settings/i18n/hi.json";
import announcementsEn from "@/features/announcements/i18n/en.json";
import announcementsHi from "@/features/announcements/i18n/hi.json";
import promotionsEn from "@/features/promotions/i18n/en.json";
import promotionsHi from "@/features/promotions/i18n/hi.json";
import referralsEn from "@/features/referrals/i18n/en.json";
import referralsHi from "@/features/referrals/i18n/hi.json";
import customerOnboardingEn from "@/features/customer-onboarding/i18n/en.json";
import customerOnboardingHi from "@/features/customer-onboarding/i18n/hi.json";
import addressesEn from "@/features/addresses/i18n/en.json";
import addressesHi from "@/features/addresses/i18n/hi.json";
import bookingsEn from "@/features/bookings/i18n/en.json";
import bookingsHi from "@/features/bookings/i18n/hi.json";
import reviewsEn from "@/features/reviews/i18n/en.json";
import reviewsHi from "@/features/reviews/i18n/hi.json";
import portfolioEn from "@/features/portfolio/i18n/en.json";
import portfolioHi from "@/features/portfolio/i18n/hi.json";
import feedbackEn from "@/features/feedback/i18n/en.json";
import feedbackHi from "@/features/feedback/i18n/hi.json";
import complaintsEn from "@/features/complaints/i18n/en.json";
import complaintsHi from "@/features/complaints/i18n/hi.json";
import commissionEn from "@/features/commission/i18n/en.json";
import commissionHi from "@/features/commission/i18n/hi.json";
import legalEn from "@/features/legal/i18n/en.json";
import legalHi from "@/features/legal/i18n/hi.json";

/**
 * Message registry: app-level shared text (common, layout, errors, validation) plus one namespace per feature.
 * Adding a feature = one line per language here. Hindi text is a draft until reviewed (CLAUDE.md section 7).
 */
const en = {
  ...sharedEn,
  home: homeEn,
  search: searchEn,
  services: servicesEn,
  providers: providersEn,
  auth: authEn,
  admin: adminEn,
  providerOnboarding: providerOnboardingEn,
  providerPanel: providerPanelEn,
  notifications: notificationsEn,
  settings: settingsEn,
  announcements: announcementsEn,
  promotions: promotionsEn,
  referrals: referralsEn,
  customerOnboarding: customerOnboardingEn,
  addresses: addressesEn,
  bookings: bookingsEn,
  reviews: reviewsEn,
  portfolio: portfolioEn,
  feedback: feedbackEn,
  complaints: complaintsEn,
  commission: commissionEn,
  legal: legalEn,
};

const hi: typeof en = {
  ...sharedHi,
  home: homeHi,
  search: searchHi,
  services: servicesHi,
  providers: providersHi,
  auth: authHi,
  admin: adminHi,
  providerOnboarding: providerOnboardingHi,
  providerPanel: providerPanelHi,
  notifications: notificationsHi,
  settings: settingsHi,
  announcements: announcementsHi,
  promotions: promotionsHi,
  referrals: referralsHi,
  customerOnboarding: customerOnboardingHi,
  addresses: addressesHi,
  bookings: bookingsHi,
  reviews: reviewsHi,
  portfolio: portfolioHi,
  feedback: feedbackHi,
  complaints: complaintsHi,
  commission: commissionHi,
  legal: legalHi,
};

export type Messages = typeof en;

const byLocale: Record<Locale, Messages> = { en, hi };

export function getMessages(locale: Locale): Messages {
  return byLocale[locale];
}
