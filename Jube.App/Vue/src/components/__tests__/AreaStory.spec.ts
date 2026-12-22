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

import { computed } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  installDialogStubs,
  mountWith,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import type { AreaRoot } from '../../areaStory/types'
import type { FormModel } from '../../formModel/types'
import { payloads } from './areaStoryStubs'

const records = vi.hoisted(() => vi.fn())
const models = vi.hoisted(() => ({ value: [] as FormModel[] }))

vi.mock('../../formModel/api', () => ({
  formModelApi: { records, models: () => Promise.resolve([]) },
}))
vi.mock('../../formModel/useFormModels', () => ({
  useFormModels: () => ({ models: computed(() => models.value) }),
}))
vi.mock('../CrudPanel.vue', async () =>
  (await import('./areaStoryStubs')).areaStub('crud', [
    'back',
    'glimpse',
    'opened',
    'create',
    'dirty',
    'closed',
  ]),
)
vi.mock('../NewRecordBeat.vue', async () =>
  (await import('./areaStoryStubs')).areaStub('new-record', ['opened', 'back', 'dirty']),
)
vi.mock('../AreaRecordBeat.vue', async () =>
  (await import('./areaStoryStubs')).areaStub('record', ['child', 'back', 'opened', 'dirty']),
)
vi.mock('../AreaRootCard.vue', async () =>
  (await import('./areaStoryStubs')).areaStub('root-card', ['open']),
)

import AreaStory from '../AreaStory.vue'
import AreaStoryToolbarHost from './AreaStoryToolbarHost.vue'

let harness: Harness | undefined

function form(area: string, children: unknown[] = []): FormModel {
  return {
    area,
    endpoint: `/api/${area}`,
    operations: ['list'],
    keys: { id: 'id', naturalKey: 'name', parent: null },
    approval: null,
    roles: null,
    values: null,
    editors: [],
    lockFields: [],
    groups: [],
    fields: [
      {
        name: 'name',
        label: 'Name',
        type: 'string',
        options: [],
        group: '',
        order: 1,
        visibleWhen: [],
        enabledWhen: [],
        otherOptions: [],
      },
    ],
    listColumns: [],
    children,
  } as unknown as FormModel
}

const rules: AreaRoot = { id: 'rules', title: 'Rules', singular: 'Rule', hint: '', area: 'Rule' }
const lists: AreaRoot = { id: 'lists', title: 'Lists', singular: 'List', hint: '', area: 'List' }
const board: AreaRoot = { id: 'board', title: 'Board', singular: 'Board', hint: '' }

const props = (extra: Record<string, unknown> = {}) => ({
  title: 'Reference',
  roots: [rules, lists],
  views: {},
  ...extra,
})

const mount = (extra: Record<string, unknown> = {}) => mountWith(AreaStory, props(extra), ['path'])

const beat = (id: string) => harness!.byTestId(`beat-${id}`)
const paths = () => (harness!.mounted.emitted.path ?? []).map((call) => call[0])

async function click(id: string): Promise<void> {
  harness!.byTestId(id)!.click()
  await harness!.settle()
}

beforeEach(() => {
  installDialogStubs()
  for (const key of Object.keys(payloads)) delete payloads[key]
  records.mockReset()
  records.mockResolvedValue([{ id: 12, guid: 'g-12', name: 'Velocity' }])
  models.value = [
    form('Rule', [
      {
        area: 'Child',
        label: 'Children',
        hub: '',
        order: 1,
        parentKey: 'ruleId',
        parentField: 'id',
        listRoute: '',
      },
    ]),
    form('List'),
    form('Child'),
  ]
})

afterEach(() => harness?.unmount())

describe('AreaStory', () => {
  it('starts on an entry beat with a card for each root', async () => {
    harness = await mount()

    expect(beat('entry')?.getAttribute('data-state')).toBe('working')
    expect(
      harness.byTestId('area-entry')?.querySelectorAll('[data-testid="root-card"]'),
    ).toHaveLength(2)
    expect(beat('entry')?.textContent).toContain('Reference')
  })

  it('opens the list of a root when its card is opened and says so in the address', async () => {
    harness = await mount()

    await click('root-card-open')

    expect(harness.byTestId('crud')?.getAttribute('data-area')).toBe('Rule')
    expect(beat('entry')?.getAttribute('data-state')).toBe('receipt')
    expect(beat('root')?.getAttribute('data-state')).toBe('working')
    expect(paths()).toEqual(['rules'])
  })

  it('gives the root receipt the context of its records', async () => {
    harness = await mount()

    await click('root-card-open')
    await harness.settle()

    expect(beat('root')?.textContent).toContain('1')
    expect(beat('root')?.querySelectorAll('.badge').length).toBeGreaterThan(0)
  })

  it('counts only the rows the root shows', async () => {
    harness = await mount({ solo: true, roots: [{ ...rules, rowFilter: () => false }] })
    await harness.settle()

    expect(beat('root')?.querySelectorAll('.badge')).toHaveLength(1)
  })

  it('goes straight to the only root when it is solo', async () => {
    harness = await mount({ solo: true, roots: [rules] })

    expect(beat('entry')).toBeNull()
    expect(harness.byTestId('crud')?.getAttribute('data-area')).toBe('Rule')
  })

  it('opens a record chosen from the list, showing it as a beat with its name and address', async () => {
    harness = await mount()
    payloads['crud-opened'] = [
      { id: 12, guid: 'g-12', name: 'Velocity', values: { id: 12, name: 'Velocity' } },
    ]

    await click('root-card-open')
    await click('crud-opened')

    expect(harness.byTestId('record')?.getAttribute('data-record')).toBe('12')
    expect(beat('record')?.textContent).toContain('Rule')
    expect(beat('record')?.textContent).toContain('Velocity')
    expect(paths().at(-1)).toBe('rules:12')
  })

  it('returns to the entry when the entry receipt is reopened', async () => {
    harness = await mount()

    await click('root-card-open')
    await click('receipt-entry')

    expect(beat('entry')?.getAttribute('data-state')).toBe('working')
    expect(beat('root')).toBeNull()
    expect(paths().at(-1)).toBe('')
  })

  it('opens the record of a deep link once the list has loaded', async () => {
    harness = await mount({ path: 'rules:12' })
    await harness.settle()

    expect(records).toHaveBeenCalled()
    expect(harness.byTestId('record')?.getAttribute('data-record')).toBe('12')
    expect(paths().at(-1)).toBe('rules:12')
  })

  it('ignores a deep link to a root it does not have', async () => {
    harness = await mount({ path: 'nowhere:12' })

    expect(beat('entry')?.getAttribute('data-state')).toBe('working')
    expect(records).not.toHaveBeenCalled()
  })

  it('shows a create beat when the list asks for a new record and goes back when cancelled', async () => {
    harness = await mount()

    await click('root-card-open')
    await click('crud-create')

    expect(harness.byTestId('new-record')?.getAttribute('data-area')).toBe('Rule')
    expect(beat('create')?.textContent).toContain('New')

    await click('new-record-back')

    expect(harness.byTestId('new-record')).toBeNull()
    expect(harness.byTestId('crud')).not.toBeNull()
  })

  it('opens the record that was just created', async () => {
    harness = await mount()
    payloads['new-record-opened'] = [
      { id: 30, guid: undefined, name: 'Fresh', values: { id: 30, name: 'Fresh' } },
    ]

    await click('root-card-open')
    await click('crud-create')
    await click('new-record-opened')

    expect(harness.byTestId('record')?.getAttribute('data-record')).toBe('30')
    expect(paths().at(-1)).toBe('rules:30')
  })

  it('descends into a child list from a record and adds it to the address', async () => {
    harness = await mount()
    const child = models.value[0]!.children[0]!
    payloads['crud-opened'] = [
      { id: 12, guid: 'g-12', name: 'Velocity', values: { id: 12, name: 'Velocity' } },
    ]
    payloads['record-child'] = [child, false]

    await click('root-card-open')
    await click('crud-opened')
    await click('record-child')

    const lists = harness.root.querySelectorAll('[data-testid="crud"]')

    expect(lists).toHaveLength(1)
    expect(lists[0]!.getAttribute('data-area')).toBe('Child')
    expect(lists[0]!.getAttribute('data-parent')).toBe('12')
    expect(beat('Child:12')?.getAttribute('data-state')).toBe('working')
  })

  it('shows the view slot for a root that has no area', async () => {
    harness = await mount({ roots: [board], solo: true })

    expect(beat('view')?.getAttribute('data-state')).toBe('working')
  })

  it('asks before leaving a beat with unsaved changes and keeps it if told to keep editing', async () => {
    harness = await mount()
    payloads['crud-dirty'] = [true]

    await click('root-card-open')
    await click('crud-dirty')

    expect(harness.byTestId('unsaved-root')).not.toBeNull()

    await click('receipt-entry')

    expect(harness.byTestId('story-discard-dialog')?.hasAttribute('open')).toBe(true)
    expect(harness.byTestId('story-discard-dialog')?.textContent).toContain('Rules')

    await click('story-discard-cancel')

    expect(harness.byTestId('story-discard-dialog')?.hasAttribute('open')).toBe(false)
    expect(beat('root')?.getAttribute('data-state')).toBe('working')
  })

  it('goes on and discards the changes when told to', async () => {
    harness = await mount()
    payloads['crud-dirty'] = [true]

    await click('root-card-open')
    await click('crud-dirty')
    await click('receipt-entry')
    await click('story-discard-confirm')

    expect(beat('entry')?.getAttribute('data-state')).toBe('working')
    expect(harness.byTestId('story-discard-dialog')?.hasAttribute('open')).toBe(false)
  })

  it('forwards its toolbar slot to the list of the root it opens', async () => {
    harness = await mountWith(
      AreaStoryToolbarHost,
      { title: 'Reference', roots: [rules], views: {}, solo: true },
      ['path'],
    )

    expect(harness.byTestId('crud')?.querySelector('[data-testid="toolbar-probe"]')).not.toBeNull()
  })

  it('tells the toolbar slot which root the list belongs to', async () => {
    harness = await mountWith(
      AreaStoryToolbarHost,
      { title: 'Reference', roots: [rules], views: {}, solo: true },
      ['path'],
    )

    expect(harness.byTestId('toolbar-probe')?.getAttribute('data-root-id')).toBe('rules')
  })

  it('gives the list no toolbar when the story has no toolbar slot', async () => {
    harness = await mount({ solo: true, roots: [rules] })

    expect(harness.byTestId('toolbar-probe')).toBeNull()
  })
})
