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
import CaseDecisionLog from '../../cases/detail/CaseDecisionLog.vue'
import { distinctValues, filterDecisionLog, type DecisionLogRow } from '../decisionLogApi'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-decision-log-test'], queryFn: () => me() },
}))

vi.mock('vue-router', () => ({
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (_props, { slots }) =>
      () =>
        h('a', slots.default?.()),
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

function row(overrides: Partial<DecisionLogRow> = {}): DecisionLogRow {
  return {
    id: 1,
    caseId: 12,
    processInstanceId: 5,
    stepKey: 'route',
    decisionKey: 'review_routing',
    definitionVersion: 2,
    inputs: [{ name: 'score', type: 'Long', value: '812' }],
    outputs: [{ ruleId: 'r1', name: 'queue', type: 'String', value: 'senior' }],
    matchedRuleIds: ['r1'],
    evaluatedUser: 'ana',
    evaluatedDate: '2026-11-19T09:00:00Z',
    engineHistoryOutstanding: false,
    ...overrides,
  }
}

describe('filterDecisionLog', () => {
  it('keeps every row for empty filters and narrows by decision and by step', () => {
    const rows = [
      row(),
      row({ id: 2, decisionKey: 'risk_band', stepKey: 'band' }),
      row({ id: 3, stepKey: null }),
    ]

    expect(filterDecisionLog(rows, { decisionKey: '', stepKey: '' })).toHaveLength(3)
    expect(
      filterDecisionLog(rows, { decisionKey: 'risk_band', stepKey: '' }).map((r) => r.id),
    ).toEqual([2])
    expect(filterDecisionLog(rows, { decisionKey: '', stepKey: 'route' }).map((r) => r.id)).toEqual(
      [1],
    )
  })

  it('lists the distinct non empty values sorted', () => {
    const rows = [row(), row({ id: 2, stepKey: null }), row({ id: 3, stepKey: 'a' })]

    expect(distinctValues(rows, (r) => r.stepKey)).toEqual(['a', 'route'])
  })
})

describe('CaseDecisionLog', () => {
  it('shows nothing for a case with no evaluations', async () => {
    api = stubApi([
      ['POST', /\/api\/ProcessDecisionLog\/Search$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(CaseDecisionLog, { caseId: 12 })

    expect(harness.byTestId('case-decision-log')).toBeNull()
  })

  it('asks for the case and the instance and lists the rows with the rules that matched', async () => {
    api = stubApi([
      ['POST', /\/api\/ProcessDecisionLog\/Search$/, () => ({ status: 200, body: [row()] })],
    ])
    harness = await mountWith(CaseDecisionLog, { caseId: 12, processInstanceId: 5 })

    const call = api.calls.find((c) => c.path.startsWith('/api/ProcessDecisionLog'))

    expect(call?.path).toBe('/api/ProcessDecisionLog/Search')
    expect(call?.method).toBe('POST')
    expect(call?.body).toEqual({ caseId: 12, processInstanceId: 5 })
    expect(harness.byTestId('decision-log-row-1')).not.toBeNull()
    expect(harness.byTestId('decision-log-rules-1')?.textContent).toContain('r1')
    expect(harness.byTestId('decision-log-detail-1')).toBeNull()
  })

  it('shows inputs and outputs when a row is opened', async () => {
    api = stubApi([
      ['POST', /\/api\/ProcessDecisionLog\/Search$/, () => ({ status: 200, body: [row()] })],
    ])
    harness = await mountWith(CaseDecisionLog, { caseId: 12 })
    ;(harness.byTestId('decision-log-toggle-1') as HTMLButtonElement).click()
    await harness.settle()

    const detail = harness.byTestId('decision-log-detail-1')

    expect(detail?.textContent).toContain('812')
    expect(detail?.textContent).toContain('senior')
  })

  it('leaves out rows whose process has its own card on the case when asked for what is left over', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessDecisionLog\/Search$/,
        () => ({
          status: 200,
          body: [
            row(),
            row({ id: 2, processInstanceId: 77 }),
            row({ id: 3, processInstanceId: null }),
          ],
        }),
      ],
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({
          status: 200,
          body: [
            {
              instanceId: 5,
              definitionKey: 'review',
              businessKey: '12',
              startedUser: 's',
              hookId: 1,
              createdDate: '2026-11-19T09:00:00Z',
              state: 'ACTIVE',
              endTime: null,
            },
          ],
        }),
      ],
    ])
    harness = await mountWith(CaseDecisionLog, { caseId: 12, leftOver: true })

    expect(harness.byTestId('decision-log-row-1')).toBeNull()
    expect(harness.byTestId('decision-log-row-2')).not.toBeNull()
    expect(harness.byTestId('decision-log-row-3')).not.toBeNull()
  })

  it('warns while the engine copy of an evaluation is still waiting to be deleted', async () => {
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessDecisionLog\/Search$/,
        () => ({ status: 200, body: [row({ engineHistoryOutstanding: true })] }),
      ],
    ])
    harness = await mountWith(CaseDecisionLog, { caseId: 12 })

    expect(harness.byTestId('decision-log-outstanding')).not.toBeNull()
  })

  it('links a row made by a process to the instance and hides a standalone one from that link', async () => {
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessDecisionLog\/Search$/,
        () => ({
          status: 200,
          body: [row(), row({ id: 2, processInstanceId: null, stepKey: null })],
        }),
      ],
    ])
    harness = await mountWith(CaseDecisionLog, { caseId: 12 })

    expect(harness.byTestId('decision-log-instance-1')).not.toBeNull()
    expect(harness.byTestId('decision-log-instance-1')?.getAttribute('target')).toBe('_blank')
    expect(harness.byTestId('decision-log-instance-2')).toBeNull()
  })
})
