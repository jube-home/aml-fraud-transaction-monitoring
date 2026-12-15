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
import { queryKeys } from '../../api/queryKeys'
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
      emits: ['action', 'input'],
      setup:
        (props, { emit }) =>
        () =>
          render('div', [
            render(inner, props as never),
            ...['approve', 'reject', 'resubmit', 'retract'].map((id) =>
              render('button', {
                'data-testid': `act-${id}`,
                onClick: () => emit('action', { id, row: props.rows[0] }),
              }),
            ),
            render('button', {
              'data-testid': 'act-note',
              onClick: () =>
                emit('input', { field: 'note', value: 'Looks right', row: props.rows[0] }),
            }),
          ]),
    }),
  }
})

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

async function mount(
  rules: OverrideRule[] | null,
  extra: Record<string, unknown> = {},
  status: Record<string, unknown> = {},
) {
  installDialogStubs()
  api = stubApi([
    [
      'GET',
      /^\/api\/GetEntityAnalysisModelActivationRuleOverrideQuery/,
      () => (rules === null ? { status: 500 } : { status: 200, body: rules }),
    ],
    [
      'GET',
      /^\/api\/EntityApproval\/Status/,
      () => ({
        status: 200,
        body: {
          kind: 23,
          entityId: 8,
          name: 'Velocity',
          currentVersion: 3,
          effectiveVersion: null,
          deleted: false,
          pending: false,
          rejected: false,
          makerUser: 'Lena',
          approvalsRecorded: 0,
          approvalsRequired: 2,
          canApprove: false,
          ...status,
        },
      }),
    ],
    ['POST', /^\/api\/EntityApproval\/(Approve|Reject)/, () => ({ status: 200, body: {} })],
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

  it('lists the rules with override, kind, expiry, name and the approval columns', async () => {
    await mount([rule()])

    expect(grids[0]!.label).toBe('Activation rule overrides')
    expect(grids[0]!.columns.map((entry) => entry.field)).toEqual([
      'hasOverride',
      'overrideKind',
      'deleteExpiryDate',
      'name',
      'approvalLabel',
      'progress',
      'maker',
      'approvalActions',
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

  it('shows the state, progress and maker, and offers approve and reject with a checker note, for a change waiting on this user', async () => {
    await mount([rule({ overrideId: 8 })], {}, { pending: true, canApprove: true })

    expect(grids[0]!.rows[0]).toMatchObject({
      approvalLabel: 'Awaiting approval',
      progress: '0 of 2',
      maker: 'Lena',
    })
    expect(
      column('approvalActions').actions!(grids[0]!.rows[0]!).map((action) => action.id),
    ).toEqual(['approve', 'reject'])
    expect(column('note').input!(grids[0]!.rows[0]!)).toMatchObject({ value: '' })
  })

  it('sends the approval with the current version and the checker note, then marks every pending list as stale', async () => {
    await mount([rule({ overrideId: 8 })], {}, { pending: true, canApprove: true })
    harness!.client.setQueryData(queryKeys.integrityPending(12), [])

    harness!.byTestId('act-note')!.click()
    await harness!.settle()
    harness!.byTestId('act-approve')!.click()
    await harness!.settle()

    const sent = api!.calls.find((call) => call.path.startsWith('/api/EntityApproval/Approve'))!

    expect(sent.body).toEqual({
      kind: 23,
      entityId: 8,
      version: 3,
      note: 'Looks right',
    })
    expect(harness!.client.getQueryState(queryKeys.integrityPending(12))?.isInvalidated).toBe(true)
  })

  it('offers resubmit, and retract where a baseline exists, for a rejected change', async () => {
    await mount([rule({ overrideId: 8 })], {}, { rejected: true, effectiveVersion: 2 })

    expect(
      column('approvalActions').actions!(grids[0]!.rows[0]!).map((action) => action.id),
    ).toEqual(['resubmit', 'retract'])
  })

  it('adds no approval columns where no override exists to approve', async () => {
    await mount([rule({ hasOverride: false, overrideId: 0 })])

    expect(grids[0]!.columns.map((entry) => entry.field)).toEqual([
      'hasOverride',
      'overrideKind',
      'deleteExpiryDate',
      'name',
    ])
    expect(grids[0]!.rows[0]).toMatchObject({ approvalLabel: '', progress: '' })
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
