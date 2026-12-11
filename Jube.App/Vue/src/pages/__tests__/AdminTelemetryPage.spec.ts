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
import { defineComponent, h, ref } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { useConfirmStore } from '../../stores/confirm'
import AdminTelemetryPage from '../AdminTelemetryPage.vue'

const me = vi.fn()
const replace = vi.fn()
let areaQuery: string | undefined

const guards = vi.hoisted(() => ({
  update: undefined as ((to: { query: object }, from: { query: object }) => unknown) | undefined,
}))

vi.mock('vue-router', () => ({
  onBeforeRouteUpdate: (guard: typeof guards.update) => {
    guards.update = guard
  },
  useRoute: () => ({ query: { area: areaQuery } }),
  useRouter: () => ({ replace }),
}))

vi.mock('../../auth/me', () => ({
  meQueryOptions: {
    queryKey: ['me-telemetry-test'],
    queryFn: () => me(),
  },
}))

const panel = ref(false)

vi.mock('../../components/CrudPanel.vue', async () => {
  const { inject } = await import('vue')
  const { dirtyScopeKey } = await import('../../composables/dirtyScopeKey')

  return {
    default: defineComponent({
      props: { area: { type: String, default: '' } },
      setup: (props) => {
        inject(dirtyScopeKey, undefined)?.add(panel)

        return () => h('div', { 'data-testid': 'crud-panel', 'data-area': props.area })
      },
    }),
  }
})

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  vi.clearAllMocks()
  areaQuery = undefined
  panel.value = false
})

describe('AdminTelemetryPage', () => {
  it('shows the tabs and the first area to the landlord', async () => {
    me.mockResolvedValue({ landlord: true, permissions: [] })
    harness = await mountWith(AdminTelemetryPage, {})

    expect(harness.byTestId('adminTelemetry-denied')).toBeNull()
    expect(harness.byTestId('crud-panel')?.getAttribute('data-area')).toBe(
      'OpenTelemetryLogCounter',
    )
  })

  it('opens the area named in the address for the landlord', async () => {
    areaQuery = 'OpenTelemetryExclude'
    me.mockResolvedValue({ landlord: true, permissions: [] })
    harness = await mountWith(AdminTelemetryPage, {})

    expect(harness.byTestId('crud-panel')?.getAttribute('data-area')).toBe('OpenTelemetryExclude')
  })

  it('denies a tenant user even with every permission and never mounts the panel', async () => {
    me.mockResolvedValue({
      landlord: false,
      permissions: Array.from({ length: 45 }, (_, i) => i + 1),
    })
    harness = await mountWith(AdminTelemetryPage, {})

    expect(harness.byTestId('adminTelemetry-denied')).not.toBeNull()
    expect(harness.byTestId('crud-panel')).toBeNull()
  })

  it('denies when the identity cannot be read', async () => {
    me.mockRejectedValue(new Error('offline'))
    harness = await mountWith(AdminTelemetryPage, {})

    expect(harness.byTestId('adminTelemetry-denied')).not.toBeNull()
    expect(harness.byTestId('crud-panel')).toBeNull()
  })

  it('asks before a change of tab drops an unsaved form, and only then', async () => {
    me.mockResolvedValue({ landlord: true, permissions: [] })
    harness = await mountWith(AdminTelemetryPage, {})
    const confirm = useConfirmStore(harness.pinia)
    const from = { query: {} }
    const to = { query: { area: 'OpenTelemetryExclude' } }

    expect(guards.update?.(to, from)).toBe(true)

    panel.value = true

    expect(guards.update?.(from, from)).toBe(true)

    const answer = guards.update?.(to, from) as Promise<boolean>

    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await expect(answer).resolves.toBe(false)
  })
})
