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

import { afterEach, describe, expect, it } from 'vitest'
import type { Plugin } from 'vue'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { fieldAreaKey } from '../../formModel/fieldControlsKey'
import type { FormField } from '../../formModel/types'
import ArchiveKeyFieldControl from '../ArchiveKeyFieldControl.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const field = { name: 'reportTable', label: 'Archive Key', type: 'boolean' } as unknown as FormField

const guid = '0c000000-0000-4000-8000-000000000001'

const status = (patch: object) => ({
  hasRecord: true,
  statusId: 4,
  statusPhrase: 'History written',
  percent: 100,
  continuing: false,
  completedDate: '2026-11-26T09:00:00Z',
  withValue: 1200,
  errorMessage: null,
  guid: '0d000000-0000-4000-8000-000000000001',
  ...patch,
})

function inArea(area: string): Plugin {
  return { install: (app) => app.provide(fieldAreaKey, area) }
}

async function mountStatus(
  body: object,
  values: Record<string, unknown> = {},
  area = 'EntityAnalysisModelRequestXPath',
) {
  api = stubApi([['GET', /^\/api\/ArchiveKeyReindex\/ByField\//, () => ({ status: 200, body })]])
  harness = await mountWith(
    ArchiveKeyFieldControl,
    { field, values: { guid, reportTable: true, ...values } },
    [],
    [inArea(area)],
  )
  await harness.settle()
}

const line = () => harness!.byTestId('archive-key-status')

describe('ArchiveKeyFieldControl', () => {
  it('asks for the status of this field by its kind and guid', async () => {
    await mountStatus(status({}), {}, 'EntityAnalysisModelTtlCounter')

    expect(api!.calls.map((call) => call.path)).toEqual([
      `/api/ArchiveKeyReindex/ByField/13/${guid}`,
    ])
  })

  it('says keys are written for new transactions when flagged and nothing has been recorded yet', async () => {
    await mountStatus(status({ hasRecord: false, statusId: 0, statusPhrase: null }))

    expect(line()!.textContent).toContain('Keys are written for new transactions')
  })

  it('says nothing when not flagged and nothing has been recorded', async () => {
    await mountStatus(status({ hasRecord: false, statusId: 0 }), { reportTable: false })

    expect(line()).toBeNull()
  })

  it.each([
    [1, 'Awaiting synchronisation'],
    [2, 'Queued'],
  ])('shows the phrase for status %i', async (statusId, phrase) => {
    await mountStatus(status({ statusId, statusPhrase: phrase, completedDate: null }))

    expect(line()!.textContent!.trim()).toBe(phrase)
  })

  it('shows the phrase and the percentage while writing', async () => {
    await mountStatus(
      status({ statusId: 3, statusPhrase: 'Writing history', percent: 43, completedDate: null }),
    )

    expect(line()!.textContent!.trim()).toBe('Writing history 43%')
  })

  it('says history was written, with the date and the count of keys', async () => {
    await mountStatus(status({}))

    expect(line()!.textContent).toContain('History written')
    expect(line()!.textContent).toContain('1,200 keys')
    expect(line()!.getAttribute('role')).toBe('status')
  })

  it('shows the failure sentence as an alert', async () => {
    await mountStatus(status({ statusId: 5, errorMessage: 'The archive could not be read.' }))

    expect(line()!.textContent!.trim()).toBe('The archive could not be read.')
    expect(line()!.getAttribute('role')).toBe('alert')
    expect(line()!.className).toContain('text-error')
  })

  it('shows nothing for a retired record', async () => {
    await mountStatus(status({ statusId: 6 }))

    expect(line()).toBeNull()
  })

  it('does not ask for a record that has not been saved', async () => {
    api = stubApi([])
    harness = await mountWith(
      ArchiveKeyFieldControl,
      { field, values: { reportTable: true } },
      [],
      [inArea('EntityAnalysisModelRequestXPath')],
    )
    await harness.settle()

    expect(api.calls).toEqual([])
    expect(line()).toBeNull()
  })

  it('does not ask in an area that writes no keys', async () => {
    api = stubApi([])
    harness = await mountWith(
      ArchiveKeyFieldControl,
      { field, values: { guid, reportTable: true } },
      [],
      [inArea('EntityAnalysisModelSanction')],
    )
    await harness.settle()

    expect(api.calls).toEqual([])
  })
})
