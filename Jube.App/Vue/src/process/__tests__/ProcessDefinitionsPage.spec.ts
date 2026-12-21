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
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ProcessDefinitionsPage from '../ProcessDefinitionsPage.vue'
import { useConfirmStore } from '../../stores/confirm'

const me = vi.fn()
const push = vi.fn()
let query: Record<string, string> = { path: 'section:definitions' }

vi.mock('vue-router', () => ({
  onBeforeRouteLeave: () => undefined,
  onBeforeRouteUpdate: () => undefined,
  useRoute: () => ({ query: query }),
  useRouter: () => ({ push, replace: vi.fn() }),
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (props, { slots }) =>
      () =>
        h('a', { 'data-to': JSON.stringify(props.to) }, slots.default?.()),
  }),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-process-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `process-${action}-${row.id ?? row.version}`,
  ),
}))

vi.mock('../ProcessEditorPage.vue', () => ({
  default: defineComponent({
    props: { hostedVersionId: { type: Number, default: undefined } },
    setup:
      (props, { slots }) =>
      () =>
        h(
          'div',
          { 'data-testid': 'editor-stub', 'data-version': String(props.hostedVersionId ?? 'new') },
          [slots.after?.(), slots.footer?.()],
        ),
  }),
}))

vi.mock('../BpmnPreview.vue', () => ({
  default: defineComponent({
    props: { xml: { type: String, default: '' } },
    setup: (props) => () => h('div', { 'data-testid': 'preview-stub' }, props.xml.slice(0, 10)),
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  query = { path: 'section:definitions' }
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
    ['GET', /\/api\/ProcessDefinition$/, () => ({ status: 200, body: [definition] })],
    ['GET', /\/api\/ProcessDefinition\/7\/Versions$/, () => ({ status: 200, body: [version()] })],
    ['GET', /\/api\/ProcessDefinition\/Version\/11$/, () => ({ status: 200, body: version() })],
  ]
}

async function click_(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLInputElement | HTMLTextAreaElement

  element.value = value
  element.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

async function openVersions(): Promise<void> {
  await click_('process-open-7')
}

describe('ProcessDefinitionsPage', () => {
  it('denies someone who holds neither permission and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'nobody', permissions: [1], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-denied')).not.toBeNull()
    expect(harness.byTestId('process-table')).toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessDefinition'))).toEqual([])
  })

  it('lists definitions with a count of those waiting for approval', async () => {
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-table')?.textContent).toContain('review')
    expect(harness.byTestId('process-pending')?.textContent).toContain('1')
    expect(harness.byTestId('process-table')?.textContent).toMatch(/Review\s*review/)
    expect(harness.byTestId('process-upload')).toBeNull()
  })

  it('has a type column in the definitions grid', async () => {
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    api = stubApi(
      routes([
        [
          'GET',
          /\/api\/ProcessDefinition$/,
          () => ({
            status: 200,
            body: [
              { ...definition, processTypeId: 2 },
              { ...definition, id: 8, definitionKey: 'older', processTypeId: null },
            ],
          }),
        ],
      ]),
    )
    harness = await mountWith(ProcessDefinitionsPage, {})

    const types = [...harness.root.querySelectorAll('[data-field="processTypeId"]')].map((cell) =>
      cell.textContent?.trim(),
    )

    expect(types).toEqual(['2', ''])
  })

  it('shows the upload form to an author and the guard findings when a document is refused', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(
      routes([
        [
          'POST',
          /\/api\/ProcessDefinition\/Upload$/,
          () => ({
            status: 200,
            body: {
              accepted: false,
              version: null,
              findings: [
                {
                  code: 'ExpressionNotAllowed',
                  message: 'Not permitted here.',
                  line: 3,
                  column: 9,
                },
              ],
            },
          }),
        ],
      ]),
    )
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-upload')).toBeNull()

    await click_('process-upload-toggle')

    expect(harness.byTestId('process-upload')).not.toBeNull()
    expect(harness.byTestId('process-upload-submit')?.hasAttribute('disabled')).toBe(true)

    await type('process-upload-name', 'Review')
    await type('process-upload-content', '<bpmn:definitions/>')
    await click_('process-upload-submit')

    const upload = api.calls.find((c) => c.path.endsWith('/Upload'))

    expect(upload?.body).toEqual({
      kind: 1,
      name: 'Review',
      content: '<bpmn:definitions/>',
      processTypeId: null,
    })
    expect(harness.byTestId('process-findings')?.textContent).toContain('ExpressionNotAllowed')
    expect(harness.byTestId('process-findings')?.textContent).toContain('3:9')
  })

  it('does not send a document that holds a template marker and says why', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(
      routes([
        [
          'POST',
          /\/api\/ProcessDefinition\/Upload$/,
          () => ({
            status: 200,
            body: {
              accepted: false,
              version: null,
              findings: [
                {
                  code: 'ExpressionNotAllowed',
                  message: 'Not permitted here.',
                  line: 3,
                  column: 9,
                },
              ],
            },
          }),
        ],
      ]),
    )
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-upload')).toBeNull()

    await click_('process-upload-toggle')
    await type('process-upload-name', 'Review')
    await type('process-upload-content', '<bpmn:definitions>${x}</bpmn:definitions>')

    expect(harness.byTestId('process-upload-delimiter')).not.toBeNull()
    expect(harness.byTestId('process-upload-submit')?.hasAttribute('disabled')).toBe(true)
    expect(api!.calls.some((call) => call.method === 'POST')).toBe(false)
  })

  it('does not offer a person approval of a version they uploaded or submitted', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [44, 81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})
    await openVersions()

    expect(harness.byTestId('approval-panel')).not.toBeNull()
    expect(harness.byTestId('process-approve-1')).toBeNull()
    expect(harness.byTestId('process-reject-1')).toBeNull()
    expect(harness.byTestId('process-retract-1')).not.toBeNull()
  })

  it('approves a version for a different approver through the approval panel, then refreshes', async () => {
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    api = stubApi(
      routes([
        ['POST', /\/Version\/11\/Approve$/, () => ({ status: 200, body: version({ status: 3 }) })],
      ]),
    )
    harness = await mountWith(ProcessDefinitionsPage, {})
    await openVersions()
    await click_('process-approve-1')

    expect(
      api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/Version/11/Approve')),
    ).toBe(true)
  })

  it('will not reject without a reason', async () => {
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    api = stubApi(
      routes([
        ['POST', /\/Version\/11\/Reject$/, () => ({ status: 200, body: version({ status: 4 }) })],
      ]),
    )
    harness = await mountWith(ProcessDefinitionsPage, {})
    await openVersions()
    await click_('process-reject-1')

    expect(harness.byTestId('approval-reasons')).not.toBeNull()
    expect(api.calls.some((c) => c.path.endsWith('/Version/11/Reject'))).toBe(false)
  })

  it('needs a run-as user and valid permission ids before a draft can be submitted', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessDefinition$/,
        () => ({ status: 200, body: [{ ...definition, latestStatus: 1 }] }),
      ],
      [
        'GET',
        /\/api\/ProcessDefinition\/7\/Versions$/,
        () => ({ status: 200, body: [version({ status: 1, submittedUser: null })] }),
      ],
      ['GET', /\/Version\/11$/, () => ({ status: 200, body: version({ status: 1 }) })],
      ['POST', /\/Version\/11\/Submit$/, () => ({ status: 200, body: version() })],
    ])
    harness = await mountWith(ProcessDefinitionsPage, {})
    await openVersions()
    await click_('process-submit-1')

    expect(harness.byTestId('process-submit-confirm')?.hasAttribute('disabled')).toBe(true)

    await type('process-runas', 'svc')
    await type('process-permissions', 'nonsense')

    expect(harness.byTestId('process-submit-confirm')?.hasAttribute('disabled')).toBe(true)

    await type('process-permissions', '82, 81')
    expect(harness.byTestId('process-submit-confirm')?.hasAttribute('disabled')).toBe(false)

    await click_('process-submit-confirm')

    const submit = api.calls.find((c) => c.path.endsWith('/Version/11/Submit'))

    expect(submit?.body).toEqual({ runAsUser: 'svc', requiredPermissions: [81, 82] })
  })

  it('opens a version from the approval panel and previews a process but not a decision table', async () => {
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})
    await openVersions()
    await click_('process-open-1')

    expect(harness.byTestId('process-viewer')?.textContent).toContain('jube.step.demo')
    expect(harness.byTestId('preview-stub')).not.toBeNull()

    api.restore()
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessDefinition$/,
        () => ({ status: 200, body: [{ ...definition, kind: 2 }] }),
      ],
      ['GET', /\/7\/Versions$/, () => ({ status: 200, body: [version({ kind: 2 })] })],
      ['GET', /\/Version\/11$/, () => ({ status: 200, body: version({ kind: 2 }) })],
    ])
    harness.unmount()
    harness = await mountWith(ProcessDefinitionsPage, {})
    await openVersions()
    await click_('process-open-1')

    expect(harness.byTestId('preview-stub')).toBeNull()
  })

  it('downloads a version as <key>-v<number>.bpmn from its own page', async () => {
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    api = stubApi(routes())

    const saved: { name: string; blob: Blob }[] = []
    const original = { create: URL.createObjectURL, revoke: URL.revokeObjectURL }
    let last: Blob | null = null

    URL.createObjectURL = (blob: Blob | MediaSource) => {
      last = blob as Blob

      return 'blob:x'
    }
    URL.revokeObjectURL = () => undefined

    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      saved.push({ name: this.download, blob: last! })
    })

    try {
      harness = await mountWith(ProcessDefinitionsPage, {})
      await openVersions()
      await click_('process-open-1')
      await click_('process-viewer-download')
      await vi.waitFor(() => expect(saved).toHaveLength(1))

      expect(saved[0]!.name).toBe('review-v1.bpmn')
      expect(await saved[0]!.blob.text()).toBe('<bpmn:definitions/>')
    } finally {
      click.mockRestore()
      URL.createObjectURL = original.create
      URL.revokeObjectURL = original.revoke
    }
  })

  it('names a decision table download .dmn and offers no editor for it', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessDefinition$/,
        () => ({ status: 200, body: [{ ...definition, kind: 2 }] }),
      ],
      [
        'GET',
        /\/api\/ProcessDefinition\/7\/Versions$/,
        () => ({ status: 200, body: [version({ kind: 2 })] }),
      ],
      [
        'GET',
        /\/api\/ProcessDefinition\/Version\/11$/,
        () => ({ status: 200, body: version({ kind: 2 }) }),
      ],
    ])
    harness = await mountWith(ProcessDefinitionsPage, {})
    await openVersions()
    await click_('process-open-1')

    expect(harness.byTestId('process-viewer-download')?.textContent).toContain('Download DMN')
    expect(harness.byTestId('process-version-editor')).toBeNull()
  })

  it('edits the latest version in the record for an author, and offers New process to nobody else', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})

    await click_('process-new')

    expect(harness.byTestId('beat-create')).not.toBeNull()
    expect(harness.byTestId('editor-stub')?.getAttribute('data-version')).toBe('new')

    await click_('receipt-definitions')
    await openVersions()
    await harness.settle()

    expect(harness.byTestId('process-properties')?.getAttribute('data-version')).toBe('11')

    harness.unmount()
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    harness = await mountWith(ProcessDefinitionsPage, {})

    expect(harness.byTestId('process-new')).toBeNull()

    await openVersions()

    expect(harness.byTestId('process-properties')?.getAttribute('data-version')).toBeNull()
  })
})

function unloadBlocked(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

describe('ProcessDefinitionsPage unsaved input', () => {
  it('asks before a definition is opened over a pasted upload', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessDefinitionsPage, {})
    await click_('process-upload-toggle')
    await type('process-upload-content', '<bpmn:definitions/>')

    expect(unloadBlocked()).toBe(true)

    const confirm = useConfirmStore(harness.pinia)

    await click_('process-open-7')
    confirm.answer(false)
    await harness.settle()

    expect(harness.byTestId('process-upload-content')).not.toBeNull()

    await click_('process-open-7')
    confirm.answer(true)
    await harness.settle()

    expect(harness.byTestId('process-detail')).not.toBeNull()
    expect(unloadBlocked()).toBe(false)
  })
})
