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

if (!process.env.JUBE_STACK_PASSWORD) {
  throw new Error(
    'Set JUBE_STACK_PASSWORD (and JUBE_STACK_BASE_URL) to run the journeys against a running, seeded stack of your own. They create, change and close records.',
  )
}

const live = process.env.JUBE_STACK_LIVE === 'true'

export default defineConfig({
  testDir: './e2e-stack',
  outputDir: process.env.JUBE_STACK_OUTPUT ?? 'test-results/stack',
  timeout: 240 * 1000,
  expect: { timeout: 30 * 1000 },
  fullyParallel: false,
  workers: 1,
  retries: Number(process.env.JUBE_STACK_RETRIES ?? 0),
  forbidOnly: !!process.env.CI,
  reporter: [['list']],
  use: {
    baseURL: process.env.JUBE_STACK_BASE_URL ?? 'http://127.0.0.1:5001',
    actionTimeout: 30 * 1000,
    colorScheme: 'light',
    locale: 'en-GB',
    timezoneId: 'UTC',
    headless: true,
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
  },
  projects: [
    {
      name: 'stack-users',
      testMatch: 'users.setup.ts',
    },
    live
      ? {
          name: 'live',
          testMatch: '**/*.live.ts',
          dependencies: ['stack-users'],
          retries: 2,
          use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 1000 } },
        }
      : {
          name: 'stack',
          testMatch: '**/*.spec.ts',
          dependencies: ['stack-users'],
          use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 1000 } },
        },
  ],
})
