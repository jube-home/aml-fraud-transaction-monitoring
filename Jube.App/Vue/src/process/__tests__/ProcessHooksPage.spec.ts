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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { areaFieldControls } from '../../formModel/areaFieldControls'
import ProcessHooksPage from '../ProcessHooksPage.vue'

const me = vi.fn()
let controls: Record<string, unknown> | undefined

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-hooks-test'], queryFn: () => me() },
}))

vi.mock('../../components/CrudPanel.vue', () => ({
  default: defineComponent({
    props: {
      area: { type: String, default: '' },
      fieldControls: { type: Object, default: undefined },
    },
    setup: (props) => () => {
      controls = props.fieldControls as Record<string, unknown> | undefined

      return h('div', { 'data-testid': 'crud-panel', 'data-area': props.area })
    },
  }),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  controls = undefined
  vi.clearAllMocks()
})

describe('ProcessHooksPage', () => {
  it('denies someone without permission 85 and never mounts the form', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    harness = await mountWith(ProcessHooksPage, {})

    expect(harness.byTestId('hooks-denied')).not.toBeNull()
    expect(harness.byTestId('crud-panel')).toBeNull()
  })

  it('mounts the generic form for the ProcessHook area for permission 85', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    harness = await mountWith(ProcessHooksPage, {})

    expect(harness.byTestId('adminProcessHooks-page')).not.toBeNull()
    expect(harness.byTestId('hooks-denied')).toBeNull()
    expect(harness.byTestId('crud-panel')?.getAttribute('data-area')).toBe('ProcessHook')
  })

  it('swaps only the process and the variable mapping for its own controls, wherever the hook form is shown', () => {
    expect(Object.keys(areaFieldControls('ProcessHook') ?? {}).sort()).toEqual([
      'definitionKey',
      'variableMapping',
    ])
    expect(areaFieldControls('CaseWorkflow')).toBeUndefined()
  })
})
