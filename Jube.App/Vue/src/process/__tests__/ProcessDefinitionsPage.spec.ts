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

import {afterEach, describe, expect, it, vi} from 'vitest'
import {defineComponent, h} from 'vue'
import {mountWith, stubApi, type Harness, type StubRoute} from '../../cases/checklist/__tests__/support'
import ProcessDefinitionsPage from '../ProcessDefinitionsPage.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: {queryKey: ['me-process-test'], queryFn: () => me()},
}))

vi.mock('../BpmnPreview.vue', () => ({
  default: defineComponent({
    props: {xml: {type: String, default: ''}},
    setup: (props) => () => h('div', {'data-testid': 'preview-stub'}, props.xml.slice(0, 10)),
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

const definition = {
  id: 7,
  definitionKey: 'review',
  kind: 1,
  name: 'Review',
  latestVersionNumber: 1,
  latestStatus: 2,
  approvedVersionNumber: null,
  createdUser: 'alice',
  createdDate: null,
}

function version(patch: Record<string, unknown> = {}): Record<string, unknown> {
  return {
    id: 11,
    processDefinitionId: 7,
    definitionKey: 'review',
    kind: 1,
    versionNumber: 1,
    status: 2,
    contentHash: 'h',
    guardVersion: 2,
    historyTimeToLiveDays: 7,
    topics: ['jube.step.demo'],
    calledDefinitionKeys: [],
    decisionKeys: [],
    runAsUser: 'svc',
    requiredPermissions: [82],
    submittedUser: 'alice',
    submittedDate: null,
    decidedUser: null,
    decidedDate: null,
    decisionReason: null,
    deploymentId: null,
    engineDefinitionId: null,
    deployedDate: null,
    createdUser: 'alice',
    createdDate: null,
    content: '<bpmn:definitions/>',
    ...patch,
  }
}

function routes(extra: StubRoute[] = []): StubRoute[] {
  return [
    ...extra,
    ['GET', /\/api\/ProcessDefinition$/, () => ({status: 200, body: [definition]})],
    ['GET', /\/api\/ProcessDefinition\/7\/Versions$/, () => ({status: 200, body: [version()]})],
    ['GET', /\/api\/ProcessDefinition\/Version\/11$/, () => ({status: 200, body: version()})],
  ]
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLInputElement | HTMLTextAreaElement

  element.value = value
  element.dispatchEvent(new Event('input', {bubbles: true}))
  await harness!.settle()
}

describe('ProcessDefinitionsPage', () => {
  it('denies someone who holds neither permission and loads nothing', async () => {
    me.mockResolvedValue({userName: 'nobody', permissions: [1], landlord: false})
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-denied')).not.toBeNull()
    expect(harness.byTestId('process-table')).toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessDefinition'))).toEqual([])
  })

  it('lists definitions with a count of those waiting for approval', async () => {
    me.mockResolvedValue({userName: 'bob', permissions: [44], landlord: false})
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-table')?.textContent).toContain('review')
    expect(harness.byTestId('process-pending')?.textContent).toContain('1')
    expect(harness.byTestId('process-upload')).toBeNull()
  })

  it('shows the upload form to an author and the guard findings when a document is refused', async () => {
    me.mockResolvedValue({userName: 'alice', permissions: [81], landlord: false})
    api = stubApi(routes([
      [
        'POST',
        /\/api\/ProcessDefinition\/Upload$/,
        () => ({
          status: 200,
          body: {
            accepted: false,
            version: null,
            findings: [{code: 'ExpressionNotAllowed', message: 'Not permitted here.', line: 3, column: 9}],
          },
        }),
      ],
    ]))
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-upload')).not.toBeNull()
    expect(harness.byTestId('process-upload-submit')?.hasAttribute('disabled')).toBe(true)

    await type('process-upload-name', 'Review')
    await type('process-upload-content', '<bpmn:definitions/>')
    await click('process-upload-submit')

    const upload = api.calls.find((c) => c.path.endsWith('/Upload'))

    expect(upload?.body).toEqual({kind: 1, name: 'Review', content: '<bpmn:definitions/>'})
    expect(harness.byTestId('process-findings')?.textContent).toContain('ExpressionNotAllowed')
    expect(harness.byTestId('process-findings')?.textContent).toContain('3:9')
  })

  it('does not offer a person approval of a version they uploaded or submitted', async () => {
    me.mockResolvedValue({userName: 'alice', permissions: [44, 81], landlord: false})
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})
    await click('process-open-7')

    expect(harness.byTestId('process-approve-11')).toBeNull()
    expect(harness.byTestId('process-reject-11')).toBeNull()
    expect(harness.byTestId('process-retract-11')).not.toBeNull()
  })

  it('approves a version for a different approver, then refreshes', async () => {
    me.mockResolvedValue({userName: 'bob', permissions: [44], landlord: false})
    api = stubApi(routes([
      ['POST', /\/Version\/11\/Approve$/, () => ({status: 200, body: version({status: 3})})],
    ]))
    harness = await mountWith(ProcessDefinitionsPage, {})
    await click('process-open-7')
    await click('process-approve-11')

    expect(api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/Version/11/Approve'))).toBe(true)
  })

  it('will not reject without a reason', async () => {
    me.mockResolvedValue({userName: 'bob', permissions: [44], landlord: false})
    api = stubApi(routes([
      ['POST', /\/Version\/11\/Reject$/, () => ({status: 200, body: version({status: 4})})],
    ]))
    harness = await mountWith(ProcessDefinitionsPage, {})
    await click('process-open-7')
    await click('process-reject-11')

    expect(harness.byTestId('process-reject-confirm')?.hasAttribute('disabled')).toBe(true)

    await type('process-reason', 'Calls the wrong agent.')
    await click('process-reject-confirm')

    const reject = api.calls.find((c) => c.path.endsWith('/Version/11/Reject'))

    expect(reject?.body).toEqual({reason: 'Calls the wrong agent.'})
  })

  it('needs a run-as user and valid permission ids before a draft can be submitted', async () => {
    me.mockResolvedValue({userName: 'alice', permissions: [81], landlord: false})
    api = stubApi([
      ['GET', /\/api\/ProcessDefinition$/, () => ({status: 200, body: [{...definition, latestStatus: 1}]})],
      [
        'GET',
        /\/api\/ProcessDefinition\/7\/Versions$/,
        () => ({status: 200, body: [version({status: 1, submittedUser: null})]}),
      ],
      ['GET', /\/Version\/11$/, () => ({status: 200, body: version({status: 1})})],
      ['POST', /\/Version\/11\/Submit$/, () => ({status: 200, body: version()})],
    ])
    harness = await mountWith(ProcessDefinitionsPage, {})
    await click('process-open-7')
    await click('process-submit-11')

    expect(harness.byTestId('process-submit-confirm')?.hasAttribute('disabled')).toBe(true)

    await type('process-runas', 'svc')
    await type('process-permissions', 'nonsense')

    expect(harness.byTestId('process-submit-confirm')?.hasAttribute('disabled')).toBe(true)

    await type('process-permissions', '82, 81')
    expect(harness.byTestId('process-submit-confirm')?.hasAttribute('disabled')).toBe(false)

    await click('process-submit-confirm')

    const submit = api.calls.find((c) => c.path.endsWith('/Version/11/Submit'))

    expect(submit?.body).toEqual({runAsUser: 'svc', requiredPermissions: [81, 82]})
  })

  it('shows the version details and previews a process but not a decision table', async () => {
    me.mockResolvedValue({userName: 'bob', permissions: [44], landlord: false})
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})
    await click('process-open-7')
    await click('process-view-11')

    expect(harness.byTestId('process-viewer')?.textContent).toContain('jube.step.demo')
    expect(harness.byTestId('preview-stub')).not.toBeNull()

    api.restore()
    api = stubApi([
      ['GET', /\/api\/ProcessDefinition$/, () => ({status: 200, body: [{...definition, kind: 2}]})],
      ['GET', /\/7\/Versions$/, () => ({status: 200, body: [version({kind: 2})]})],
      ['GET', /\/Version\/11$/, () => ({status: 200, body: version({kind: 2})})],
    ])
    harness.unmount()
    harness = await mountWith(ProcessDefinitionsPage, {})
    await click('process-open-7')
    await click('process-view-11')

    expect(harness.byTestId('preview-stub')).toBeNull()
  })
})
