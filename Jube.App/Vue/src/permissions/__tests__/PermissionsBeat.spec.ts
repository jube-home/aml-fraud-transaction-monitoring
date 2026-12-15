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
import PermissionsBeat from '../PermissionsBeat.vue'

vi.mock('../PermissionAllocation.vue', async () => {
  const { ref: reactive } = await import('vue')

  const state = reactive(false)

  return {
    default: defineComponent({
      props: { roleRegistryId: { type: Number, default: undefined } },
      setup(props, { expose }) {
        expose({
          get dirty() {
            return state.value
          },
        })

        return () =>
          h(
            'button',
            { 'data-testid': 'allocation', onClick: () => (state.value = !state.value) },
            String(props.roleRegistryId),
          )
      },
    }),
  }
})

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('PermissionsBeat', () => {
  it('shows the permission allocation for the role it is given', async () => {
    harness = await mountWith(PermissionsBeat, { roleRegistryId: 8 })

    expect(harness.byTestId('allocation')!.textContent).toBe('8')
  })

  it('tells its parent when the allocation becomes dirty and when it is clean again', async () => {
    harness = await mountWith(PermissionsBeat, { roleRegistryId: 8 }, ['dirty'])

    harness.byTestId('allocation')!.click()
    await harness.settle()
    harness.byTestId('allocation')!.click()
    await harness.settle()

    expect(harness.mounted.emitted.dirty).toEqual([[true], [false]])
  })
})
