/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

import process from 'node:process'
import { defineConfig, devices } from '@playwright/test'

if (!process.env.JUBE_WALK_PASSWORD) {
  throw new Error(
    'Set JUBE_WALK_PASSWORD (and JUBE_WALK_BASE_URL) to walk the pages against a live stack.',
  )
}

export default defineConfig({
  testDir: './e2e',
  testMatch: 'processScenarios.spec.ts',
  outputDir: 'test-results/process-walk',
  timeout: 180 * 1000,
  expect: { timeout: 15 * 1000 },
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [['list'], ['json', { outputFile: 'test-results/process-walk/report.json' }]],
  use: {
    baseURL: process.env.JUBE_WALK_BASE_URL ?? 'http://127.0.0.1:5001',
    viewport: { width: 1440, height: 1000 },
    actionTimeout: 15 * 1000,
    colorScheme: 'light',
    locale: 'en-GB',
    timezoneId: 'UTC',
    headless: true,
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 1000 } },
    },
  ],
})
