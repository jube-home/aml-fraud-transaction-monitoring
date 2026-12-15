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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import VisualisationDirectory from '../VisualisationDirectory.vue'

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `${action}-${row.guid}`,
  ),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const entries = [
  { id: 1, guid: 'a', name: 'Sales overview', contextKindId: 1 },
  { id: 2, guid: 'b', name: 'Case load', contextKindId: 1 },
  { id: 3, guid: 'c', name: 'Hidden', contextKindId: 2 },
]

const allEntries = [
  ...entries.map((entry) => ({ ...entry, active: true })),
  { id: 9, guid: 'z', name: 'hello', contextKindId: 1, active: false },
]

const summary = [
  {
    registryId: 1,
    datasourceCount: 4,
    parameterCount: 2,
    lastExecutionDate: '2026-12-05T10:00:00Z',
    failuresInWindow: 3,
    windowDays: 14,
  },
]

const defaultState = {
  areaId: 1,
  provisioned: false,
  templateCount: 23,
  pristineCount: 0,
  editedCount: 0,
  missingCount: 23,
}

async function mountDirectory(
  permissions: number[] = [28],
  entriesReply: unknown = entries,
): Promise<Harness> {
  api = stubApi([
    ['GET', /\/api\/DefaultProvision\/1$/, () => ({ status: 200, body: defaultState })],
    ['GET', /\/api\/Me$/, () => ({ status: 200, body: { permissions } })],
    ['GET', /Summary/, () => ({ status: 200, body: summary })],
    ['GET', /GetByShowInDirectory/, () => ({ status: 200, body: entriesReply })],
    ['GET', /VisualisationRegistry$/, () => ({ status: 200, body: allEntries })],
  ])
  harness = await mountWith(VisualisationDirectory, {}, ['open', 'edit'])

  return harness
}

describe('VisualisationDirectory', () => {
  it('lists the shown visualisations as table rows with the usage figures', async () => {
    const page = await mountDirectory()

    expect(page.byTestId('grid-row-a')).not.toBeNull()
    expect(page.byTestId('grid-row-b')).not.toBeNull()
    expect(page.byTestId('grid-row-c')).toBeNull()
    expect(page.byTestId('directory-count')).toBeNull()

    const sales = page.byTestId('grid-row-a')!

    expect(sales.querySelector('[data-field="name"]')!.textContent).toContain('Sales overview')
    expect(sales.querySelector('[data-field="tiles"]')!.textContent).toContain('4')
    expect(sales.querySelector('[data-field="parameters"]')!.textContent).toContain('2')
    expect(sales.querySelector('.badge-error')!.textContent).toBe('3')
    expect(page.byTestId('grid-row-b')!.querySelector('.badge-error')).toBeNull()
    expect(page.byTestId('directory-window-note')!.textContent).toContain('14')
    expect(page.root.querySelectorAll('[data-testid^="directory-group-"]')).toHaveLength(0)
  })

  it('shows a count only while the search box narrows the list', async () => {
    const page = await mountDirectory()

    const count = () => page.byTestId('directory-count')!.textContent!.trim()
    const box = page.byTestId('directory-search') as HTMLInputElement
    const type = async (value: string) => {
      box.value = value
      box.dispatchEvent(new Event('input', { bubbles: true }))
      await page.settle()
    }

    expect(page.byTestId('directory-count')).toBeNull()

    await type('case')
    expect(count()).toBe('1 visualisation')

    await type('nothing like it')
    expect(count()).toBe('no visualisations')

    await type('')
    expect(page.byTestId('directory-count')).toBeNull()
  })

  it('lists inactive visualisations only when the switch is on, and opens them as inactive', async () => {
    const page = await mountDirectory([28, 31])

    expect(page.byTestId('grid-row-z')).toBeNull()

    const toggle = page.byTestId('directory-include-inactive') as HTMLInputElement

    toggle.click()
    await page.settle()

    expect(page.byTestId('grid-row-z')).not.toBeNull()

    page.byTestId('open-z')!.click()
    await page.settle()

    expect(page.mounted.emitted.open).toEqual([['z', true]])
  })

  it('hides the inactive switch from someone who cannot create', async () => {
    const page = await mountDirectory([28])

    expect(page.byTestId('directory-include-inactive')).toBeNull()
  })

  it('opens a visualisation from its Open action', async () => {
    const page = await mountDirectory()

    page.byTestId('open-b')!.click()
    await page.settle()

    expect(page.mounted.emitted.open).toEqual([['b', false]])
  })

  it('offers New visualisation only to those permitted to create', async () => {
    const page = await mountDirectory([28, 31])

    page.byTestId('directory-new')!.click()
    await page.settle()

    expect(page.mounted.emitted.edit).toEqual([[{ kind: 'new' }]])

    page.unmount()
    harness = undefined
    api?.restore()

    const plain = await mountDirectory([28])

    expect(plain.byTestId('directory-new')).toBeNull()
  })
})

describe('VisualisationDirectory default reports', () => {
  const order = (page: Harness) =>
    [...page.root.querySelectorAll('[data-testid]')].map((node) => node.getAttribute('data-testid'))

  it('puts the provision button after Refresh and before New', async () => {
    const page = await mountDirectory([28, 31, 93])
    const ids = order(page)

    expect(ids.indexOf('default-provision-1')).toBeGreaterThan(ids.indexOf('directory-refresh'))
    expect(ids.indexOf('default-provision-1')).toBeLessThan(ids.indexOf('directory-new'))
  })

  it('gates the provision button and New independently', async () => {
    const onlyProvision = await mountDirectory([28, 93])

    expect(onlyProvision.byTestId('default-provision-1')).not.toBeNull()
    expect(onlyProvision.byTestId('directory-new')).toBeNull()

    onlyProvision.unmount()
    api?.restore()

    const onlyNew = await mountDirectory([28, 31])

    expect(onlyNew.byTestId('directory-new')).not.toBeNull()
    expect(onlyNew.byTestId('default-provision-1')).toBeNull()
  })

  it('keeps the toolbar to search, count and refresh without either permission', async () => {
    const page = await mountDirectory([28])
    const buttons = [...page.root.querySelectorAll('button')].map((node) =>
      node.getAttribute('data-testid'),
    )

    expect(page.byTestId('default-provision-1')).toBeNull()
    expect(page.byTestId('directory-new')).toBeNull()
    expect(page.byTestId('directory-refresh')!.classList.contains('ms-auto')).toBe(true)
    expect(buttons.filter((id) => id?.startsWith('directory-'))).toContain('directory-refresh')
  })

  it('still offers the provision button when the directory is empty', async () => {
    const page = await mountDirectory([28, 93], [])

    expect(page.byTestId('directory-empty')).not.toBeNull()
    expect(page.byTestId('default-provision-1')).not.toBeNull()
  })
})
