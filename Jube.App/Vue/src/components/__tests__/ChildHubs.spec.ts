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

import ChildHubsHost from './ChildHubsHost.vue'

let harness: Harness | undefined

const child = (area: string, order: number, parentField: 'id' | 'guid' = 'id'): FormChild => ({
  area,
  label: area,
  hub: '',
  order,
  parentKey: 'parentId',
  parentField,
  listRoute: '',
})

function model(area: string, patch: Partial<FormModel> = {}): FormModel {
  return {
    area,
    endpoint: `/api/${area}`,
    operations: ['list', 'create'],
    keys: { id: 'id', naturalKey: 'name', parent: 'parentId' },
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

const record = { id: 7, guid: 'g-7', name: 'Parent', values: { id: 7 } }

beforeEach(() => {
  records.mockReset()
  records.mockResolvedValue([])
})

afterEach(() => harness?.unmount())

const order = (id: string) => (harness!.byTestId(`hub-${id}`) as HTMLElement).style.order

describe('ChildHubs', () => {
  it('draws nothing when the model has no children and no slots', async () => {
    harness = await mountWith(ChildHubsHost, { model: model('Parent'), record, models: [] })

    expect(harness.byTestId('child-hubs')).toBeNull()
  })

  it('draws a card for each child, in child order', async () => {
    const parent = model('Parent', { children: [child('Beta', 2), child('Alpha', 1)] })

    harness = await mountWith(ChildHubsHost, {
      model: parent,
      record,
      models: [model('Alpha'), model('Beta')],
    })

    expect(harness.byTestId('pipeline-hubs')?.children).toHaveLength(2)
    expect(order('Alpha')).toBe('1')
    expect(order('Beta')).toBe('2')
  })

  it('draws the referenced areas in their own card, titled by their group', async () => {
    const tag = { ...child('Tag', 2), hub: 'References' }
    const parent = model('Parent', { children: [child('Alpha', 1), tag] })

    harness = await mountWith(ChildHubsHost, {
      model: parent,
      record,
      models: [model('Alpha'), model('Tag')],
      references: ['Tag'],
    })

    expect(harness.byTestId('references-card')?.textContent).toContain('References')
    expect(harness.byTestId('reference-hubs')?.children).toHaveLength(1)
    expect(harness.byTestId('pipeline-hubs')?.children).toHaveLength(1)
    expect(harness.byTestId('pipeline-hubs')?.querySelector('[data-testid="hub-Tag"]')).toBeNull()
  })

  it('leaves out the hidden areas', async () => {
    const parent = model('Parent', { children: [child('Alpha', 1), child('Beta', 2)] })

    harness = await mountWith(ChildHubsHost, {
      model: parent,
      record,
      models: [model('Alpha'), model('Beta')],
      hidden: ['Beta'],
    })

    expect(harness.byTestId('hub-Alpha')).not.toBeNull()
    expect(harness.byTestId('hub-Beta')).toBeNull()
  })

  it('asks for each child list with the parent id, or the parent guid for a guid child', async () => {
    const parent = model('Parent', { children: [child('Alpha', 1), child('Beta', 2, 'guid')] })
    const alpha = model('Alpha')
    const beta = model('Beta')

    harness = await mountWith(ChildHubsHost, { model: parent, record, models: [alpha, beta] })

    expect(records).toHaveBeenCalledWith(alpha, 7, '')
    expect(records).toHaveBeenCalledWith(beta, 'g-7', '')
  })

  it('shows how many are awaiting approval from the child model approval kind', async () => {
    const parent = model('Parent', { children: [child('Alpha', 1)] })
    const alpha = model('Alpha', { approval: { kind: 5 } } as unknown as Partial<FormModel>)

    harness = await mountWith(ChildHubsHost, {
      model: parent,
      record,
      models: [alpha],
      awaiting: new Map([[5, 3]]),
    })

    expect(harness.byTestId('hub-pill-Alpha')?.textContent).toBe('3 awaiting')
  })

  it('emits the child that is opened or added', async () => {
    const alpha = child('Alpha', 1)
    const parent = model('Parent', { children: [alpha] })

    harness = await mountWith(ChildHubsHost, { model: parent, record, models: [model('Alpha')] }, [
      'open',
      'add',
    ])

    harness.byTestId('hub-open-Alpha')!.click()
    harness.byTestId('hub-add-Alpha')!.click()

    expect(harness.mounted.emitted.open).toEqual([[alpha]])
    expect(harness.mounted.emitted.add).toEqual([[alpha]])
  })

  it('draws the operate and extra slots even without children', async () => {
    harness = await mountWith(ChildHubsHost, {
      model: model('Parent'),
      record,
      models: [],
      operate: true,
      extra: true,
    })

    expect(harness.byTestId('child-hubs')).not.toBeNull()
    expect(harness.byTestId('operate-hubs')?.textContent).toBe('operate')
    expect(harness.byTestId('pipeline-hubs')?.textContent).toContain('extra')
  })
})
