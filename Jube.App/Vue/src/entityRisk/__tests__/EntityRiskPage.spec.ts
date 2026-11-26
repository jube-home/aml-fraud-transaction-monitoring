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
import { defineComponent, h } from 'vue'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import EntityRiskPage from '../EntityRiskPage.vue'

vi.mock('../../components/DataGrid.vue', () => ({
  default: defineComponent({ setup: () => () => h('div') }),
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

function fill(selector: string, value: string): void {
  const input = harness!.root.querySelector(selector) as HTMLInputElement

  expect(input, selector).not.toBeNull()
  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
}

describe('EntityRiskPage proposal', () => {
  it('sends no score when the score was typed and then cleared instead of an empty string', async () => {
    stub = stubApi([
      [
        'GET',
        /^\/api\/Me$/,
        () => ({ status: 200, body: { userName: 'alex', permissions: [18, 80], landlord: false } }),
      ],
      ['GET', /\/api\/EntityRiskRating\/Requests$/, () => ({ status: 200, body: [] })],
      ['GET', /\/api\/EntityRiskRating\/Due$/, () => ({ status: 200, body: [] })],
      ['POST', /\/api\/EntityRiskRating\/Set$/, () => ({ status: 200, body: {} })],
    ])
    harness = await mountWith(EntityRiskPage, {})

    fill('[data-testid="entity-risk-key-name"]', 'AccountId')
    fill('[data-testid="entity-risk-key-value"]', 'A-1')
    fill('[data-testid="entity-risk-reason"]', 'Adverse media')
    fill('input[type="number"][step="any"]', '5')
    await harness.settle()
    fill('input[type="number"][step="any"]', '')
    await harness.settle()
    ;(harness.byTestId('entity-risk-propose') as HTMLButtonElement).click()
    await harness.settle()

    const call = stub.calls.find((c) => c.path.endsWith('/EntityRiskRating/Set'))

    expect(call).toBeDefined()
    expect((call!.body as { score: unknown }).score).toBeNull()
  })
})
