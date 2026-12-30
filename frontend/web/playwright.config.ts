import { tmpdir } from "node:os";
import path from "node:path";
import { defineConfig } from "@playwright/test";

/**
 * Browser tests of the real website and API together. They start their own copies (site 3100, API 5293) with their own
 * database, so a development site, API and database that are open at the same time are never touched. The installed
 * Chrome is used; no browser is downloaded.
 */
const SITE = "http://localhost:3100";
const API = "http://localhost:5293";
const DATABASE =
  process.env.VK_E2E_DATABASE ??
  "Host=localhost;Port=5432;Database=vishwakarma_kaushal_e2e;Username=postgres;Password=postgress"; // local only

export default defineConfig({
  testDir: "./e2e",
  outputDir: "./e2e/.results",
  timeout: 120_000,
  expect: { timeout: 10_000 },
  workers: 2,
  forbidOnly: !!process.env.CI,
  reporter: [["list"]],
  use: {
    baseURL: SITE,
    channel: "chrome",
    locale: "en-IN",
    timezoneId: "Asia/Kolkata",
    actionTimeout: 10_000,
    navigationTimeout: 20_000,
    screenshot: "only-on-failure",
    trace: "retain-on-failure",
  },
  projects: [
    { name: "phone", use: { viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true } },
    { name: "laptop", use: { viewport: { width: 1280, height: 850 } } },
  ],
  // Started in this order: the site reads the API while it is built.
  webServer: [
    {
      command: "dotnet run -c Release --no-launch-profile --project ../../backend/src/VishwakarmaKaushal.Api",
      url: `${API}/health/ready`,
      timeout: 240_000,
      env: {
        ASPNETCORE_ENVIRONMENT: "Development",
        ASPNETCORE_URLS: API,
        ConnectionStrings__Database: DATABASE,
        Cors__AllowedOrigins__0: SITE,
        RateLimiting__OtpRequestsPerMinutePerIp: "1000",
        Otp__ResendCooldownSeconds: "0", // both sizes sign in the same admin
        Otp__MaxRequestsPerHour: "1000",
        Storage__LocalPath: path.join(tmpdir(), "vk-e2e-uploads"),
        Logging__LogLevel__Default: "Warning",
      },
    },
    {
      command: "pnpm build && pnpm start --port 3100",
      url: SITE,
      timeout: 300_000,
      env: {
        NEXT_DIST_DIR: ".next-e2e",
        API_BASE_URL: API,
        NEXT_PUBLIC_API_BASE_URL: API,
        NEXT_PUBLIC_SITE_URL: SITE,
      },
    },
  ],
});
