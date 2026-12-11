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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Router } from 'vue-router'
import {
  installDialogStubs,
  type Harness,
  type StubRoute,
  type stubApi,
} from '../../checklist/__tests__/support'
import { mountActions } from './caseActionsSupport'

const task = {
  taskId: 'n1',
  name: 'Ask for the information',
  created: null,
  instanceId: 5,
  definitionKey: 'review',
  businessKey: '9041',
  caseId: 9041,
  caseKey: 'AccountId',
  caseKeyValue: 'PRC-1',
  caseWorkflowFormId: null,
  formName: null,
  assignee: null,
  claimedByMe: false,
  decisionRequestId: null,
  decisionKind: null,
  dueDate: null,
  overdue: false,
  offersOutcome: false,
  subject: null,
}

const request = {
  id: 5,
  caseId: 9041,
  stateId: 1,
  standingId: 1,
  canDecide: true,
  canRetract: false,
  canResubmit: false,
  targets: [],
  transactions: [],
  approvals: [],
  overrideKey: 'IpAddress',
  overrideKeyValue: '10.0.0.1',
  expiryDate: '2099-01-01T00:00:00Z',
  createdDate: null,
  createdUser: null,
  then: {
    countInCase: 1,
    firstSeenDate: null,
    lastSeenDate: null,
    widerCountStateId: 1,
    widerTransactions: null,
    widerKeys: null,
    widerCapped: false,
  },
  now: null,
}

let requests: object[] = [request]

const routes: StubRoute[] = [
  ['GET', /^\/api\/ProcessTask$/, () => ({ status: 200, body: [task] })],
  ['GET', /^\/api\/CaseSuppression\/ByCase\/9041$/, () => ({ status: 200, body: requests })],
  ['POST', /CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [] })],
  ['GET', /^\/api\/CaseSuppression\/5$/, () => ({ status: 200, body: request })],
  ['GET', /^\/api\/Case\/Holds\/9041$|\/Holds?\//, () => ({ status: 200, body: [] })],
  [
    'GET',
    /CaseWorkflowForm\//,
    () => ({ status: 200, body: [{ id: 4, name: 'Customer contact' }] }),
  ],
  [
    'GET',
    /^\/api\/ProcessOffer\/ForCase\/9041$/,
    () => ({
      status: 200,
      body: [
        { definitionKey: 'plain', definitionName: 'Plain' },
        { definitionKey: 'with-form', definitionName: 'With form', startFormGuid: 'g' },
      ],
    }),
  ],
  [
    'POST',
    /^\/api\/CaseSupervision\/TakeOver$/,
    () => ({ status: 200, body: { previousHolder: 'sam' } }),
  ],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined
let router: Router | undefined

beforeEach(() => {
  installDialogStubs()
  requests = [request]
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(
  url: string,
  options: {
    permissions?: number[]
    detail?: Record<string, unknown>
    props?: Record<string, unknown>
  } = {},
): Promise<Harness> {
  const mounted = await mountActions(
    { canSuppress: true, ...options.props },
    {
      routes,
      url,
      permissions: options.permissions ?? [1, 2, 82, 83],
      detail: options.detail,
    },
  )

  harness = mounted.harness
  stub = mounted.stub
  router = mounted.router
  await harness.settle()
  await harness.settle()

  return harness
}

function isOpen(testid: string): boolean {
  return harness!.byTestId(testid)?.hasAttribute('open') ?? false
}

function query(): Record<string, unknown> {
  return { ...router!.currentRoute.value.query }
}

describe('case deep links', () => {
  it.each([
    ['note', 'case-note-dialog'],
    ['research', 'case-research-dialog'],
    ['status', 'case-status-dialog'],
  ])('opens %s from the address and strips the parameters', async (id, dialog) => {
    await mount(`/?action=${id}&keep=1`)

    expect(isOpen(dialog)).toBe(true)
    expect(query()).toEqual({ keep: '1' })
  })

  it('opens a process task by its reference', async () => {
    await mount('/?action=step&ref=n1')

    expect(isOpen('case-process-task-dialog')).toBe(true)
    expect(query()).toEqual({})
  })

  it('opens a form by its number', async () => {
    await mount('/?action=form&ref=4')

    expect(isOpen('case-forms-dialog')).toBe(true)
  })

  it('opens the process lightbox with the process chosen, whether or not it has a start form, and starts nothing', async () => {
    await mount('/?action=process&ref=with-form')

    expect(isOpen('case-process-start-dialog')).toBe(true)

    harness!.unmount()
    stub!.restore()
    await mount('/?action=process&ref=plain')

    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(stub!.calls.some((call) => call.path.includes('/api/ProcessInstance/Start'))).toBe(false)
    expect(query()).toEqual({})
  })

  it('opens the overrides on the requested request', async () => {
    await mount('/?action=overrides&ref=5')

    expect(isOpen('case-overrides-dialog')).toBe(true)
    expect(query()).toEqual({})
  })

  it('keeps the old suppression address working as an alias', async () => {
    await mount('/?suppression=5')

    expect(isOpen('case-overrides-dialog')).toBe(true)
    expect(query()).toEqual({})
  })

  it('ignores a request that is not on the case and strips the parameters', async () => {
    await mount('/?action=overrides&ref=99')

    expect(isOpen('case-overrides-dialog')).toBe(false)
    expect(query()).toEqual({})
  })

  it('ignores an unknown action without error', async () => {
    await mount('/?action=nonsense&ref=1&keep=1')

    expect(query()).toEqual({ keep: '1' })
    expect(isOpen('case-note-dialog')).toBe(false)
  })

  it('never runs a one click action from an address', async () => {
    await mount('/?action=release', { detail: { locked: true, lockedUser: 'alex' } })

    expect(
      stub!.calls
        .filter((call) => call.method !== 'GET' && !call.path.endsWith('/Search'))
        .map((call) => call.path),
    ).toEqual([])
    expect(query()).toEqual({})
  })

  it('ignores an action the viewer is not permitted', async () => {
    requests = [{ ...request, canDecide: false }]
    await mount('/?action=overrides&ref=5', { props: { canSuppress: false } })

    expect(isOpen('case-overrides-dialog')).toBe(false)
    expect(query()).toEqual({})
  })

  it('ignores a step that is not waiting for the viewer', async () => {
    await mount('/?action=step&ref=other')

    expect(isOpen('case-process-task-dialog')).toBe(false)
    expect(query()).toEqual({})
  })

  it('does not reopen after the lightbox is closed and the address is revisited without it', async () => {
    await mount('/?action=note')

    expect(isOpen('case-note-dialog')).toBe(true)
    ;(harness!.byTestId('case-note-cancel') as HTMLButtonElement | null)?.click()
    await harness!.settle()
    await router!.replace({ query: { ...router!.currentRoute.value.query } })
    await harness!.settle()

    expect(query()).toEqual({})
  })

  it('strips a link left on the address when the lightbox closes', async () => {
    await mount('/')
    await router!.replace({ query: { keep: '1' } })

    const actions = harness!.byTestId('case-decide-tab-note') as HTMLButtonElement

    actions.click()
    await harness!.settle()
    await router!.replace({ query: { keep: '1', action: 'nonsense' } })
    await harness!.settle()

    expect(query()).toEqual({ keep: '1' })
  })

  it('continues to the requested action after a successful take over', async () => {
    await mount('/?action=status', {
      permissions: [1, 18],
      detail: { lockedUser: 'sam' },
    })

    expect(isOpen('case-takeover-dialog')).toBe(true)
    expect(isOpen('case-status-dialog')).toBe(false)

    const reason = harness!.byTestId('case-takeover-reason') as HTMLTextAreaElement

    reason.value = 'On leave'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness!.settle()
    ;(harness!.byTestId('case-takeover-confirm') as HTMLButtonElement).click()
    await harness!.settle()
    await harness!.settle()

    expect(isOpen('case-takeover-dialog')).toBe(false)
    expect(isOpen('case-status-dialog')).toBe(true)
  })

  it('forgets the requested action when the take over is cancelled', async () => {
    await mount('/?action=status', {
      permissions: [1, 18],
      detail: { lockedUser: 'sam' },
    })
    ;(harness!.byTestId('case-takeover-cancel') as HTMLButtonElement).click()
    await harness!.settle()

    expect(isOpen('case-takeover-dialog')).toBe(false)
    expect(isOpen('case-status-dialog')).toBe(false)

    ;(harness!.byTestId('case-decide-tab-note') as HTMLButtonElement).click()
    await harness!.settle()

    expect(isOpen('case-note-dialog')).toBe(true)
    expect(isOpen('case-status-dialog')).toBe(false)
  })
})
