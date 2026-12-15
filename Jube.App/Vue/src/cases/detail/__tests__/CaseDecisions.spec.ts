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
import { mountWith, stubApi, type Harness } from '../../checklist/__tests__/support'
import CaseDecisions from '../CaseDecisions.vue'
import { progressMarkers, type DecisionDetail } from '../decisionApi'

vi.mock('../../../process/BpmnPreview.vue', async () => {
  const { h } = await import('vue')

  return {
    default: {
      props: ['xml', 'markers'],
      render(this: { xml: string }) {
        return h('div', { 'data-testid': 'diagram' }, this.xml)
      },
    },
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const request = {
  id: 7,
  caseId: 12,
  kind: 1,
  state: 2,
  requester: 'ana',
  createdDate: '2026-11-18T09:00:00Z',
  decisionReason: null,
}

function detail(overrides: Partial<DecisionDetail> = {}): DecisionDetail {
  return {
    request: {
      ...request,
      decidedUser: 'ben',
      decidedDate: '2026-11-18T10:00:00Z',
      errorCode: null,
    },
    definitionKey: 'close-review',
    versionNumber: 1,
    diagramXml: '<x/>',
    activities: [],
    engineReachable: true,
    reviewers: [{ user: 'ben', date: '2026-11-18T10:00:00Z' }],
    ...overrides,
  }
}

describe('progressMarkers', () => {
  it('marks ended steps done and the open one active, and ignores cancelled ones', () => {
    const at = (activityId: string, endTime: string | null, cancelled = false) => ({
      activityId,
      name: null,
      type: 'userTask',
      cancelled,
      startTime: null,
      endTime,
    })

    expect(progressMarkers([at('a', 'x'), at('b', null), at('c', 'x', true)])).toEqual({
      completed: ['a'],
      active: ['b'],
      incident: [],
    })
  })
})

describe('CaseDecisions', () => {
  it('shows nothing for a case with no decision requests', async () => {
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(CaseDecisions, { caseId: 12 })

    expect(harness.byTestId('case-decisions')).toBeNull()
  })

  it('lists every request of the case whatever its state', async () => {
    api = stubApi([
      [
        'POST',
        /\/api\/CaseDecisionRequest\/Search$/,
        () => ({ status: 200, body: [request, { ...request, id: 8, state: 3 }] }),
      ],
    ])
    harness = await mountWith(CaseDecisions, { caseId: 12 })

    expect(harness.byTestId('decision-row-7')).not.toBeNull()
    expect(harness.byTestId('decision-row-8')).not.toBeNull()
    expect(api.calls.find((c) => c.path.startsWith('/api/CaseDecisionRequest'))?.body).toEqual({
      caseId: 12,
    })
  })

  it('shows the process and who reviewed it when a request is opened', async () => {
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [request] })],
      ['GET', /\/api\/CaseDecisionRequest\/7\/Detail$/, () => ({ status: 200, body: detail() })],
    ])
    harness = await mountWith(CaseDecisions, { caseId: 12 })

    expect(harness.byTestId('decision-detail-7')).toBeNull()
    ;(harness.byTestId('decision-toggle-7') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.byTestId('decision-detail-7')).not.toBeNull()
    expect(harness.byTestId('decision-reviewers')?.textContent).toContain('ben')
    expect(harness.byTestId('diagram')?.textContent).toContain('<x/>')
  })

  it('says so when no process was started and when the engine could not be asked', async () => {
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [request] })],
      [
        'GET',
        /\/api\/CaseDecisionRequest\/7\/Detail$/,
        () => ({
          status: 200,
          body: detail({ diagramXml: null, definitionKey: null, reviewers: [] }),
        }),
      ],
    ])
    harness = await mountWith(CaseDecisions, { caseId: 12 })
    ;(harness.byTestId('decision-toggle-7') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.byTestId('decision-no-process')).not.toBeNull()
    expect(harness.byTestId('diagram')).toBeNull()
  })

  it('warns that progress is not shown while the engine is unreachable', async () => {
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [request] })],
      [
        'GET',
        /\/api\/CaseDecisionRequest\/7\/Detail$/,
        () => ({ status: 200, body: detail({ engineReachable: false }) }),
      ],
    ])
    harness = await mountWith(CaseDecisions, { caseId: 12 })
    ;(harness.byTestId('decision-toggle-7') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.byTestId('decision-engine-down')).not.toBeNull()
  })
})
