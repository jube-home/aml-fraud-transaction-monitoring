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
import ValueGrid from '../ValueGrid.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('ValueGrid New on a later page', () => {
  it('shows the blank row', async () => {
    const values = Array.from({ length: 30 }, (_, index) => ({
      id: index + 1,
      listValue: `value-${index + 1}`,
      deleteExpiryDate: null,
      deletedUser: null,
    }))

    stub = stubApi([
      ['GET', /\/api\/EntityAnalysisModelListValue/, () => ({ status: 200, body: values })],
      ['POST', /\/api\/EntityApproval\/ValueStatus$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(ValueGrid, {
      config: {
        endpoint: '/api/EntityAnalysisModelListValue',
        readParameter: 'entityAnalysisModelListId',
        parentField: 'entityAnalysisModelListId',
        parentKind: 12,
        valueFields: [{ field: 'listValue', title: 'Value', type: 'string' }],
      },
      parentId: 3,
    })

    const page = () => harness!.byTestId('grid-pager-page')!.textContent!.trim()
    const next = () => harness!.byTestId('grid-pager-next') as HTMLButtonElement

    await vi.waitFor(() => expect(next().disabled).toBe(false))
    next().click()
    await vi.waitFor(() => expect(page()).toBe('Page 2 of 2'))
    ;(harness.byTestId('value-add') as HTMLButtonElement).click()
    await harness.settle()

    await vi.waitFor(() => expect(page()).toBe('Page 1 of 2'))
  })
})
