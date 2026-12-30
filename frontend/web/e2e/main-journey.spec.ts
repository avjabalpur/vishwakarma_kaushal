import { expect, test, type Page } from "@playwright/test";
import { expectNoSidewaysScroll, main, newPhone, openAs, signIn, SUPER_ADMIN_PHONE } from "./support/person";

/** A one-pixel picture used as the identity document: never real evidence. */
const DOCUMENT = {
  name: "document.png",
  mimeType: "image/png",
  buffer: Buffer.from(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==",
    "base64",
  ),
};

const button = (page: Page, name: string | RegExp) => main(page).getByRole("button", { name });

/** The other person changed something: load the page again and check it still fits. */
async function reload(page: Page) {
  await page.reload();
  await expectNoSidewaysScroll(page);
}

test("a professional registers, is approved, is booked by a new customer, finishes the work and is paid", async ({
  browser,
  viewport,
  isMobile,
  hasTouch,
}) => {
  const device = { viewport, isMobile, hasTouch, locale: "en-IN" };
  const professionalName = `Test Welder ${newPhone().slice(-6)}`;
  const professional = await openAs(browser, device);
  const admin = await openAs(browser, device);
  const customer = await openAs(browser, device);

  await test.step("the professional registers and sends the application", async () => {
    const { page } = professional;
    await page.goto("/provider/onboarding");
    await signIn(page, newPhone());
    await main(page).getByLabel("Your name (shown to customers)").fill(professionalName);
    await button(page, "Start registration").click();

    await main(page).getByLabel("City you work from").selectOption({ label: "Jaipur" });
    await main(page).getByLabel("Years of experience").fill("5");
    await button(page, "Save and continue").click();

    await button(page, /^Welding & fabrication/i).click();
    const service = main(page)
      .getByRole("listitem")
      .filter({ has: page.getByLabel("Gate & grill fabrication", { exact: true }) })
      .last();
    await service.getByLabel("Gate & grill fabrication", { exact: true }).check();
    await service.getByLabel("Price type").selectOption({ label: "Fixed price" });
    await service.getByLabel(/^Price \(₹\)/).fill("5000");
    await button(page, "Save and continue").click();

    await main(page)
      .getByLabel(/^Sub-community/)
      .fill("Test");
    await button(page, "Save and continue").click();

    await main(page)
      .getByRole("checkbox", { name: /I agree that these/ })
      .check();
    const aadhaar = main(page)
      .getByRole("listitem")
      .filter({ hasText: /Aadhaar/ })
      .first();
    await aadhaar.locator('input[type="file"]').setInputFiles(DOCUMENT);
    await expect(aadhaar.getByText("Uploaded")).toBeVisible();
    await page.goto("/provider/onboarding?step=review");
    await button(page, "Submit application").click();
    await expect(main(page).getByText("Application submitted")).toBeVisible();
    await expectNoSidewaysScroll(page);
  });

  await test.step("the admin approves the application", async () => {
    const { page } = admin;
    await page.goto("/admin/applications");
    await signIn(page, SUPER_ADMIN_PHONE);
    await main(page).getByRole("link", { name: professionalName }).first().click();
    await main(page)
      .getByRole("radio", { name: /^Approve/ })
      .check();
    await button(page, "Confirm decision").click();
    await expect(main(page).getByText("Approved", { exact: true }).first()).toBeVisible();
    await reload(professional.page);
    await expect(main(professional.page).getByText("You're approved!")).toBeVisible();
  });

  await test.step("a new customer chooses the professional, signs in, is welcomed and books them", async () => {
    const { page } = customer;
    await page.goto("/services");
    await main(page).getByRole("combobox").first().selectOption({ label: "Jaipur" });
    await expect(main(page).getByText("Available in Jaipur")).toBeVisible();
    await main(page)
      .getByRole("link", { name: /Gate & grill fabrication/i })
      .first()
      .click();
    await main(page).getByRole("textbox", { name: "Search" }).fill(professionalName);
    await button(page, "Search").click();
    await expect(main(page).getByRole("heading", { name: /^1 / })).toBeVisible();
    const card = main(page).getByRole("listitem").filter({ hasText: professionalName }).last();
    await card.getByRole("link", { name: /Book/ }).click();

    // Signing in and the welcome steps must lead back to the chosen professional, never to a blank page.
    await signIn(page, newPhone());
    await main(page)
      .getByLabel(/^Your name/)
      .fill("Test Customer");
    await main(page)
      .getByLabel(/^Your city/)
      .selectOption({ label: "Jaipur" });
    await main(page)
      .getByRole("checkbox", { name: /I agree/ })
      .check();
    await button(page, "Continue").click();
    await main(page).locator('input[autocomplete="address-line1"]').fill("Test House 9");
    await main(page)
      .getByLabel(/locality|area/i)
      .first()
      .fill("Test Nagar");
    await main(page)
      .getByLabel(/pincode/i)
      .fill("302001");
    await button(page, "Save and continue").click();

    await expect(main(page).getByRole("heading", { level: 1, name: /^Book / })).toBeVisible();
    await expect(main(page).getByText(professionalName).first()).toBeVisible();
    await main(page)
      .getByRole("checkbox", { name: /10 am – 12 pm/ })
      .check();
    await main(page).getByLabel("Describe the work").fill("Test booking");
    await button(page, "Send booking request").click();
    await page.waitForURL(/\/customer\/bookings\/[0-9a-f-]{36}/);
    await expect(main(page).getByText("Waiting for the professional").first()).toBeVisible();
    await expectNoSidewaysScroll(page);
  });

  const work = professional.page;
  const mine = customer.page;

  await test.step("the professional accepts, prices extra work and the customer agrees", async () => {
    await work.goto(`/provider/bookings/${mine.url().split("/").pop()}`);
    await main(work)
      .getByRole("radio", { name: /10 am – 12 pm/ })
      .check();
    await button(work, "Accept booking").click();
    await button(work, "I've arrived, start").click();
    await button(work, "Price extra work").click();
    await main(work).getByLabel("Amount (₹)").fill("1000");
    await button(work, "Send price").click();
    await expect(main(work).getByText("Waiting for the customer").first()).toBeVisible();

    await reload(mine);
    await button(mine, "Accept price").click();
    await expect(main(mine).getByText("₹6,000").first()).toBeVisible();
  });

  await test.step("the work is finished with the customer's code", async () => {
    const code = await main(mine)
      .getByText(/^\d{4}$/)
      .innerText();
    await reload(work);
    await main(work).getByLabel("Customer's 4-digit code").fill(code);
    await button(work, "Finish the work").click();
    await expect(main(work).getByText("Completed").first()).toBeVisible();
  });

  await test.step("the payment is recorded and the customer confirms it", async () => {
    await button(work, "Record a payment").click();
    await main(work).getByLabel("Amount received (₹)").fill("6000");
    await main(work).getByLabel("Paid by").selectOption({ label: "UPI" });
    await button(work, "Save payment").click();
    await expect(main(work).getByText("Waiting for the customer to confirm")).toBeVisible();

    await reload(mine);
    await button(mine, "Yes, I paid").click();
    await expect(main(mine).getByText("Confirmed by you")).toBeVisible();
  });

  await test.step("the customer rates the work and the platform fee is shown", async () => {
    // The stars cover the radio buttons, as for everyone who taps them.
    await main(mine)
      .getByRole("radio", { name: /^4 out of 5/ })
      .check({ force: true });
    await button(mine, "Submit rating").click();
    await expect(button(mine, "Submit rating")).toHaveCount(0);

    await work.goto("/provider/payments");
    await expect(main(work).getByText("₹300").first()).toBeVisible(); // 5% of 6,000
    await expectNoSidewaysScroll(work);
  });

  expect([...professional.problems, ...admin.problems, ...customer.problems]).toEqual([]);
});
