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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ProcessEditorPage from '../ProcessEditorPage.vue'
import { useConfirmStore } from '../../stores/confirm'

const me = vi.fn()
const saved = vi.fn()
let versionProp: Record<string, number> = {}

const handlers = new Map<string, (event: unknown) => void>()
const importXML = vi.fn(async (_xml: string) => undefined)
const saveXML = vi.fn(async () => ({ xml: '<bpmn:definitions/>' }))
const select = vi.fn()
const stepZoom = vi.fn()
const zoom = vi.fn()
const viewbox = vi.fn((box?: unknown) => ({
  x: 0,
  y: 0,
  width: 1000,
  height: 500,
  scale: 1,
  inner: { x: 0, y: 0, width: 400, height: 200 },
  outer: { width: 1000, height: 500 },
  ...(typeof box === 'object' && box !== null ? box : {}),
}))
const scrollToElement = vi.fn()
const destroy = vi.fn()
let created = 0
let options: Record<string, unknown> = {}

const documented = {
  id: 'review',
  businessObject: { $type: 'bpmn:UserTask', id: 'review', name: 'Review', get: () => undefined },
  outgoing: [],
  attachers: [],
}

const root = {
  id: 'review-alert',
  businessObject: {
    $type: 'bpmn:Process',
    id: 'review-alert',
    name: 'Review alert',
    get: (name: string) => (name === 'camunda:historyTimeToLive' ? '30' : undefined),
  },
}

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-editor-test'], queryFn: () => me() },
}))

vi.mock('bpmn-js/dist/assets/diagram-js.css', () => ({}))
vi.mock('bpmn-js/dist/assets/bpmn-js.css', () => ({}))
vi.mock('bpmn-js/dist/assets/bpmn-font/css/bpmn.css', () => ({}))
vi.mock('bpmn-js/lib/Modeler', () => ({
  default: class {
    constructor(given: Record<string, unknown>) {
      options = given
      created++
    }

    importXML = importXML
    saveXML = saveXML
    destroy = destroy

    get = (name: string) => {
      switch (name) {
        case 'eventBus':
          return {
            on: (event: string, callback: (event: unknown) => void) =>
              handlers.set(event, callback),
          }
        case 'commandStack':
          return { canUndo: () => false, canRedo: () => false, undo: vi.fn(), redo: vi.fn() }
        case 'canvas':
          return { zoom, scrollToElement, getRootElement: () => root, viewbox }
        case 'elementRegistry':
          return {
            getAll: () => [root, documented],
            get: (id: string) => [root, documented].find((element) => element.id === id),
          }
        case 'selection':
          return { select }
        case 'zoomScroll':
          return { zoom: vi.fn(), stepZoom }
        default:
          return {
            updateProperties: vi.fn(),
            updateModdleProperties: vi.fn(),
            create: vi.fn(),
            createShape: vi.fn(),
          }
      }
    }
  },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  versionProp = {}
  created = 0
  handlers.clear()
  vi.clearAllMocks()
})

const definition = {
  id: 7,
  definitionKey: 'review',
  kind: 1,
  name: 'Review',
  latestVersionNumber: 1,
  latestStatus: 1,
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
    status: 1,
    contentHash: 'h',
    guardVersion: 2,
    historyTimeToLive: 30,
    topics: [],
    calledDefinitionKeys: [],
    decisionKeys: [],
    runAsUser: null,
    requiredPermissions: [],
    submittedUser: null,
    submittedDate: null,
    decidedUser: null,
    decidedDate: null,
    decisionReason: null,
    deploymentId: null,
    engineDefinitionId: null,
    deployedDate: null,
    createdUser: 'alice',
    createdDate: null,
    content: '<bpmn:definitions id="old"/>',
    ...patch,
  }
}

const tools = [
  {
    name: 'CaseNoteInsert',
    group: 'Notes',
    title: 'Case note insert',
    description: 'Adds a note.',
    kindId: 2,
    requiredPermissions: [68],
    parameters: [],
    output: '',
  },
]

function routes(extra: StubRoute[] = []): StubRoute[] {
  return [
    ...extra,
    ['GET', /\/api\/ProcessTool$/, () => ({ status: 200, body: tools })],
    ['GET', /\/api\/ProcessDefinition$/, () => ({ status: 200, body: [definition] })],
    ['GET', /\/api\/ProcessDefinition\/Version\/11$/, () => ({ status: 200, body: version() })],
  ]
}

async function ready(): Promise<void> {
  await vi.waitFor(() => expect(importXML).toHaveBeenCalled(), { timeout: 5000 })
  await harness!.settle()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const field = harness!.byTestId(testId) as HTMLInputElement

  expect(field, testId).not.toBeNull()
  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
  field.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

describe('ProcessEditorPage', () => {
  it('denies someone without the author permission and never builds the modeller or loads anything', async () => {
    me.mockResolvedValue({ userName: 'bob', permissions: [44], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await harness.settle()

    expect(harness.byTestId('editor-denied')).not.toBeNull()
    expect(harness.byTestId('editor-canvas')).toBeNull()
    expect(created).toBe(0)
    expect(api.calls.filter((call) => call.path.startsWith('/api/ProcessDefinition'))).toEqual([])
  })

  it('builds the modeller with the camunda extension and the Jube palette module, bound to the canvas', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect(created).toBe(1)
    expect(Object.keys(options.moddleExtensions as object)).toEqual(['camunda', 'jube'])
    expect(options.additionalModules).toHaveLength(1)
    expect(options.container).toBe(harness.byTestId('editor-canvas'))
    expect(String(importXML.mock.calls[0]![0])).toContain('camunda:historyTimeToLive="30"')
    expect(harness.byTestId('editor-panel')).not.toBeNull()
  })

  it('destroys the modeller when the page goes away', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()
    harness.unmount()
    harness = undefined

    expect(destroy).toHaveBeenCalledTimes(1)
  })

  it('suggests a key from the name and saves the drawing as a new definition', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(
      routes([
        [
          'POST',
          /\/api\/ProcessDefinition\/Upload$/,
          () => ({
            status: 200,
            body: {
              accepted: true,
              version: version({ id: 12, processDefinitionId: 9 }),
              findings: [],
            },
          }),
        ],
      ]),
    )
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect(harness.byTestId('editor-save')?.hasAttribute('disabled')).toBe(true)

    await type('editor-name', 'Review a change')

    expect((harness.byTestId('editor-key') as HTMLInputElement).value).toBe('review-a-change')
    expect(harness.byTestId('editor-save')?.hasAttribute('disabled')).toBe(false)

    ;(harness.byTestId('editor-save') as HTMLElement).click()
    await vi.waitFor(() => expect(saved).toHaveBeenCalled())

    const upload = api.calls.find((call) => call.path.endsWith('/Upload'))

    expect(upload?.body).toEqual({
      kind: 1,
      name: 'Review a change',
      content: '<bpmn:definitions/>',
      processTypeId: 1,
    })
    expect(saved).toHaveBeenCalledWith(9, 12)
  })

  it('asks a new process for its type, a case by default, and sends the one chosen', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(
      routes([
        [
          'POST',
          /\/api\/ProcessDefinition\/Upload$/,
          () => ({ status: 200, body: { accepted: false, version: null, findings: [] } }),
        ],
      ]),
    )
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect((harness.byTestId('editor-type-1') as HTMLInputElement).checked).toBe(true)
    ;(harness.byTestId('editor-type-3') as HTMLInputElement).click()
    await type('editor-name', 'Review a change')
    ;(harness.byTestId('editor-save') as HTMLElement).click()
    await vi.waitFor(() =>
      expect(api!.calls.some((call) => call.path.endsWith('/Upload'))).toBe(true),
    )

    expect(api.calls.find((call) => call.path.endsWith('/Upload'))?.body).toMatchObject({
      processTypeId: 3,
    })
  })

  it('shows a stored type as a fact with no control to change it', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    versionProp = { hostedVersionId: 11 }
    api = stubApi(
      routes([
        [
          'GET',
          /\/api\/ProcessDefinition$/,
          () => ({ status: 200, body: [{ ...definition, processTypeId: 2 }] }),
        ],
      ]),
    )
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()
    await vi.waitFor(() => expect(harness!.byTestId('editor-type-fact')).not.toBeNull())

    expect(harness.byTestId('editor-type')).toBeNull()
  })

  it('lets a process with no type be given one and says that the choice is permanent', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    versionProp = { hostedVersionId: 11 }
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()
    await vi.waitFor(() => expect(harness!.byTestId('editor-type')).not.toBeNull())

    expect(harness.byTestId('editor-type-permanent')).not.toBeNull()
    expect(
      [1, 2, 3, 4].some(
        (id) => (harness!.byTestId(`editor-type-${id}`) as HTMLInputElement).checked,
      ),
    ).toBe(false)
  })

  it('will not save a key the guard would refuse or one that is already a process', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    await type('editor-name', 'Review')
    await type('editor-key', 'Bad Key')

    expect(harness.byTestId('editor-key-invalid')).not.toBeNull()
    expect(harness.byTestId('editor-save')?.hasAttribute('disabled')).toBe(true)

    await type('editor-key', 'review')

    expect(harness.byTestId('editor-key-taken')).not.toBeNull()
    expect(harness.byTestId('editor-save')?.hasAttribute('disabled')).toBe(true)
  })

  it('shows what the guard refused and selects the element a finding is about', async () => {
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
                  code: 'ErrorBoundaryRequired',
                  message: "The service task 'review' (x) needs one.",
                  line: null,
                  column: null,
                  isWarning: false,
                },
                {
                  code: 'UserTaskNeedsInstruction',
                  message: "The user task 'review' says nothing.",
                  line: 2,
                  column: 3,
                  isWarning: true,
                },
              ],
            },
          }),
        ],
      ]),
    )
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()
    await type('editor-name', 'Review')
    await type('editor-key', 'review-x')
    ;(harness.byTestId('editor-save') as HTMLElement).click()
    await vi.waitFor(() => expect(harness!.byTestId('editor-guard-findings')).not.toBeNull())

    const text = harness.byTestId('editor-guard-findings')!.textContent!

    expect(text.indexOf('ErrorBoundaryRequired')).toBeLessThan(
      text.indexOf('UserTaskNeedsInstruction'),
    )
    expect(saved).not.toHaveBeenCalled()

    ;(harness.byTestId('editor-finding-guard-0-ErrorBoundaryRequired') as HTMLElement).click()
    await harness.settle()

    expect(select).toHaveBeenCalledWith(documented)
    expect(zoom).toHaveBeenCalledWith(1, 'auto')
    expect(scrollToElement).toHaveBeenCalledWith(documented)
  })

  it('fits the diagram with room for the palette as soon as it has opened', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect(zoom).toHaveBeenCalledWith('fit-viewport')
    expect(viewbox).toHaveBeenCalledWith(expect.objectContaining({ x: -104, y: -24 }))
  })

  it('lists live checks while drawing and selects the element when one is clicked', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect(harness.byTestId('editor-local-findings')?.textContent).toContain(
      'Review does not say what the person must do.',
    )

    ;(
      harness.byTestId('editor-finding-local-UserTaskNeedsInstruction-review') as HTMLElement
    ).click()
    await harness.settle()

    expect(select).toHaveBeenCalledWith(documented)
  })

  it('loads the tool catalogue for the step browser and offers a notes toggle that is display only', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect(
      api.calls.some((call) => call.method === 'GET' && call.path === '/api/ProcessTool'),
    ).toBe(true)

    const toggle = harness.byTestId('editor-notes') as HTMLButtonElement

    expect(toggle.getAttribute('aria-pressed')).toBe('false')

    toggle.click()
    await harness.settle()

    expect(toggle.getAttribute('aria-pressed')).toBe('true')
  })

  it('opens and closes the Try it panel from the toolbar, which can try a drawing that is not yet saved', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect(harness.byTestId('editor-try-it')).toBeNull()

    ;(harness.byTestId('editor-try-it-open') as HTMLElement).click()
    await harness.settle()

    expect(harness.byTestId('editor-try-it')).not.toBeNull()
    expect(harness.byTestId('try-dry-run')).not.toBeNull()

    ;(harness.byTestId('try-close') as HTMLElement).click()
    await harness.settle()

    expect(harness.byTestId('editor-try-it')).toBeNull()
  })

  it('opens an existing version, keeps its key and name fixed and saves a new version of it', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    versionProp = { hostedVersionId: 11 }
    api = stubApi(
      routes([
        [
          'POST',
          /\/api\/ProcessDefinition\/Upload$/,
          () => ({
            status: 200,
            body: { accepted: true, version: version({ id: 13, versionNumber: 2 }), findings: [] },
          }),
        ],
      ]),
    )
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    expect(importXML).toHaveBeenCalledWith('<bpmn:definitions id="old"/>')
    expect((harness.byTestId('editor-key') as HTMLInputElement).value).toBe('review')
    expect((harness.byTestId('editor-key') as HTMLInputElement).readOnly).toBe(true)
    expect((harness.byTestId('editor-name') as HTMLInputElement).value).toBe('Review')
    expect(harness.byTestId('editor-state')?.textContent?.trim()).not.toBe('')

    ;(harness.byTestId('editor-save') as HTMLElement).click()
    await vi.waitFor(() => expect(saved).toHaveBeenCalled())

    expect(api.calls.find((call) => call.path.endsWith('/Upload'))?.body).toEqual({
      kind: 1,
      name: 'Review',
      content: '<bpmn:definitions/>',
      processTypeId: null,
    })
  })

  it('zooms the diagram from the toolbar', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await ready()

    harness.byTestId('editor-zoom-in')!.click()
    harness.byTestId('editor-zoom-out')!.click()

    expect(stepZoom.mock.calls).toEqual([[1], [-1]])
  })

  it('saves the draft before it runs it and holds the editor until the panel closes', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    const hold = vi.fn()
    api = stubApi(
      routes([
        [
          'POST',
          /\/api\/ProcessDefinition\/Upload$/,
          () => ({
            status: 200,
            body: { accepted: true, version: version({ id: 12 }), findings: [] },
          }),
        ],
        [
          'POST',
          /\/api\/ProcessDryRun\/Version\/12$/,
          () => ({ status: 200, body: { ran: false, findings: [] } }),
        ],
      ]),
    )
    harness = await mountWith(ProcessEditorPage, { onSaved: saved, onHold: hold })
    await ready()
    await type('editor-name', 'Review a change')
    harness.byTestId('editor-try-it-open')!.click()
    await harness.settle()
    harness.byTestId('try-dry-run')!.click()

    await vi.waitFor(() =>
      expect(api!.calls.some((call) => call.path.endsWith('/ProcessDryRun/Version/12'))).toBe(true),
    )

    expect(saved).not.toHaveBeenCalled()
    expect(hold).toHaveBeenLastCalledWith(true)

    harness.byTestId('editor-try-it-open')!.click()
    await vi.waitFor(() => expect(hold).toHaveBeenLastCalledWith(false))
  })

  it('does not draw a decision table', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    versionProp = { hostedVersionId: 11 }
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessDefinition\/Version\/11$/,
        () => ({ status: 200, body: version({ kind: 2 }) }),
      ],
      ['GET', /\/api\/ProcessDefinition$/, () => ({ status: 200, body: [definition] })],
    ])
    harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
    await harness.settle()
    await harness.settle()

    expect(harness.byTestId('editor-not-bpmn')).not.toBeNull()
    expect(created).toBe(0)
  })

  it('downloads the drawing as a bpmn file named after the key', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    versionProp = { hostedVersionId: 11 }
    api = stubApi(routes())

    const urls: Blob[] = []
    const original = { create: URL.createObjectURL, revoke: URL.revokeObjectURL }

    URL.createObjectURL = (blob: Blob | MediaSource) => {
      urls.push(blob as Blob)

      return 'blob:x'
    }
    URL.revokeObjectURL = () => undefined

    const names: string[] = []
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      names.push(this.download)
    })

    try {
      harness = await mountWith(ProcessEditorPage, { ...versionProp, onSaved: saved })
      await ready()
      ;(harness.byTestId('editor-download') as HTMLElement).click()
      await vi.waitFor(() => expect(names).toEqual(['review.bpmn']))

      expect(await urls[0]!.text()).toBe('<bpmn:definitions/>')
    } finally {
      click.mockRestore()
      URL.createObjectURL = original.create
      URL.revokeObjectURL = original.revoke
    }
  })
})

function unloadBlocked(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

describe('ProcessEditorPage unsaved drawing', () => {
  it('asks before closing a new process that has been named and stays on a no', async () => {
    me.mockResolvedValue({ userName: 'alice', permissions: [81], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessEditorPage, {}, ['close'])
    await ready()

    expect(unloadBlocked()).toBe(false)

    await type('editor-name', 'Review a change')

    expect(unloadBlocked()).toBe(true)

    const confirm = useConfirmStore(harness.pinia)

    ;(harness.byTestId('editor-close') as HTMLElement).click()
    await harness.settle()
    confirm.answer(false)
    await harness.settle()

    expect(harness.mounted.emitted.close ?? []).toHaveLength(0)

    ;(harness.byTestId('editor-close') as HTMLElement).click()
    await harness.settle()
    confirm.answer(true)
    await harness.settle()

    expect(harness.mounted.emitted.close).toHaveLength(1)
    expect(unloadBlocked()).toBe(false)
  })
})
