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
import { setLanguage, setTheme, settleAnimations } from './support'

const me = {
  userName: 'alex',
  landlord: false,
  permissions: [38],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const summary = {
  totalBytes: 9000,
  minimumPasswordLength: 12,
  warnings: [
    {
      code: 'InstancesNotFinished',
      message: 'Exhaustive instances that are queued or still training: Fraud.',
    },
  ],
  maximumExportBytes: 104857600,
  sections: [
    { key: 'models', count: 2, rows: 14, bytes: 4000 },
    { key: 'approvals', count: 3, rows: 0, bytes: 500 },
    { key: 'visualisations', count: 1, rows: 2, bytes: 700 },
    { key: 'roles', count: 2, rows: 6, bytes: 900 },
    { key: 'lists', count: 1, rows: 20, bytes: 1500 },
    { key: 'dictionaries', count: 1, rows: 5, bytes: 400 },
    { key: 'exhaustive', count: 1, rows: 3000, bytes: 250000 },
    { key: 'advancedAnalytics', count: 0, rows: 0, bytes: 0 },
    { key: 'exhaustiveTrainingDetail', count: 4000, rows: 90000, bytes: 3000000 },
    { key: 'datasetUploadContent', count: 1, rows: 0, bytes: 20000 },
  ],
}

const preview = (overrides: Record<string, unknown> = {}) => ({
  diff: {
    id: 7,
    diffKindId: 3,
    left: { snapshotId: null, label: 'Live', createdDate: null },
    right: { snapshotId: null, label: 'pkg', createdDate: null },
    identical: false,
    added: 3,
    removed: 1,
    changed: 2,
    unchanged: 40,
    referencesIgnored: 4,
    truncated: false,
    sections: [{ name: 'EntityAnalysisModel', added: 3, removed: 1, changed: 2, unchanged: 40 }],
    entries: [
      {
        section: 'EntityAnalysisModel',
        path: ['EntityAnalysisModel[Fraud]', 'EntityAnalysisModelTag[high]'],
        kindId: 3,
        changes: [{ property: 'Colour', before: 'red', after: 'blue' }],
        nestedCount: 0,
      },
      {
        section: 'RoleRegistry',
        path: ['RoleRegistry[Analyst]'],
        kindId: 1,
        changes: [],
        nestedCount: 2,
      },
    ],
  },
  packageVersion: 2,
  packageGuid: '11111111-1111-1111-1111-111111111111',
  warnings: [{ code: 'NoApprovalHistory', message: 'The package carries no approval history.' }],
  blockers: [],
  orphanedUsers: { count: 2, names: ['alex', 'sam'], importerStaysActive: true },
  optionsRecorded: true,
  options: ['exhaustive', 'lists'],
  ...overrides,
})

interface Options {
  summaryBody?: unknown
  invalidPackage?: boolean
  previewBody?: unknown
  importFails?: boolean
}

const operationKinds = { importPreview: 1, import: 2, export: 3 } as const

interface Sent {
  preservationOperationKindId: number
  password: string
  export?: Record<string, unknown>
  packageGuid?: string
}

const stored = (guid: string, sizeBytes: number) => ({
  guid,
  statusId: 3,
  fileName: guid === 'p-export' ? 'abc.jemp' : 'export.jemp',
  sizeBytes,
  receivedBytes: sizeBytes,
  chunkBytes: 1024,
  chunkCount: 1,
  receivedChunks: 1,
})

async function stub(page: Page, calls: string[] = [], options: Options = {}) {
  const sent: Sent[] = []

  await page.route('**/api/Me', (route) => route.fulfill({ json: me }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/Preservation/Summary', (route) =>
    route.fulfill({ json: options.summaryBody ?? summary }),
  )
  await page.route(
    (url) => url.pathname.startsWith('/api/PreservationPackage'),
    (route) => {
      const path = new URL(route.request().url()).pathname.replace('/api/PreservationPackage', '')
      const method = route.request().method()

      if (method === 'DELETE') return route.fulfill({ status: 204 })
      if (path === '') return route.fulfill({ json: stored('p-import', 5) })
      if (path === '/p-export') return route.fulfill({ json: stored('p-export', 13) })

      if (path === '/p-export/Chunk/0')
        return route.fulfill({
          json: { sequence: 0, content: Buffer.from('package-bytes').toString('base64') },
        })

      return route.fulfill({ json: stored('p-import', 5) })
    },
  )
  await page.route(
    (url) => url.pathname.startsWith('/api/PreservationOperation'),
    (route) => {
      if (route.request().method() === 'GET') return route.fulfill({ json: [] })

      const request = JSON.parse(route.request().postData()!) as Sent
      const kind = request.preservationOperationKindId
      const operation = {
        guid: `o${sent.length + 1}`,
        preservationOperationKindId: kind,
        statusId: 3,
        createdUser: 'alex',
      }

      sent.push(request)

      if (kind === operationKinds.export) {
        calls.push('Export')

        return route.fulfill({ json: { ...operation, packageGuid: 'p-export' } })
      }

      if (kind === operationKinds.importPreview) {
        calls.push('ImportPreview')

        return route.fulfill({
          json: options.invalidPackage
            ? {
                ...operation,
                statusId: 4,
                refusal: { message: 'Bad package', definitionKey: '', codes: ['InvalidFile'] },
              }
            : { ...operation, preview: options.previewBody ?? preview() },
        })
      }

      calls.push(`Import ${request.password === 'hunter2-hunter2' ? 'with-password' : 'other'}`)

      return route.fulfill({
        json: options.importFails
          ? { ...operation, statusId: 5 }
          : { ...operation, import: { skippedProcessDefinitions: [], warnings: [] } },
      })
    },
  )

  return sent
}

const exportedSwitches = (sent: Sent[]) => {
  const request = sent.find((one) => one.preservationOperationKindId === operationKinds.export)!

  return { password: request.password, ...request.export }
}

async function open(page: Page, password = 'correct-horse-battery') {
  await page.goto('/administration/preservation?tab=move')
  await expect(page.getByTestId('preservation-move')).toBeVisible()

  if (password) await page.getByTestId('export-password').fill(password)
}

async function choose(page: Page) {
  await page.getByTestId('import-file').setInputFiles({
    name: 'export.jemp',
    mimeType: 'application/octet-stream',
    buffer: Buffer.from('bytes'),
  })
}

test.describe('preservation move', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  test('shows what each switch carries and pre-selects every one of them', async ({ page }) => {
    await stub(page)
    await open(page)

    await expect(page.getByTestId('flag-lists-count')).toContainText('Items 1, nested 20')
    await expect(page.getByTestId('flag-lists-size')).toContainText('1.5 kB')

    for (const flag of [
      'visualisations',
      'roles',
      'lists',
      'dictionaries',
      'exhaustive',
      'exhaustiveTrainingDetail',
      'exhaustiveDatasetRows',
      'datasetUploadContent',
      'advancedAnalytics',
    ]) {
      await expect(page.getByTestId(`flag-${flag}-toggle`)).toBeChecked()
    }

    await expect(page.getByTestId('export-total')).toContainText('3.3 MB')

    await page.getByTestId('flag-exhaustive-toggle').uncheck()

    await expect(page.getByTestId('export-total')).toContainText('8 kB')
  })

  test('makes the large switches unavailable without Exhaustive and leaves them out', async ({
    page,
  }) => {
    const sent = await stub(page)

    await open(page)

    await expect(page.getByTestId('flag-exhaustiveTrainingDetail-toggle')).toBeEnabled()
    await expect(page.getByTestId('flag-datasetUploadContent-toggle')).toBeEnabled()
    await expect(page.getByTestId('flag-exhaustiveTrainingDetail-size')).toContainText('3 MB')
    await expect(page.getByTestId('export-limit')).toContainText('104.9 MB')

    await page.getByTestId('flag-exhaustive-toggle').uncheck()

    await expect(page.getByTestId('flag-exhaustiveTrainingDetail-toggle')).toBeDisabled()
    await expect(page.getByTestId('flag-datasetUploadContent-toggle')).toBeDisabled()

    const download = page.waitForEvent('download')

    await page.getByTestId('download-button').click()
    await download

    expect(exportedSwitches(sent)).toMatchObject({
      exhaustive: false,
      exhaustiveTrainingDetail: false,
      exhaustiveDatasetRows: false,
      datasetUploadContent: false,
    })
  })

  test('shows the warning about instances still training', async ({ page }) => {
    await stub(page)
    await open(page)

    await expect(page.getByTestId('export-warning-InstancesNotFinished')).toContainText('Fraud')
  })

  test('says what the previewed package was made with', async ({ page }) => {
    await stub(page)
    await open(page)
    await choose(page)
    await page.getByTestId('import-preview').click()

    await expect(page.getByTestId('preview-options')).toContainText('Exhaustive, Lists')
  })

  test('has one password box in each card and none above them', async ({ page }) => {
    await stub(page)
    await open(page, '')

    await expect(
      page.getByTestId('preservation-export').getByTestId('export-password'),
    ).toBeVisible()
    await expect(
      page.getByTestId('preservation-import').getByTestId('import-password'),
    ).toBeVisible()
    await expect(page.getByTestId('preservation-password')).toHaveCount(0)
    await expect(page.locator('input[type="password"]')).toHaveCount(2)
  })

  test('export waits for a twelve character password but a preview does not', async ({ page }) => {
    await stub(page)
    await open(page, '')
    await choose(page)

    await expect(page.getByTestId('export-password-short')).toContainText('12')
    await expect(page.getByTestId('download-button')).toBeDisabled()
    await expect(page.getByTestId('import-preview')).toBeEnabled()

    await page.getByTestId('import-password').fill('short')

    await expect(page.getByTestId('import-preview')).toBeEnabled()

    await page.getByTestId('export-password').fill('elevenchars')

    await expect(page.getByTestId('export-password-short')).toBeVisible()
    await expect(page.getByTestId('download-button')).toBeDisabled()

    await page.getByTestId('export-password').fill('twelve-chars')

    await expect(page.getByTestId('export-password-short')).toHaveCount(0)
    await expect(page.getByTestId('download-button')).toBeEnabled()
  })

  test("the import sends the import card's password, not the export card's", async ({ page }) => {
    const sent = await stub(page)

    await open(page, 'export-card-password')
    await page.getByTestId('import-password').fill('imp-5')
    await choose(page)
    await page.getByTestId('import-preview').click()
    await page.getByTestId('import-confirm').check()
    await page.getByTestId('import-run').click()

    await expect(page.getByTestId('import-done')).toBeVisible()
    expect(sent.map((request) => request.password)).toEqual(['imp-5', 'imp-5'])
  })

  test('Roles is pre-selected', async ({ page }) => {
    await stub(page)
    await open(page)

    await expect(page.getByTestId('flag-roles-toggle')).toBeChecked()
  })

  test('downloads a package with the chosen options and password', async ({ page }) => {
    const sent = await stub(page)

    await open(page)
    await page.getByTestId('export-password').fill('hunter2-hunter2')
    await page.getByTestId('flag-lists-toggle').uncheck()

    const download = page.waitForEvent('download')

    await page.getByTestId('download-button').click()

    expect((await download).suggestedFilename()).toBe('abc.jemp')
    expect(exportedSwitches(sent)).toMatchObject({
      password: 'hunter2-hunter2',
      lists: false,
      roles: true,
      exhaustive: true,
    })
  })

  test('previews an import before changing anything and imports only after confirmation', async ({
    page,
  }) => {
    const calls: string[] = []

    await stub(page, calls)
    await open(page)
    await page.getByTestId('import-password').fill('hunter2-hunter2')
    await choose(page)
    await page.getByTestId('import-preview').click()

    await expect(page.getByTestId('preview-added')).toHaveText('3')
    await expect(page.getByTestId('preview-removed')).toHaveText('1')
    await expect(page.getByTestId('preview-warning-NoApprovalHistory')).toBeVisible()
    await expect(page.getByTestId('preview-orphans')).toContainText(
      'Orphaned Preservation Import role: 2',
    )
    await expect(page.getByTestId('preview-orphans')).toContainText('You stay active')
    await expect(
      page.getByText('EntityAnalysisModel[Fraud] › EntityAnalysisModelTag[high]'),
    ).toBeVisible()
    await expect(page.getByTestId('import-run')).toBeDisabled()
    expect(calls).toEqual(['ImportPreview'])

    await page.getByTestId('import-confirm').check()
    await page.getByTestId('import-run').click()

    await expect(page.getByTestId('import-done')).toBeVisible()
    expect(calls).toEqual(['ImportPreview', 'Import with-password'])
    await expect(page.getByTestId('preservation-preview')).toHaveCount(0)
  })

  test('refuses to import when the preview has a blocker', async ({ page }) => {
    await stub(page, [], {
      previewBody: preview({
        blockers: [{ code: 'Privilege', message: 'You do not hold every permission.' }],
      }),
    })
    await open(page)
    await choose(page)
    await page.getByTestId('import-preview').click()

    await expect(page.getByTestId('preview-blocker')).toContainText('every permission')
    await expect(page.getByTestId('import-confirm')).toBeDisabled()
    await expect(page.getByTestId('import-run')).toBeDisabled()
  })

  test('says so when the file is not a valid package', async ({ page }) => {
    await stub(page, [], { invalidPackage: true })
    await open(page)
    await choose(page)
    await page.getByTestId('import-preview').click()

    await expect(page.getByTestId('import-problem')).toContainText('could not be read as a package')
    await expect(page.getByTestId('preservation-preview')).toHaveCount(0)
  })

  test('asks for a file before previewing', async ({ page }) => {
    await stub(page)
    await open(page)

    await expect(page.getByTestId('import-preview')).toBeDisabled()
  })

  test('drops a preview when the password changes so it cannot be imported stale', async ({
    page,
  }) => {
    await stub(page)
    await open(page)
    await choose(page)
    await page.getByTestId('import-preview').click()
    await expect(page.getByTestId('preservation-preview')).toBeVisible()

    await page.getByTestId('import-password').fill('changed')

    await expect(page.getByTestId('preservation-preview')).toHaveCount(0)
  })

  test('says so when the import itself fails', async ({ page }) => {
    await stub(page, [], { importFails: true })
    await open(page)
    await choose(page)
    await page.getByTestId('import-preview').click()
    await page.getByTestId('import-confirm').check()
    await page.getByTestId('import-run').click()

    await expect(page.getByTestId('import-problem')).toContainText(
      'could not be previewed or imported',
    )
    await expect(page.getByTestId('import-done')).toHaveCount(0)
  })
})

test.describe('preservation move accessibility', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  for (const theme of ['light', 'dark'] as const) {
    test(`has no violations with a preview open in the ${theme} theme`, async ({ page }) => {
      await stub(page)
      await open(page)
      await page.getByTestId('account-button').click()
      await setTheme(page, theme)
      await page.keyboard.press('Escape')
      await choose(page)
      await page.getByTestId('import-preview').click()
      await expect(page.getByTestId('preservation-preview')).toBeVisible()
      await settleAnimations(page)

      const results = await new AxeBuilder({ page })
        .include('[data-testid="preservation-move"]')
        .analyze()

      expect(
        results.violations.map(
          (v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90)).join(' | ')}`,
        ),
      ).toEqual([])
    })
  }

  test('has no violations in Arabic', async ({ page }) => {
    await stub(page)
    await open(page)
    await page.getByTestId('account-button').click()
    await setLanguage(page, 'ar')
    await page.keyboard.press('Escape')
    await choose(page)
    await page.getByTestId('import-preview').click()
    await expect(page.getByTestId('preservation-preview')).toBeVisible()
    await settleAnimations(page)

    const results = await new AxeBuilder({ page })
      .include('[data-testid="preservation-move"]')
      .analyze()

    expect(
      results.violations.map(
        (v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90)).join(' | ')}`,
      ),
    ).toEqual([])
  })
})
