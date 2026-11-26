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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import type { PendingEntity } from '../model'
import PendingEntitySummary from '../PendingEntitySummary.vue'

vi.mock('../../models/PendingApprovalStep.vue', () => ({
  default: defineComponent({
    props: ['entity', 'bound'],
    emits: ['changed'],
    setup:
      (props, { emit }) =>
      () =>
        h('button', {
          'data-testid': 'approval-step',
          'data-bound': String(props.bound),
          onClick: () => emit('changed'),
        }),
  }),
}))

vi.mock('../../components/RecordSummary.vue', () => ({
  default: defineComponent({
    props: ['model', 'row', 'hidden'],
    emits: ['open'],
    setup:
      (props, { emit }) =>
      () =>
        h('button', {
          'data-testid': 'record-summary',
          'data-area': props.model.area,
          'data-name': props.row.name,
          onClick: () => emit('open', ['step']),
        }),
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const entity: PendingEntity = {
  kind: 1,
  entityId: 5,
  name: 'Velocity',
  version: 2,
  deleted: false,
  makerUser: 'maker',
  parentId: null,
  values: [],
  valueCount: 0,
  change: 'edit',
}

const ruleModel = {
  area: 'Rule',
  endpoint: '/api/Rule',
  approval: { kind: 1, historyRoute: '' },
  roles: null,
  values: null,
}
const otherModel = {
  area: 'Other',
  endpoint: '/api/Other',
  approval: { kind: 2, historyRoute: '' },
  roles: null,
  values: null,
}

function server(record: object | null = { id: 5, name: 'Velocity' }) {
  return stubApi([
    ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [ruleModel, otherModel] })],
    [
      'GET',
      /^\/api\/Rule\/5$/,
      () => (record === null ? { status: 500 } : { status: 200, body: record }),
    ],
  ])
}

describe('PendingEntitySummary', () => {
  it('shows the approval step above the summary of the record whose area carries that approval kind', async () => {
    api = server()
    harness = await mountWith(PendingEntitySummary, { entity, bound: true })
    await harness.settle()
    await harness.settle()

    expect(harness.byTestId('approval-step')!.dataset.bound).toBe('true')
    expect(harness.byTestId('record-summary')!.dataset.area).toBe('Rule')
    expect(harness.byTestId('record-summary')!.dataset.name).toBe('Velocity')
  })

  it('passes a change on the approval step and an open on the summary up to its parent', async () => {
    api = server()
    harness = await mountWith(PendingEntitySummary, { entity }, ['changed', 'open'])
    await harness.settle()
    await harness.settle()

    harness.byTestId('approval-step')!.click()
    harness.byTestId('record-summary')!.click()

    expect(harness.mounted.emitted.changed).toHaveLength(1)
    expect(harness.mounted.emitted.open).toEqual([[['step']]])
  })

  it('says the summary failed when the record cannot be read', async () => {
    api = server(null)
    harness = await mountWith(PendingEntitySummary, { entity })
    await harness.settle()
    await harness.settle()

    expect(harness.byTestId('pending-summary-1-5')!.textContent).toContain('summary')
    expect(harness.byTestId('record-summary')).toBeNull()
  })

  it('says the summary failed when no area carries the approval kind', async () => {
    api = server()
    harness = await mountWith(PendingEntitySummary, { entity: { ...entity, kind: 99 } })
    await harness.settle()
    await harness.settle()

    expect(harness.byTestId('pending-summary-99-5')!.textContent).toContain('summary')
  })
})
