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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { FormChild, FormModel } from '../../formModel/types'

const records = vi.hoisted(() => vi.fn())

vi.mock('../../formModel/api', () => ({ formModelApi: { records } }))

import ChildHubCard from '../ChildHubCard.vue'

let harness: Harness | undefined

const child: FormChild = {
  area: 'Rule',
  label: 'Rules',
  hub: '',
  order: 4,
  parentKey: 'modelId',
  parentField: 'id',
  listRoute: '/api/Rule/ByModel',
}

function model(patch: Partial<FormModel> = {}): FormModel {
  return {
    area: 'Rule',
    endpoint: '/api/Rule',
    operations: ['list', 'read'],
    keys: { id: 'id', naturalKey: 'name', parent: 'modelId' },
    approval: null,
    roles: null,
    values: null,
    editors: [],
    lockFields: [],
    groups: [],
    fields: [],
    listColumns: [],
    children: [],
    ...patch,
  } as unknown as FormModel
}

beforeEach(() => {
  records.mockReset()
  records.mockResolvedValue([])
})

afterEach(() => harness?.unmount())

describe('ChildHubCard', () => {
  it('loads the child records for the parent and shows their total', async () => {
    records.mockResolvedValue([{ id: 1 }, { id: 2 }, { id: 3 }])
    const childModel = model()

    harness = await mountWith(ChildHubCard, { child, childModel, parentValue: 9 })

    expect(records).toHaveBeenCalledWith(childModel, 9, '/api/Rule/ByModel')
    expect(harness.byTestId('hub-total-Rule')?.textContent).toBe('3')
    expect(harness.byTestId('hub-Rule')?.textContent).toContain('Rules')
  })

  it('says there is none yet for an empty list', async () => {
    harness = await mountWith(ChildHubCard, { child, childModel: model(), parentValue: 9 })

    expect(harness.byTestId('hub-total-Rule')?.textContent).toBe('0')
    expect(harness.byTestId('hub-Rule')?.textContent).toContain('None yet')
  })

  it('counts the active and locked records when the model has those fields', async () => {
    records.mockResolvedValue([
      { id: 1, active: true, locked: true },
      { id: 2, active: true, locked: false },
      { id: 3, active: false, locked: false },
    ])
    const childModel = model({
      fields: [{ name: 'active', type: 'boolean' }] as unknown as FormModel['fields'],
      lockFields: ['locked'],
    })

    harness = await mountWith(ChildHubCard, { child, childModel, parentValue: 9 })

    expect(harness.byTestId('hub-Rule')?.textContent).toContain('2 active, 1 locked')
  })

  it('does not ask for records until the child model and the parent are known', async () => {
    harness = await mountWith(ChildHubCard, { child, childModel: undefined, parentValue: 9 })

    expect(records).not.toHaveBeenCalled()
    expect(harness.byTestId('hub-total-Rule')).toBeNull()
    harness.unmount()

    harness = await mountWith(ChildHubCard, { child, childModel: model(), parentValue: undefined })

    expect(records).not.toHaveBeenCalled()
  })

  it('shows that it could not load when the request fails', async () => {
    records.mockRejectedValue(new Error('refused'))

    harness = await mountWith(ChildHubCard, { child, childModel: model(), parentValue: 9 })

    expect(harness.byTestId('hub-Rule')?.textContent).toContain('Could not load')
    expect(harness.byTestId('hub-total-Rule')).toBeNull()
  })

  it('shows how many are awaiting approval only when some are', async () => {
    harness = await mountWith(ChildHubCard, {
      child,
      childModel: model(),
      parentValue: 9,
      awaiting: 2,
    })
    expect(harness.byTestId('hub-pill-Rule')?.textContent).toBe('2 awaiting')
    harness.unmount()

    harness = await mountWith(ChildHubCard, {
      child,
      childModel: model(),
      parentValue: 9,
      awaiting: 0,
    })
    expect(harness.byTestId('hub-pill-Rule')).toBeNull()
  })

  it('offers an add button only when the model can create', async () => {
    harness = await mountWith(ChildHubCard, { child, childModel: model(), parentValue: 9 })
    expect(harness.byTestId('hub-add-Rule')).toBeNull()
    harness.unmount()

    harness = await mountWith(
      ChildHubCard,
      { child, childModel: model({ operations: ['list', 'create'] }), parentValue: 9 },
      ['add'],
    )
    harness.byTestId('hub-add-Rule')!.click()

    expect(harness.mounted.emitted.add).toHaveLength(1)
  })

  it('emits open when the tile is opened', async () => {
    harness = await mountWith(ChildHubCard, { child, childModel: model(), parentValue: 9 }, [
      'open',
    ])

    harness.byTestId('hub-open-Rule')!.click()

    expect(harness.mounted.emitted.open).toHaveLength(1)
  })

  it('takes its place in the grid from the child order unless it is unordered', async () => {
    harness = await mountWith(ChildHubCard, { child, childModel: model(), parentValue: 9 })
    expect((harness.byTestId('hub-Rule') as HTMLElement).style.order).toBe('4')
    harness.unmount()

    harness = await mountWith(ChildHubCard, {
      child,
      childModel: model(),
      parentValue: 9,
      unordered: true,
    })
    expect((harness.byTestId('hub-Rule') as HTMLElement).style.order).toBe('')
  })
})
