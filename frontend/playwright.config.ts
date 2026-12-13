import { defineConfig } from '@playwright/test'

/**
 * E2E against a running stack - by default the Quarkus showcase (http://localhost:8090) on a fresh database:
 *   docker compose -f showcase/docker-compose.yml up -d --build --wait
 *   yarn e2e                                  # or E2E_BASE_URL=http://localhost:8092 yarn e2e for showcase-ef
 * Uses the installed Chrome (channel "chrome"), so Playwright downloads no browser.
 */
export default defineConfig({
  testDir: './e2e',
  workers: 1,
  fullyParallel: false,
  retries: 0,
  reporter: 'list',
  outputDir: './test-results',
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:8090',
    channel: 'chrome',
    viewport: { width: 1440, height: 900 },
    locale: 'pl-PL',
    timezoneId: 'Europe/Warsaw',
    trace: 'retain-on-failure',
  },
})
