/** Brand and navigation. Text shown to users comes from translations; these are keys and URLs. */
export const site = {
  name: "Vishwakarma Kaushal",
  nameHi: "विश्वकर्मा कौशल",
  shortMark: "VK",
} as const;

export const mainNavigation = [
  { href: "/", labelKey: "home" },
  { href: "/services", labelKey: "services" },
  { href: "/#how-it-works", labelKey: "howItWorks" },
  { href: "/#join-as-professional", labelKey: "forProfessionals" },
] as const;

export type MainNavigationKey = (typeof mainNavigation)[number]["labelKey"];
