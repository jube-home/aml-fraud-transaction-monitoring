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

import { afterEach, describe, expect, it } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { row } from '../../cases/__tests__/fixtures'
import ReplayPage from '../ReplayPage.vue'
import ReplayResultRecord from '../ReplayResultRecord.vue'

const guid = 'a0000000-0000-0000-0000-000000000001'
const iso = '2026-11-04T09:00:00Z'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const results = {
  replay: null,
  withheld: 0,
  results: [
    {
      id: 2,
      caseId: 702,
      caseWorkflowName: 'Card cases',
      caseKey: 'AccountId',
      caseKeyValue: 'ACC-2',
      humanOutcomeId: 1,
      recommendedOutcomeId: 2,
      verdictId: 2,
      asOfDate: iso,
      rationale: 'A single ordinary payment.',
      evidence: [],
      dispositionId: null,
      dispositionUser: null,
      dispositionDate: null,
      notes: 0,
      caseCreatedDate: iso,
      closedDate: iso,
      closedUser: 'pat',
    },
  ],
}

const summary = {
  case: row({ caseId: 702, diary: false }),
  checklist: { required: 0, done: 0, open: 0, breached: 0, nextDueDate: null, complete: true },
  contributions: [],
  baseRate: null,
  impact: null,
  riskHistory: [],
  stays: [],
  recentEvents: [],
  notes: [{ note: 'Customer confirmed the payment.', user: 'pat', date: iso }],
  keyHistory: { closed: 3, confirmed: 1, newestClosedDate: null, otherOpenCases: 0 },
  since: { firstLook: true, lastViewedDate: null, priorityThen: null, priorityNow: 1, changes: [] },
  narrative: null,
}

async function mount(
  component: object,
  props: Record<string, unknown>,
  summaryStatus = 200,
): Promise<Harness> {
  api = stubApi([
    ['GET', /CaseAgentReplay\/.*\/Results/, () => ({ status: 200, body: results })],
    ['GET', /CaseAgentReplay\/Result\/\d+\/Notes/, () => ({ status: 200, body: [] })],
    ['GET', /CaseAgentReplay$/, () => ({ status: 200, body: [] })],
    ['GET', /UserPreference/, () => ({ status: 204 })],
    [
      'GET',
      /CaseSummary\/702/,
      () => (summaryStatus === 200 ? { status: 200, body: summary } : { status: summaryStatus }),
    ],
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: { render: () => null } },
      { path: '/cases/:caseId', name: 'caseDetail', component: { render: () => null } },
    ],
  })

  await router.push('/')
  await router.isReady()

  const mounted = await mountWith(component, props, ['open', 'back'], [router])

  await mounted.settle()

  return mounted
}

async function openPeek(): Promise<void> {
  const details = harness!.byTestId('replay-result-peek') as HTMLDetailsElement

  details.open = true
  details.dispatchEvent(new Event('toggle'))
  await harness!.settle()
  await harness!.settle()
}

function summaryCalls(): number {
  return api!.calls.filter((call) => call.path.includes('CaseSummary')).length
}

describe('the case card of a replay result', () => {
  it('stays closed and fetches nothing until it is opened', async () => {
    harness = await mount(ReplayResultRecord, { guid, resultId: 2 })

    const details = harness.byTestId('replay-result-peek') as HTMLDetailsElement

    expect(details.open).toBe(false)
    expect(harness.byTestId('cases-peek')).toBeNull()
    expect(summaryCalls()).toBe(0)
    expect(harness.byTestId('replay-result-case')?.getAttribute('href')).toBe('/cases/702')
  })

  it('shows the case read only when opened, with no follow up or decide controls', async () => {
    harness = await mount(ReplayResultRecord, { guid, resultId: 2 })
    await openPeek()

    expect(summaryCalls()).toBe(1)
    expect(harness.byTestId('replay-result-peek-note')?.textContent).toContain('as it stands today')
    expect(harness.byTestId('cases-peek')).not.toBeNull()
    expect(harness.byTestId('cases-peek-key')?.textContent).toContain('3')
    expect(harness.byTestId('cases-peek')?.textContent).toContain('Customer confirmed the payment.')
    expect(harness.byTestId('cases-peek-diary')).toBeNull()
    expect(harness.byTestId('cases-peek-close')).toBeNull()
    expect(harness.byTestId('cases-peek-open')).not.toBeNull()

    const peek = harness.byTestId('cases-peek')!

    expect(peek.querySelectorAll('input, select, textarea, form').length).toBe(0)
    expect(peek.querySelectorAll('button').length).toBe(1)
  })

  it('says so when the case cannot be read', async () => {
    harness = await mount(ReplayResultRecord, { guid, resultId: 2 }, 403)
    await openPeek()

    expect(harness.byTestId('cases-peek')?.querySelector('[role="alert"]')).not.toBeNull()
    expect(harness.byTestId('replay-result-case')).not.toBeNull()
  })

  it('leaves the audit finding clean when the card is opened and closed', async () => {
    harness = await mount(ReplayResultRecord, { guid, resultId: 2 })
    await openPeek()

    const details = harness.byTestId('replay-result-peek') as HTMLDetailsElement

    details.open = false
    details.dispatchEvent(new Event('toggle'))
    await harness.settle()

    expect(harness.byTestId('cases-peek')).toBeNull()
    expect((harness.byTestId('replay-disposition-save') as HTMLButtonElement).disabled).toBe(true)
    expect((harness.byTestId('replay-note') as HTMLTextAreaElement).value).toBe('')
  })
})

describe('the case triage replay page', () => {
  it('says in the replays card help what a replay is', async () => {
    harness = await mount(ReplayPage, {})

    expect(harness.root.querySelector('h1')?.textContent).toBe('Case triage replay')
    expect(harness.byTestId('replay-lede')?.textContent).toContain('case triage agent')
    expect(harness.byTestId('replay-lede')?.textContent).toContain('audited')
  })
})
