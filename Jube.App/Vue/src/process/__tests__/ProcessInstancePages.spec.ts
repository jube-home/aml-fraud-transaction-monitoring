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
import ProcessInstancePage from '../ProcessInstancePage.vue'

const me = vi.fn()
const replace = vi.fn()

vi.mock('vue-router', () => ({
  onBeforeRouteLeave: () => undefined,
  onBeforeRouteUpdate: () => undefined,
  useRoute: () => ({ params: { id: '7' } }),
  useRouter: () => ({ replace }),
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (_props, { slots }) =>
      () =>
        h('a', slots.default?.()),
  }),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-instances-test'], queryFn: () => me() },
}))

vi.mock('../BpmnPreview.vue', () => ({
  default: defineComponent({
    props: { xml: { type: String, default: '' }, markers: { type: Object, default: undefined } },
    setup: (props) => () =>
      h('div', { 'data-testid': 'preview-stub', 'data-markers': JSON.stringify(props.markers) }),
  }),
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `incident-${action}-${row.id}`,
  ),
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

const row = {
  instanceId: 7,
  definitionKey: 'review',
  businessKey: 'case-9',
  startedUser: 'svc',
  hookId: 3,
  createdDate: '2026-11-17T09:00:00Z',
  state: 'ACTIVE',
  endTime: null,
}

function detail(canRetry: boolean): Record<string, unknown> {
  return {
    instance: row,
    diagramXml: '<x/>',
    versionNumber: 2,
    activities: [
      {
        activityId: 'Done',
        name: 'Done',
        type: 'serviceTask',
        cancelled: false,
        startTime: null,
        endTime: '2026-11-17T09:00:01Z',
      },
    ],
    incidents: [
      {
        id: 'inc 1',
        type: 'failedExternalTask',
        message: 'boom',
        activityId: 'Bad',
        timestamp: null,
        open: true,
        canRetry,
      },
    ],
    steps: [
      {
        topic: 'jube.agent.x',
        activityId: 'Bad',
        status: 4,
        attempts: 3,
        errorCode: 'StepFailed',
        startedDate: '2026-11-17T09:00:00Z',
        finishedDate: null,
        acknowledgedDate: null,
        correlationId: 'process:p:t',
      },
    ],
    variables: [{ name: 'score', typeId: 2, value: '7' }],
    engineReachable: true,
  }
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('ProcessInstancePage', () => {
  it('shows the diagram with history markers, steps, variables and the incident', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(false) })],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    const markers = JSON.parse(
      harness.byTestId('preview-stub')?.getAttribute('data-markers') ?? '{}',
    )

    expect(markers.completed).toEqual(['Done'])
    expect(markers.incident).toEqual(['Bad'])
    expect(harness.byTestId('instance-steps')?.textContent).toContain('jube.agent.x')
    expect(harness.byTestId('instance-steps')?.textContent).toContain('process:p:t')
    expect(harness.byTestId('instance-variables')?.textContent).toContain('score')
    expect(harness.byTestId('incident-retry-inc 1')).toBeNull()
  })

  it('offers the Ask Jooby run of an agent step only when the step recorded one', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(false) })],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    expect(harness.byTestId('instance-agent-run')).toBeNull()

    harness.unmount()
    api.restore()
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessInstance\/7$/,
        () => ({
          status: 200,
          body: {
            ...detail(false),
            variables: [{ name: 'assess_rootRunId', typeId: 2, value: '37' }],
          },
        }),
      ],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    expect(harness.byTestId('instance-agent-run')).not.toBeNull()
  })

  it('shows the display name of the process in the summary and the key when there is none', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessInstance\/7$/,
        () => ({
          status: 200,
          body: { ...detail(false), instance: { ...row, definitionName: 'Approve a change' } },
        }),
      ],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    expect(harness.byTestId('instance-summary')?.textContent).toContain('Approve a change')

    harness.unmount()
    api.restore()
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(false) })],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    expect(harness.byTestId('instance-summary')?.textContent).toContain('review')
  })

  it('offers retry only where the server says it may and posts it', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82, 84], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(true) })],
      ['POST', /\/Incident\/inc%201\/Retry$/, () => ({ status: 204 })],
    ])
    harness = await mountWith(ProcessInstancePage, {})
    await click('incident-retry-inc 1')

    expect(
      api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/7/Incident/inc%201/Retry')),
    ).toBe(true)
  })

  it('lets an administrator cancel a running process with a reason and nobody else', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(false) })],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    expect(harness.byTestId('instance-cancel')).toBeNull()
    harness.unmount()
    api.restore()

    me.mockResolvedValue({ userName: 'x', permissions: [82, 84], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(false) })],
      ['POST', /\/api\/ProcessInstance\/7\/Cancel$/, () => ({ status: 204 })],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    expect((harness.byTestId('instance-cancel-button') as HTMLButtonElement).disabled).toBe(true)

    const reason = harness.byTestId('instance-cancel-reason') as HTMLInputElement

    reason.value = 'Stuck on a removed task'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    await click('instance-cancel-button')

    expect(api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/Cancel'))?.body).toEqual({
      reason: 'Stuck on a removed task',
    })
  })

  it('says so when the engine could not be reached', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessInstance\/7$/,
        () => ({ status: 200, body: { ...detail(false), engineReachable: false } }),
      ],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    expect(harness.byTestId('instance-engine-down')).not.toBeNull()
  })

  it('shows a plain failure when the instance is not found', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 404 })]])
    harness = await mountWith(ProcessInstancePage, {})

    expect(harness.byTestId('instance-failed')).not.toBeNull()
  })
})

function unloadBlocked(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

describe('ProcessInstancePage unsaved cancel reason', () => {
  it('guards the tab while a cancel reason is typed', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82, 84], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(false) })],
    ])
    harness = await mountWith(ProcessInstancePage, {})

    const reason = harness.byTestId('instance-cancel-reason') as HTMLInputElement | null

    expect(reason).not.toBeNull()
    expect(unloadBlocked()).toBe(false)

    reason!.value = 'Raised in error'
    reason!.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()

    expect(unloadBlocked()).toBe(true)
  })
})
