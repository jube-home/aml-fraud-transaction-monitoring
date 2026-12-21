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
import { forgetViewStates } from '../../story/viewState'
import ModelsTable from '../ModelsTable.vue'

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub((action) => action),
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
  forgetViewStates()
})

describe('ModelsTable', () => {
  it('claims no number of models while they are still loading', async () => {
    stub = stubApi([
      ['GET', /\/api\/Me$/, () => ({ status: 200, body: { permissions: [] } })],
      ['GET', /\/api\/FormModel/, () => ({ status: 503 })],
    ])
    harness = await mountWith(ModelsTable, {})
    await harness.settle()

    expect(harness.byTestId('models-table')).not.toBeNull()
    expect(harness.byTestId('models-count')).toBeNull()
  })

  it('keeps the search typed when the list is mounted again after a trip to a record', async () => {
    stub = stubApi([
      ['GET', /\/api\/Me$/, () => ({ status: 200, body: { permissions: [] } })],
      ['GET', /\/api\/FormModel/, () => ({ status: 503 })],
    ])
    harness = await mountWith(ModelsTable, {})
    await harness.settle()

    const input = harness.byTestId('models-search') as HTMLInputElement

    input.value = 'fraud'
    input.dispatchEvent(new Event('input'))
    await harness.settle()
    harness.unmount()

    harness = await mountWith(ModelsTable, {})
    await harness.settle()

    expect((harness.byTestId('models-search') as HTMLInputElement).value).toBe('fraud')
  })
})
