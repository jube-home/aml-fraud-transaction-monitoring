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
import { ref } from 'vue'
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createI18nInstance } from '../../i18n'
import type { Level } from '../../formModel/hierarchy'
import type { FormModel } from '../../formModel/types'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import type { StoryFact } from '../model'
import { useListFacts } from '../useListFacts'

const records = vi.hoisted(() => vi.fn())

vi.mock('../../formModel/api', () => ({ formModelApi: { records } }))

function level(patch: Partial<Level> = {}): Level {
  return {
    key: 'Rule',
    area: 'Rule',
    label: 'Rules',
    parentValue: 7,
    listRoute: undefined,
    initialId: undefined,
    startNew: false,
    record: undefined,
    ...patch,
  }
}

const rulesModel = {
  area: 'Rule',
  fields: [{ name: 'active', type: 'boolean' }],
  lockFields: ['locked'],
} as unknown as FormModel

let hosted: HostedSetup<(level: Level) => StoryFact[]> | undefined

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  records.mockReset()
})

function mount(levels: Level[], awaiting?: (level: Level) => number | undefined) {
  hosted = runInApp(
    () => useListFacts(ref(levels), (area) => (area === 'Rule' ? rulesModel : undefined), awaiting),
    [createI18nInstance(), [VueQueryPlugin, { queryClient: new QueryClient() }]],
  )

  return hosted.result
}

describe('useListFacts', () => {
  it('has no facts until the records have loaded', () => {
    records.mockReturnValue(new Promise(() => {}))

    expect(mount([level()])(level())).toEqual([])
  })

  it('reads the records of the parent through the form model api', async () => {
    records.mockResolvedValue([])
    mount([level({ listRoute: '/api/Rules/ByParent' })])

    await vi.waitFor(() =>
      expect(records).toHaveBeenCalledWith(rulesModel, 7, '/api/Rules/ByParent'),
    )
  })

  it('says none yet when the list is empty', async () => {
    records.mockResolvedValue([])
    const facts = mount([level()])

    await vi.waitFor(() => expect(facts(level())).toEqual([{ text: 'None yet' }]))
  })

  it('gives the total, how many are active and how many are locked', async () => {
    records.mockResolvedValue([
      { id: 1, active: true, locked: true },
      { id: 2, active: true, locked: false },
      { id: 3, active: false, locked: false },
    ])
    const facts = mount([level()])

    await vi.waitFor(() =>
      expect(facts(level())).toEqual([
        { text: '3 in total' },
        { text: '2 active', tone: 'success' },
        { text: '1 locked', tone: 'warning' },
      ]),
    )
  })

  it('shows a neutral active fact when none is active and leaves out locked when none is', async () => {
    records.mockResolvedValue([{ id: 1, active: false, locked: false }])
    const facts = mount([level()])

    await vi.waitFor(() =>
      expect(facts(level())).toEqual([
        { text: '1 in total' },
        { text: '0 active', tone: 'neutral' },
      ]),
    )
  })

  it('adds how many are awaiting approval when the caller knows', async () => {
    records.mockResolvedValue([{ id: 1, active: true, locked: false }])
    const facts = mount([level()], () => 4)

    await vi.waitFor(() =>
      expect(facts(level()).at(-1)).toEqual({ text: '4 awaiting approval', tone: 'warning' }),
    )
  })

  it('does not load a level that is a record or a new record, or one whose parent is not yet known', async () => {
    records.mockResolvedValue([])
    const facts = mount([
      level({ key: 'a', record: {} as Level['record'] }),
      level({ key: 'b', startNew: true }),
      level({ key: 'c', parentValue: undefined }),
    ])

    await new Promise((resolve) => setTimeout(resolve, 30))

    expect(records).not.toHaveBeenCalled()
    expect(facts(level({ key: 'a' }))).toEqual([])
  })
})
