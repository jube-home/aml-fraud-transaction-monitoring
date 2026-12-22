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

import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'

const me = {
  userName: 'alex',
  landlord: false,
  permissions: [38],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const status = { pending: 1, running: 2, succeeded: 3, cancelled: 6 } as const

interface Job {
  statusId: number
  listed: boolean
  starts: number
  cancels: number
}

async function stub(page: Page, initial: Partial<Job> = {}) {
  const job: Job = {
    statusId: status.running,
    listed: false,
    starts: 0,
    cancels: 0,
    ...initial,
  }
  const operation = () => ({
    guid: 'o1',
    preservationOperationKindId: 3,
    statusId: job.statusId,
    createdUser: 'alex',
    packageGuid: job.statusId === status.succeeded ? 'p1' : null,
  })
  const stored = {
    guid: 'p1',
    statusId: 3,
    fileName: 'job.jemp',
    sizeBytes: 13,
    receivedBytes: 13,
    chunkBytes: 1024,
    chunkCount: 1,
    receivedChunks: 1,
  }

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: me }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/Preservation/Summary', (route) =>
    route.fulfill({
      json: {
        totalBytes: 0,
        minimumPasswordLength: 12,
        maximumExportBytes: 104857600,
        warnings: [],
        sections: [],
      },
    }),
  )
  await page.route(
    (url) => url.pathname.startsWith('/api/PreservationPackage'),
    (route) => {
      const path = new URL(route.request().url()).pathname

      if (route.request().method() === 'DELETE') return route.fulfill({ status: 204 })

      return path.endsWith('/Chunk/0')
        ? route.fulfill({
            json: { sequence: 0, content: Buffer.from('package-bytes').toString('base64') },
          })
        : route.fulfill({ json: stored })
    },
  )
  await page.route(
    (url) => url.pathname.startsWith('/api/PreservationOperation'),
    async (route) => {
      const path = new URL(route.request().url()).pathname
      const method = route.request().method()

      if (path.endsWith('/Cancel')) {
        job.cancels += 1
        job.statusId = status.cancelled

        return route.fulfill({ json: operation() })
      }

      if (method === 'POST') {
        job.starts += 1

        return route.fulfill({ json: operation() })
      }

      if (path === '/api/PreservationOperation')
        return route.fulfill({ json: job.listed ? [operation()] : [] })

      await new Promise((resolve) => setTimeout(resolve, 200))

      return route.fulfill({ json: operation() })
    },
  )

  return job
}

async function startExport(page: Page) {
  await page.goto('/administration/preservation?tab=move')
  await page.getByTestId('export-password').fill('correct-horse-battery')
  await page.getByTestId('download-button').click()
}

test.describe('Preservation jobs', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  test('shows the job while it runs and downloads the package when it finishes', async ({
    page,
  }) => {
    const job = await stub(page)

    await startExport(page)
    await expect(page.getByTestId('export-progress')).toBeVisible()

    const download = page.waitForEvent('download')

    job.statusId = status.succeeded

    expect((await download).suggestedFilename()).toBe('job.jemp')
    await expect(page.getByTestId('export-progress')).toHaveCount(0)
    expect(job.starts).toBe(1)
  })

  test('cancels a running job on request and says so', async ({ page }) => {
    const job = await stub(page)

    await startExport(page)
    await page.getByTestId('export-progress-cancel').click()

    await expect(page.getByTestId('export-progress')).toHaveCount(0)
    await expect(page.getByTestId('toasts')).toContainText('cancelled')
    expect(job.cancels).toBe(1)
  })

  test('picks a running job back up after a reload without starting another', async ({ page }) => {
    const job = await stub(page, { listed: true })

    await page.goto('/administration/preservation?tab=move')
    await expect(page.getByTestId('export-progress')).toBeVisible()
    await page.reload()
    await expect(page.getByTestId('export-progress')).toBeVisible()

    const download = page.waitForEvent('download')

    job.statusId = status.succeeded

    expect((await download).suggestedFilename()).toBe('job.jemp')
    expect(job.starts).toBe(0)
  })
})
