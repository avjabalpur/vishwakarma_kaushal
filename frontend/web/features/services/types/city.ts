/** The city a visitor last chose on the services pages (a live city id), remembered for a year. */
export const CITY_COOKIE = "vk_city";
export const CITY_COOKIE_DAYS = 365;

/** A city as the picker shows it: id and its name in the current language. */
export type CityOption = { id: string; name: string };
