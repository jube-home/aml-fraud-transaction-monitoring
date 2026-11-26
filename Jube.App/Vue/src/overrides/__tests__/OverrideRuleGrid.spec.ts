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
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../test-support/recordingGrid'
import type { OverrideActions } from '../useOverrideActions'
import type { OverrideRule } from '../types'
import OverrideRuleGrid from '../OverrideRuleGrid.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => {
  const { defineComponent: define, h: render } = await import('vue')
  const { recordingGrid } = await import('../../test-support/recordingGrid')
  const inner = recordingGrid(grids)

  return {
    default: define({
      props: ['columns', 'rows', 'rowKey', 'emptyText', 'label'],
      emits: ['action'],
      setup:
        (props, { emit }) =>
        () =>
          render('div', [
            render(inner, props as never),
            render('button', {
              'data-testid': 'act-review',
              onClick: () => emit('action', { id: 'review', row: props.rows[0] }),
            }),
          ]),
    }),
  }
})

vi.mock('../OverrideApprovalReview.vue', () => ({
  default: defineComponent({
    props: ['area', 'entityId', 'name'],
    emits: ['changed', 'close'],
    setup:
      (props, { emit }) =>
      () =>
        h(
          'div',
          {
            'data-testid': 'review',
            'data-entity': String(props.entityId),
            'data-name': props.name,
          },
          [h('button', { 'data-testid': 'review-close', onClick: () => emit('close') })],
        ),
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  grids.length = 0
})

const scope = { overrideKey: 'Account', overrideKeyValue: 'ACC-1' }

function rule(patch: Partial<OverrideRule> = {}): OverrideRule {
  return {
    name: 'Velocity',
    hasOverride: true,
    entityAnalysisModelActivationRuleOverrideId: 4,
    entityAnalysisModelGuid: 'm-1',
    enableForce: true,
    overrideKind: 0,
    deleteExpiryDate: null,
    overrideId: 4,
    pendingRemoval: false,
    ...patch,
  }
}

function actions(): OverrideActions {
  return {
    problems: { value: [] },
    updating: { value: false },
    reportTooEarly: vi.fn(),
    setModel: vi.fn(),
    setModelExpiry: vi.fn(),
    setRule: vi.fn().mockResolvedValue(true),
    setRuleKind: vi.fn().mockResolvedValue(true),
    setRuleExpiry: vi.fn().mockResolvedValue(true),
  } as unknown as OverrideActions
}

async function mount(rules: OverrideRule[] | null, extra: Record<string, unknown> = {}) {
  installDialogStubs()
  api = stubApi([
    [
      'GET',
      /^\/api\/GetEntityAnalysisModelActivationRuleOverrideQuery/,
      () => (rules === null ? { status: 500 } : { status: 200, body: rules }),
    ],
  ])

  const given = actions()

  harness = await mountWith(OverrideRuleGrid, {
    scope,
    entityAnalysisModelGuid: 'm-1',
    actions: given,
    ...extra,
  })
  await harness.settle()

  return given
}

const column = (field: string) => grids[0]!.columns.find((candidate) => candidate.field === field)!

describe('OverrideRuleGrid', () => {
  it('asks for the rules of the model under the scope of the override', async () => {
    await mount([rule()])

    expect(api!.calls[0]!.path).toContain('/api/GetEntityAnalysisModelActivationRuleOverrideQuery')
    expect(api!.calls[0]!.path).toContain('entityAnalysisModelGuid=m-1')
    expect(api!.calls[0]!.path).toContain('overrideKey=Account')
    expect(harness!.byTestId('override-rules-m-1')).not.toBeNull()
  })

  it('lists the rules with override, kind, expiry, name, approval and review columns', async () => {
    await mount([rule()])

    expect(grids[0]!.label).toBe('Activation rule overrides')
    expect(grids[0]!.columns.map((entry) => entry.field)).toEqual([
      'hasOverride',
      'overrideKind',
      'deleteExpiryDate',
      'name',
      'approvalState',
      'review',
    ])
  })

  it('turns an override on or off through the actions for that rule', async () => {
    const given = await mount([rule()])
    const toggle = column('hasOverride').draw!(grids[0]!.rows[0]!) as HTMLInputElement

    expect(toggle.checked).toBe(true)

    toggle.checked = false
    toggle.dispatchEvent(new Event('change'))

    expect(given.setRule).toHaveBeenCalledWith('m-1', 'Velocity', false)
  })

  it('offers force only for a rule that enables it and only to a user who may force', async () => {
    await mount([rule({ enableForce: true }), rule({ name: 'Amount', enableForce: false })])

    const kinds = (index: number) =>
      [...(column('overrideKind').draw!(grids[0]!.rows[index]!) as HTMLSelectElement).options].map(
        (option) => option.textContent,
      )

    expect(kinds(0)).toEqual(['Suppress', 'Force'])
    expect(kinds(1)).toEqual(['Suppress'])

    harness!.unmount()
    grids.length = 0
    await mount([rule()], { canForce: false })

    expect(
      [...(column('overrideKind').draw!(grids[0]!.rows[0]!) as HTMLSelectElement).options].map(
        (option) => option.textContent,
      ),
    ).toEqual(['Suppress'])
  })

  it('changes the kind of an override through the actions', async () => {
    const given = await mount([rule()])
    const select = column('overrideKind').draw!(grids[0]!.rows[0]!) as HTMLSelectElement

    select.value = '1'
    select.dispatchEvent(new Event('change'))

    expect(given.setRuleKind).toHaveBeenCalledWith('m-1', 'Velocity', 1)
  })

  it('disables the kind and expiry of a rule that has no override or is waiting to be removed', async () => {
    await mount([rule({ hasOverride: false }), rule({ name: 'Amount', pendingRemoval: true })])

    for (const row of grids[0]!.rows) {
      expect((column('overrideKind').draw!(row) as HTMLSelectElement).disabled).toBe(true)
      expect((column('deleteExpiryDate').draw!(row) as HTMLInputElement).disabled).toBe(true)
    }
  })

  it('keeps the rule name isolated for right to left text', async () => {
    await mount([rule()])

    expect(column('name').format!('Velocity')).toBe('⁨Velocity⁩')
  })

  it('offers review only for a governed force override, and opens the approval review for it', async () => {
    await mount([rule({ overrideKind: 1, overrideId: 8 })])

    expect(column('review').actions!(grids[0]!.rows[0]!).map((action) => action.id)).toEqual([
      'review',
    ])

    harness!.byTestId('act-review')!.click()
    await harness!.settle()

    expect(harness!.byTestId('review')!.dataset.entity).toBe('8')
    expect(harness!.byTestId('review')!.dataset.name).toBe('Velocity')

    harness!.byTestId('review-close')!.click()
    await harness!.settle()

    expect(harness!.byTestId('review')).toBeNull()
  })

  it('offers no review for a suppress override', async () => {
    await mount([rule()])

    expect(column('review').actions!(grids[0]!.rows[0]!)).toEqual([])
  })

  it('shows only override and kind, from the selection, when choosing for a new override', async () => {
    const selection = {
      hasRule: (guid: string, name: string) => guid === 'm-1' && name === 'Velocity',
      kindOfRule: () => 1,
    }

    await mount([rule({ hasOverride: false, overrideKind: 0 })], { selection })

    expect(grids[0]!.columns.map((entry) => entry.field)).toEqual([
      'hasOverride',
      'overrideKind',
      'name',
    ])
    expect(grids[0]!.rows[0]).toMatchObject({ hasOverride: true, overrideKind: 1 })
  })

  it('says the rules could not be loaded when the server refuses', async () => {
    await mount(null)

    expect(
      harness!.byTestId('override-rules-m-1')!.querySelector('[role="alert"]')!.textContent,
    ).toContain('could not be loaded')
  })

  it('says no rules when the model has none', async () => {
    await mount([])

    expect(grids[0]!.rows).toEqual([])
    expect(harness!.root.textContent).toContain(grids[0]!.emptyText)
  })
})
