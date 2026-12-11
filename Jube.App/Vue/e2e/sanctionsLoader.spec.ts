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
import AxeBuilder from '@axe-core/playwright'
import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'
import { me } from './hierarchyStub'
import { settleAnimations } from './support'

interface Seen {
  imports: { url: string; body: string; token: string | undefined }[]
  reads: string[]
  lists: string[]
}

const guid = '0f8fad5b-d9cb-469f-a165-70867728950e'

const pending = {
  guid,
  sanctionEntrySourceId: 3,
  statusId: 1,
  fileName: 'sdn.csv',
  startDate: null,
  endDate: null,
  totalRows: null,
  insertedCount: null,
  revivedCount: null,
  unchangedCount: null,
  removedCount: null,
  rejectedCount: null,
  error: null,
  createdUser: 'Administrator',
  createdDate: '2026-11-26T10:00:00Z',
}

const succeeded = {
  ...pending,
  statusId: 3,
  startDate: '2026-11-26T10:00:01Z',
  endDate: '2026-11-26T10:00:03Z',
  totalRows: 120,
  insertedCount: 41,
  revivedCount: 7,
  unchangedCount: 63,
  removedCount: 15,
  rejectedCount: 9,
}

const failure = {
  ...pending,
  statusId: 4,
  startDate: '2026-11-26T10:00:01Z',
  endDate: '2026-11-26T10:00:02Z',
  error: 'The file has a row with too few columns.',
}

const downloaded = {
  ...succeeded,
  guid: '7c9e6679-7425-40de-944b-e07fc1f90ae7',
  fileName: null,
  createdUser: 'Loader',
  createdDate: '2026-11-25T02:00:00Z',
}

async function stub(
  page: Page,
  options: {
    landlord?: boolean
    status?: number
    json?: object
    legacy?: boolean
    end?: object
  } = {},
) {
  const seen: Seen = { imports: [], reads: [], lists: [] }
  const end = options.end ?? succeeded
  let ended = false

  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, landlord: options.landlord ?? true } }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/TenantRegistry/1', (route) =>
    route.fulfill({ json: { id: 1, name: 'Tenant one' } }),
  )
  await page.route('**/api/TenantRegistry/ByFilter*', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Tenant one' }] }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 'tok' } }))
  await page.route('**/api/SanctionEntrySource', (route) =>
    route.fulfill({
      json: [
        { id: 3, name: 'OFAC SDN' },
        { id: 4, name: 'UK HMT' },
      ],
    }),
  )
  await page.route('**/api/SanctionEntrySource/*/Import', (route) => {
    seen.imports.push({
      url: route.request().url(),
      body: route.request().postData() ?? '',
      token: route.request().headers()['x-xsrf-token'],
    })

    if (options.status && options.status !== 200) {
      return route.fulfill({ status: options.status, json: options.json ?? {} })
    }

    return options.legacy
      ? route.fulfill({ status: 200, body: '' })
      : route.fulfill({ status: 202, json: pending })
  })
  await page.route(/\/api\/SanctionEntryImport\/ByGuid\//, (route) => {
    seen.reads.push(route.request().url())
    ended = seen.reads.length > 1

    return route.fulfill({ json: ended ? end : pending })
  })
  await page.route(/\/api\/SanctionEntryImport(\?.*)?$/, (route) => {
    seen.lists.push(route.request().url())

    if (seen.imports.length === 0 || options.legacy) return route.fulfill({ json: [downloaded] })

    return route.fulfill({ json: [ended ? end : pending, downloaded] })
  })

  return seen
}

async function open(page: Page) {
  await page.goto('/administration/sanctions-loader')
  await expect(page.getByTestId('sanctions-loader')).toBeVisible()
}

const csv = (name = 'sdn.csv', text = 'a,b\n1,2\n') => ({
  name,
  mimeType: 'text/csv',
  buffer: Buffer.from(text),
})

test.describe('Sanctions loader', () => {
  test.use({ viewport: { width: 1300, height: 1000 } })

  test('uploads the file for the chosen source with the antiforgery header', async ({ page }) => {
    const seen = await stub(page)
    await open(page)

    await expect(page.getByTestId('sanctions-source')).toHaveValue('3')
    await page.getByTestId('sanctions-source').selectOption('4')
    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()

    await expect(page.getByTestId('sanctions-loaded')).toContainText('sdn.csv')
    await expect(page.getByTestId('sanctions-import-status')).toHaveText('Pending')
    expect(seen.imports).toHaveLength(1)
    expect(seen.imports[0]!.token).toBe('tok')
    expect(seen.imports[0]!.url).toMatch(/\/api\/SanctionEntrySource\/4\/Import$/)
    expect(seen.imports[0]!.body).not.toMatch(/name="id"/)
    expect(seen.imports[0]!.body).toContain('name="files"; filename="sdn.csv"')
  })

  test('follows the queued import to its end and shows its counts', async ({ page }) => {
    const seen = await stub(page)
    await open(page)

    await expect(page.getByTestId('sanctions-imports')).toContainText('Downloaded by the loader')
    await expect(page.getByTestId('sanctions-imports-count')).toHaveText('1')

    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()

    await expect(page.getByTestId('sanctions-loaded')).toContainText('sdn.csv')
    await expect(page.getByTestId('sanctions-import-status')).toHaveText('Pending')
    await expect(page.getByTestId('sanctions-import-counts')).toHaveCount(0)
    await expect(page.getByTestId('sanctions-imports-count')).toHaveText('2')

    await expect(page.getByTestId('sanctions-import-status')).toHaveText('Succeeded', {
      timeout: 15_000,
    })
    await expect(page.getByTestId('sanctions-import-totalRows')).toHaveText('120')
    await expect(page.getByTestId('sanctions-import-insertedCount')).toHaveText('41')
    await expect(page.getByTestId('sanctions-import-revivedCount')).toHaveText('7')
    await expect(page.getByTestId('sanctions-import-unchangedCount')).toHaveText('63')
    await expect(page.getByTestId('sanctions-import-removedCount')).toHaveText('15')
    await expect(page.getByTestId('sanctions-import-rejectedCount')).toHaveText('9')
    await expect(page.getByTestId('sanctions-import-error')).toHaveCount(0)
    await expect(page.getByTestId('sanctions-imports')).toContainText('Succeeded')
    await expect(page.getByTestId('sanctions-imports')).not.toContainText('Pending')

    expect(seen.reads).toHaveLength(2)
    expect(seen.reads[0]).toContain(`/api/SanctionEntryImport/ByGuid/${guid}`)
    expect(seen.lists.every((url) => url.endsWith('?sanctionEntrySourceId=3'))).toBe(true)
  })

  test('shows the reason when the queued import fails', async ({ page }) => {
    await stub(page, { end: failure })
    await open(page)

    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()

    await expect(page.getByTestId('sanctions-import-status')).toHaveText('Failed', {
      timeout: 15_000,
    })
    await expect(page.getByTestId('sanctions-import-error')).toContainText(
      'The file has a row with too few columns.',
    )
    await expect(page.getByTestId('sanctions-import-counts')).toHaveCount(0)
  })

  test('says the file is loaded when the server queues nothing', async ({ page }) => {
    const seen = await stub(page, { legacy: true })
    await open(page)

    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()

    await expect(page.getByTestId('sanctions-loaded')).toHaveText('Loaded sdn.csv.')
    await expect(page.getByTestId('sanctions-import')).toHaveCount(0)
    expect(seen.reads).toHaveLength(0)
  })

  test('refuses a missing, mistyped or empty file without calling the server', async ({ page }) => {
    const seen = await stub(page)
    await open(page)

    await page.getByTestId('file-upload-send').click()
    await expect(page.getByTestId('file-upload-problem')).toContainText('Choose a file first.')

    await page.getByTestId('file-upload-input').setInputFiles(csv('list.xlsx'))
    await page.getByTestId('file-upload-send').click()
    await expect(page.getByTestId('file-upload-problem')).toContainText('Only .csv files')

    await page.getByTestId('file-upload-input').setInputFiles(csv('empty.csv', ''))
    await page.getByTestId('file-upload-send').click()
    await expect(page.getByTestId('file-upload-problem')).toContainText('is empty')

    expect(seen.imports).toHaveLength(0)
  })

  test('shows the reasons the server refuses a file with', async ({ page }) => {
    await stub(page, {
      status: 400,
      json: { errors: [{ propertyName: 'File', errorMessage: 'The file has no header row.' }] },
    })
    await open(page)

    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()

    await expect(page.getByTestId('sanctions-problems')).toContainText(
      'The file has no header row.',
    )
    await expect(page.getByTestId('file-upload-send')).toBeEnabled()
  })

  test('shows the message of the server when an import is already active', async ({ page }) => {
    const seen = await stub(page, {
      status: 400,
      json: {
        errors: [
          {
            propertyName: 'files',
            errorMessage: 'An import is already pending or running for this source.',
            errorCode: 'ImportAlreadyActive',
          },
        ],
      },
    })
    await open(page)

    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()

    await expect(page.getByTestId('sanctions-problems')).toContainText(
      'An import is already pending or running for this source.',
    )
    await expect(page.getByTestId('sanctions-import')).toHaveCount(0)
    expect(seen.reads).toHaveLength(0)
  })

  test('says so when the server refuses the user', async ({ page }) => {
    await stub(page, { status: 403 })
    await open(page)

    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()

    await expect(page.getByTestId('sanctions-problems')).toContainText('Only the landlord')
  })

  test('offers no upload to anyone but the landlord', async ({ page }) => {
    await stub(page, { landlord: false })
    await open(page)

    await expect(page.getByTestId('sanctions-refused')).toBeVisible()
    await expect(page.getByTestId('file-upload')).toHaveCount(0)
    await expect(page.getByTestId('sanctions-imports')).toHaveCount(0)
  })

  test('has no accessibility violations', async ({ page }) => {
    await stub(page)
    await open(page)
    await page.getByTestId('file-upload-send').click()
    await expect(page.getByTestId('file-upload-problem')).toBeVisible()
    await expect(page.getByTestId('sanctions-imports')).toBeVisible()
    await settleAnimations(page)

    const scan = await new AxeBuilder({ page }).analyze()

    expect(scan.violations).toEqual([])

    await page.getByTestId('file-upload-input').setInputFiles(csv())
    await page.getByTestId('file-upload-send').click()
    await expect(page.getByTestId('sanctions-import-counts')).toBeVisible({ timeout: 15_000 })
    await settleAnimations(page)

    const followed = await new AxeBuilder({ page }).analyze()

    expect(followed.violations).toEqual([])
  })
})
