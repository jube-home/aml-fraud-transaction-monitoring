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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import ModelsPage from '../ModelsPage.vue'

const me = vi.fn()
const push = vi.fn()
let query: Record<string, string> = {}

vi.mock('vue-router', () => ({
  useRoute: () => ({ query }),
  useRouter: () => ({ push, replace: vi.fn() }),
}))

vi.mock('../../auth/me', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-models-tabs-test'], queryFn: () => me() },
}))

vi.mock('../../composables/useStoryPath', () => ({
  useStoryPath: () => ({ start: undefined, generation: 0, remember: vi.fn() }),
}))

const stub = vi.hoisted(() => (testid: string) => async () => {
  const { defineComponent, h } = await import('vue')

  return { default: defineComponent({ setup: () => () => h('div', { 'data-testid': testid }) }) }
})

vi.mock('../../models/ModelsWaitingPanel.vue', stub('waiting'))
vi.mock('../../models/ModelStory.vue', stub('story'))
vi.mock('../../overrides/OverridesTab.vue', stub('overrides'))
vi.mock('../../overrides/useOverridesAwaiting', async () => {
  const { ref } = await import('vue')

  return {
    useOverridesAwaiting: () => ({
      rows: ref([{ name: 'AccountId = A1' }, { name: 'AccountId = A1 / Velocity' }]),
    }),
  }
})

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  query = {}
  vi.clearAllMocks()
})

const tabs = (): string[] =>
  [...(harness?.root.querySelectorAll('[role="tab"]') ?? [])].map((tab) => tab.textContent!.trim())

describe('ModelsPage tabs', () => {
  it('keeps the waiting panel above the tabs and shows the models tab by default', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [2, 3, 44] })
    harness = await mountWith(ModelsPage, {})

    expect(tabs()).toHaveLength(2)
    expect(harness.byTestId('waiting')).not.toBeNull()
    expect(harness.byTestId('story')).not.toBeNull()
    expect(harness.byTestId('overrides')).toBeNull()
  })

  it('shows the overrides tab, with the count awaiting, when asked for', async () => {
    query = { tab: 'overrides' }
    me.mockResolvedValue({ landlord: false, permissions: [2, 3, 44] })
    harness = await mountWith(ModelsPage, {})

    expect(harness.byTestId('overrides')).not.toBeNull()
    expect(harness.byTestId('story')).toBeNull()
    expect(tabs()[1]).toContain('2')
  })

  it('shows no tab strip to a person who may only work with overrides, and lands them on overrides', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [2] })
    harness = await mountWith(ModelsPage, {})

    expect(tabs()).toEqual([])
    expect(harness.byTestId('overrides')).not.toBeNull()
  })

  it('shows no tab strip to a person who may not work with overrides', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [3] })
    harness = await mountWith(ModelsPage, {})

    expect(tabs()).toEqual([])
    expect(harness.byTestId('story')).not.toBeNull()
  })
})
