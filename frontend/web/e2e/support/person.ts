import { expect, type Browser, type BrowserContextOptions, type Page } from "@playwright/test";

/** The API accepts this code while no SMS vendor is chosen (never in Production). */
const CODE = "010101";
export const SUPER_ADMIN_PHONE = "9999999999"; // development seed

/** A new Indian mobile number for every person, so runs never share data. */
export function newPhone(): string {
  return `7${Math.floor(Math.random() * 1e9)
    .toString()
    .padStart(9, "0")}`;
}

/** What is on screen now: Next.js keeps earlier pages hidden in the document. */
export const main = (page: Page) => page.locator("main:visible");

/** Someone with their own browser session. Any page that breaks (script error or server error) fails the test. */
export async function openAs(browser: Browser, options: BrowserContextOptions) {
  const context = await browser.newContext(options);
  const page = await context.newPage();
  const problems: string[] = [];
  page.on("pageerror", (error) => problems.push(`script error on ${page.url()}: ${error.message}`));
  page.on("response", (response) => {
    if (response.status() >= 500) problems.push(`${response.status()} from ${response.url()}`);
  });
  return { page, problems };
}

/** Fills in the sign-in form that is on screen and waits until it has been left. */
export async function signIn(page: Page, phone: string) {
  const form = main(page);
  await form.getByLabel("Mobile number").fill(phone);
  await form.getByRole("button", { name: "Send code" }).click();
  await form.getByLabel("6-digit code").fill(CODE);
  await form.getByRole("button", { name: "Verify and sign in" }).click();
  await page.waitForURL((url) => !url.pathname.includes("/login"));
}

/** The page must fit the screen: no sideways scrolling. */
export async function expectNoSidewaysScroll(page: Page) {
  const extra = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  expect(extra, `${page.url()} is ${extra}px wider than the screen`).toBeLessThanOrEqual(0);
}
