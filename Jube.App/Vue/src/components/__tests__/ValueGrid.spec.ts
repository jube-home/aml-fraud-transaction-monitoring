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
import type { ValueConfig } from '../../valueGrid/model'
import ValueGrid from '../ValueGrid.vue'

vi.mock('../DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `value-${action}-${row.id}`,
  ),
}))

const config: ValueConfig = {
  endpoint: '/api/EntityAnalysisModelListValue',
  readParameter: 'entityAnalysisModelListId',
  parentField: 'entityAnalysisModelListId',
  parentKind: 12,
  valueFields: [{ field: 'listValue', title: 'Value', type: 'string' }],
}

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

function gated(pattern: RegExp): () => void {
  const base = globalThis.fetch
  let release!: () => void
  const held = new Promise<void>((done) => {
    release = done
  })

  globalThis.fetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
    if (pattern.test(String(input))) await held

    return base(input, init)
  }) as typeof fetch

  return release
}

async function mount(pending: boolean): Promise<Harness> {
  stub = stubApi([
    [
      'GET',
      /\/api\/EntityAnalysisModelListValue/,
      () => ({
        status: 200,
        body: [{ id: 5, listValue: 'abc', deleteExpiryDate: null, deletedUser: null }],
      }),
    ],
    [
      'POST',
      /\/api\/EntityApproval\/ValueStatus$/,
      () => ({
        status: 200,
        body: [
          {
            kind: 12,
            entityId: 5,
            currentVersion: 2,
            effectiveVersion: 1,
            pending,
            rejected: false,
            canApprove: pending,
            makerUser: 'maker',
            approvalsRecorded: 0,
            approvalsRequired: 1,
            note: null,
            returnedNote: null,
          },
        ],
      }),
    ],
  ])

  return mountWith(ValueGrid, { config, parentId: 3 })
}

function press(testId: string): void {
  ;(harness!.byTestId(testId) as HTMLElement).click()
}

describe('ValueGrid repeated clicks', () => {
  it('sends one approval when Approve is pressed twice before the first answer', async () => {
    harness = await mount(true)
    const release = gated(/\/api\/EntityApproval\/Approve$/)

    press('value-approve-5')
    await harness.settle()
    press('value-approve-5')
    await harness.settle()
    release()
    await harness.settle()

    expect(stub!.calls.filter((c) => c.path.endsWith('/EntityApproval/Approve'))).toHaveLength(1)
  })

  it('sends one save when Save is pressed twice before the first answer', async () => {
    harness = await mount(false)
    const release = gated(/\/api\/EntityAnalysisModelListValue$/)

    press('value-edit-5')
    await harness.settle()
    press('value-save-5')
    await harness.settle()
    press('value-save-5')
    await harness.settle()
    release()
    await harness.settle()

    expect(stub!.calls.filter((c) => c.method === 'PUT')).toHaveLength(1)
  })
})

describe('ValueGrid row buttons', () => {
  it('offers the decision alone on a value the user can decide', async () => {
    harness = await mount(true)

    expect(harness.byTestId('value-approve-5')).not.toBeNull()
    expect(harness.byTestId('value-reject-5')).not.toBeNull()
    expect(harness.byTestId('value-edit-5')).toBeNull()
    expect(harness.byTestId('value-delete-5')).toBeNull()
  })

  it('offers Edit and Delete alone on a value with nothing to decide', async () => {
    harness = await mount(false)

    expect(harness.byTestId('value-edit-5')).not.toBeNull()
    expect(harness.byTestId('value-delete-5')).not.toBeNull()
    expect(harness.byTestId('value-approve-5')).toBeNull()
    expect(harness.byTestId('value-reject-5')).toBeNull()
  })
})

describe('ValueGrid CSV upload', () => {
  it('offers no CSV upload when the config names none', async () => {
    harness = await mount(false)

    expect(harness.byTestId('value-csv')).toBeNull()
  })

  it('offers the file upload and the template link when the config names a CSV route', async () => {
    stub = stubApi([['GET', /\/api\//, () => ({ status: 200, body: [] })]])
    harness = await mountWith(ValueGrid, {
      config: {
        ...config,
        csv: {
          endpoint: '/api/EntityAnalysisModelListCsvFileUpload',
          template: '/templates/EntityAnalysisModelListValueTemplate.csv',
        },
      },
      parentId: 3,
    })

    expect(harness.byTestId('file-upload-input')).not.toBeNull()
    expect(harness.byTestId('value-csv-template')?.getAttribute('href')).toBe(
      '/templates/EntityAnalysisModelListValueTemplate.csv',
    )
  })
})

describe('ValueGrid create button', () => {
  it('is the one primary action, last in the toolbar above the grid', async () => {
    harness = await mount(false)

    const toolbar = harness.byTestId('value-toolbar')!
    const buttons = [...toolbar.querySelectorAll('button')]

    expect(buttons.at(-1)?.dataset.testid).toBe('value-add')
    expect(toolbar.querySelectorAll('.btn-primary')).toHaveLength(1)
    expect(toolbar.nextElementSibling?.getAttribute('data-testid')).toBe('grid-stub')
  })

  it('is disabled with its reason while a row is open', async () => {
    harness = await mount(false)
    const add = harness.byTestId('value-add') as HTMLButtonElement

    expect(add.disabled).toBe(false)
    expect(add.parentElement?.getAttribute('title')).toBeNull()

    press('value-add')
    await harness.settle()

    expect(add.disabled).toBe(true)
    expect(add.parentElement?.getAttribute('title')).toBeTruthy()
    expect(harness.byTestId('value-save-0')).not.toBeNull()
  })
})
