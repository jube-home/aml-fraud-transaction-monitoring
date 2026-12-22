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

import { join } from 'node:path'
import process from 'node:process'
import { defineConfig, devices } from '@playwright/test'

const builds = join(process.cwd(), 'test-results', 'sw-builds')
const port = 4179

export default defineConfig({
  testDir: './e2e-sw',
  outputDir: 'test-results/sw',
  timeout: 90 * 1000,
  expect: { timeout: 15 * 1000 },
  workers: 1,
  reporter: 'list',
  use: { baseURL: `http://localhost:${port}`, headless: true },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command: `node scripts/serveBuild.mjs ${join(builds, 'a')} ${join(builds, 'b')} ${port}`,
    url: `http://localhost:${port}/__state`,
    reuseExistingServer: false,
    timeout: 30 * 1000,
  },
})
