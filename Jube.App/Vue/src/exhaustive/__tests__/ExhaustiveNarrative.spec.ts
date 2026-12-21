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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import ExhaustiveNarrative from '../ExhaustiveNarrative.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const narrative = {
  holistic: ['Overall it works.', 'It is stable.'],
  groups: { Amounts: ['Amounts drive the score.'] },
}

function server(body: object = narrative, status = 200) {
  api = stubApi([['GET', /^\/api\/Chart\/Exhaustive\/Narrative\/12$/, () => ({ status, body })]])
}

describe('ExhaustiveNarrative', () => {
  it('reads the narrative of the instance and shows the holistic paragraphs when no group is chosen', async () => {
    server()
    harness = await mountWith(ExhaustiveNarrative, { instanceId: 12, group: null, version: 'v1' })

    expect(api!.calls.map((call) => call.path)).toEqual(['/api/Chart/Exhaustive/Narrative/12'])
    expect(harness.byTestId('narrative-holistic')!.querySelectorAll('p')).toHaveLength(2)
    expect(harness.byTestId('narrative-holistic')!.textContent).toContain('Overall it works.')
  })

  it('shows the paragraphs of the chosen group instead', async () => {
    server()
    harness = await mountWith(ExhaustiveNarrative, {
      instanceId: 12,
      group: 'Amounts',
      version: 'v1',
    })

    expect(harness.byTestId('narrative-Amounts')!.textContent).toBe('Amounts drive the score.')
    expect(harness.byTestId('narrative-holistic')).toBeNull()
  })

  it('shows nothing for a group the narrative does not cover', async () => {
    server()
    harness = await mountWith(ExhaustiveNarrative, {
      instanceId: 12,
      group: 'Unknown',
      version: 'v1',
    })

    expect(harness.byTestId('narrative-Unknown')).toBeNull()
  })

  it('shows nothing when the narrative cannot be read', async () => {
    server({}, 500)
    harness = await mountWith(ExhaustiveNarrative, { instanceId: 12, group: null, version: 'v1' })

    expect(harness.byTestId('narrative-holistic')).toBeNull()
  })
})
