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
import { ref } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { QueryClient } from '@tanstack/vue-query'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { queryKeys } from '../../api/queryKeys'
import { changedFieldsKey } from '../../formModel/changedKey'
import { notePlatformHold } from '../../platformHold/platformHoldState'
import { useConfirmStore } from '../../stores/confirm'
import ReprocessingRuns from '../ReprocessingRuns.vue'
import type { ReprocessingRun } from '../types'

vi.mock('../ReprocessingRunsGrid.vue', async () => {
  const { defineComponent, h } = await import('vue')

  return { default: defineComponent({ setup: () => () => h('div') }) }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const props = { ruleId: 7, name: 'High value', active: true, sample: 100, value: 3, interval: 'd' }

beforeEach(() => notePlatformHold(false))

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  notePlatformHold(false)
})

interface Options {
  permissions?: number[]
  active?: boolean
  changed?: string[]
  runs?: Partial<ReprocessingRun>[]
  post?: { status: number; body?: unknown }
}

async function mount(options: Options = {}): Promise<Harness> {
  api = stubApi([
    [
      'GET',
      /ByEntityAnalysisModelReprocessingId\/7$/,
      () => ({ status: 200, body: options.runs ?? [] }),
    ],
    ['POST', /ByExistingUpdateUncompleted$/, () => options.post ?? { status: 200, body: {} }],
  ])

  const client = new QueryClient({
    defaultOptions: { queries: { retry: false, staleTime: 60_000 } },
  })
  client.setQueryData(queryKeys.me(), {
    userName: 'ada',
    landlord: false,
    permissions: options.permissions ?? [73],
  })

  harness = await mountWith(
    ReprocessingRuns,
    { ...props, active: options.active ?? true },
    [],
    [{ install: (app) => app.provide(changedFieldsKey, ref(options.changed ?? [])) }],
    client,
  )

  return harness
}

const button = () => harness!.byTestId('reprocess-start') as HTMLButtonElement

const posts = () => api!.calls.filter((call) => call.method === 'POST')

async function press(answer: boolean): Promise<void> {
  button().click()
  await harness!.settle()
  useConfirmStore(harness!.pinia).answer(answer)
  await harness!.settle()
}

describe('ReprocessingRuns', () => {
  it('offers Reprocess to a holder of the trigger permission on a clean active filter', async () => {
    await mount()

    expect(button().disabled).toBe(false)
    expect(button().title).toBe('')
  })

  it.each([
    ['without permission', { permissions: [26] }, 'You do not have permission to start a run.'],
    ['on an inactive filter', { active: false }, 'The filter is not active.'],
    ['with unsaved changes', { changed: ['name'] }, 'Save the changes to the filter first.'],
    [
      'while a run is unfinished',
      { runs: [{ id: 1, statusId: 0 }] },
      'A run of this filter has not finished.',
    ],
  ])('is disabled %s and says why', async (_, options, reason) => {
    await mount(options as Options)

    expect(button().disabled).toBe(true)
    expect(button().title).toBe(reason)
  })

  it('posts only the rule id once confirmed', async () => {
    await mount()

    await press(true)

    expect(posts().map((call) => call.body)).toEqual([{ entityAnalysisModelReprocessingRuleId: 7 }])
  })

  it('posts nothing when the confirmation is declined', async () => {
    await mount()

    await press(false)

    expect(posts()).toEqual([])
  })

  it('shows the message of a refusal', async () => {
    await mount({
      post: { status: 409, body: { code: 'Conflict', message: 'Another rule runs.' } },
    })

    await press(true)

    expect(harness!.root.textContent).toContain('Another rule runs.')
  })

  it('says a request waits only while the platform is held', async () => {
    await mount()

    expect(harness!.byTestId('reprocess-held')).toBeNull()

    notePlatformHold(true)
    await harness!.settle()

    expect(harness!.byTestId('reprocess-held')).not.toBeNull()
  })
})
