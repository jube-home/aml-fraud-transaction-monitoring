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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, h } from 'vue'
import type { Router } from 'vue-router'
import { activeCommands } from '../../../hotkeys/commands'
import { handleKeydown } from '../../../hotkeys/dispatcher'
import { useToastStore } from '../../../stores/toasts'
import {
  installDialogStubs,
  settle,
  type Harness,
  type StubRoute,
  type stubApi,
} from '../../checklist/__tests__/support'
import { mountActions } from './caseActionsSupport'

vi.mock('../../../datasource/TemplateForm.vue', () => ({
  default: defineComponent({
    props: { html: { type: String, default: '' } },
    setup: (props) => () => h('div', { 'data-testid': 'template-form' }, props.html),
  }),
}))

let forms: object[] = []
let macros: object[] = []
let offered: object[] = []
let macroRefusal: { status: number; body: unknown } | null = null
let startRefusal: { status: number; body: unknown } | null = null

const plain = { definitionKey: 'plain', definitionName: 'Plain' }
const withForm = {
  definitionKey: 'with-form',
  definitionName: 'With form',
  startFormGuid: 'g',
  startFormId: 61,
  startFormName: 'Request',
}

const routes: StubRoute[] = [
  ['GET', /CaseWorkflowForm\//, () => ({ status: 200, body: forms })],
  ['GET', /CaseWorkflowMacro\//, () => ({ status: 200, body: macros })],
  ['GET', /^\/api\/ProcessOffer\/ForCase\/9041$/, () => ({ status: 200, body: offered })],
  ['GET', /^\/api\/ProcessTask$/, () => ({ status: 200, body: [] })],
  [
    'POST',
    /\/api\/CaseWorkflowDisplayExecution\/Form$/,
    () => ({ status: 200, body: { html: '<input name="to">', visibleFields: ['to'] } }),
  ],
  ['POST', /^\/api\/CaseWorkflowFormEntry$/, () => ({ status: 200, body: { id: 1 } })],
  ['POST', /^\/api\/CaseWorkflowMacroExecution$/, () => macroRefusal ?? { status: 200, body: {} }],
  [
    'POST',
    /\/api\/ProcessInstance\/Start$/,
    () => startRefusal ?? { status: 200, body: { instanceId: 9, alreadyStarted: false } },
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
  forms = [
    { id: 4, name: 'Customer contact' },
    { id: 5, name: 'Escalation' },
  ]
  macros = [
    { id: 7, name: 'Escalate', description: 'Escalates the case.' },
    { id: 8, name: 'Archive' },
  ]
  offered = [plain, withForm]
  macroRefusal = null
  startRefusal = null
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(
  options: {
    url?: string
    permissions?: number[]
    detail?: Record<string, unknown>
    props?: Record<string, unknown>
  } = {},
): Promise<Harness> {
  const mounted = await mountActions(options.props ?? {}, {
    routes,
    url: options.url,
    permissions: options.permissions ?? [1, 82],
    detail: options.detail,
  })

  harness = mounted.harness
  stub = mounted.stub
  router = mounted.router
  await harness.settle()
  await harness.settle()

  return harness
}

const isOpen = (testid: string): boolean => harness!.byTestId(testid)?.hasAttribute('open') ?? false
const control = <T extends HTMLElement>(testid: string): T => harness!.byTestId(testid) as T

async function click(testid: string): Promise<void> {
  control<HTMLButtonElement>(testid).click()
  await settle()
}

async function choose(testid: string, value: string): Promise<void> {
  const select = control<HTMLSelectElement>(testid)

  select.value = value
  select.dispatchEvent(new Event('change', { bubbles: true }))
  await settle()
}

function press(key: string): void {
  handleKeydown(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }))
}

function firstField(dialog: string): Element | null {
  return harness!
    .byTestId(dialog)!
    .querySelector('select, input:not([type=hidden]), textarea, [data-testid=template-form]')
}

const toasts = () =>
  useToastStore(harness!.pinia).items.map((toast) => ({ kind: toast.kind, text: toast.text }))

async function runMacro(id: string): Promise<void> {
  await click('case-decide-tab-macro')
  await choose('case-macro-choice', id)
  await click('case-macro-run')
}

const posts = (suffix: string) =>
  stub!.calls.filter((call) => call.method === 'POST' && call.path.endsWith(suffix))

describe('Start tiles', () => {
  it('draws a tile for each thing on offer with how many are offered', async () => {
    await mount()

    expect(control('case-decide-tab-form').textContent).toContain('2 forms offered')
    expect(control('case-decide-tab-process').textContent).toContain('2 processes offered')
    expect(control('case-decide-tab-macro').textContent).toContain('2 macros offered')
    expect(harness!.byTestId('case-form-choice')).toBeNull()
    expect(harness!.byTestId('case-process-choice')).toBeNull()
    expect(harness!.byTestId('case-macro-choice')).toBeNull()
  })

  it('greys a tile with 0 available when there is nothing to choose and opens nothing', async () => {
    forms = []
    macros = []
    await mount()

    for (const id of ['form', 'macro']) {
      const tile = control<HTMLButtonElement>(`case-decide-tab-${id}`)

      expect(tile.disabled).toBe(true)
      expect(tile.textContent).toContain('0 available')

      tile.click()
      await settle()
    }

    expect(harness!.byTestId('case-forms-dialog')?.hasAttribute('open') ?? false).toBe(false)
    expect(harness!.byTestId('case-macro-dialog')?.hasAttribute('open') ?? false).toBe(false)
    expect(control<HTMLButtonElement>('case-decide-tab-process').disabled).toBe(false)
  })

  it('draws no process tile without permission 82 and does not ask what is offered', async () => {
    await mount({ permissions: [1] })

    expect(harness!.byTestId('case-decide-tab-process')).toBeNull()
    expect(harness!.byTestId('case-decide-tab-form')).not.toBeNull()
    expect(stub!.calls.some((call) => call.path.includes('/api/ProcessOffer'))).toBe(false)
  })

  it('disables the three tiles with the held sentence without permission 18 when someone else holds the case', async () => {
    await mount({ detail: { lockedUser: 'sam' } })

    for (const id of ['form', 'process', 'macro']) {
      const tile = control<HTMLButtonElement>(`case-decide-tab-${id}`)

      expect(tile.disabled).toBe(true)
      expect(tile.textContent).toContain('Held by sam')
    }
  })

  it('asks to take over first and then opens the lightbox that was asked for', async () => {
    await mount({ permissions: [1, 18, 82], detail: { lockedUser: 'sam' } })
    await click('case-decide-tab-macro')

    expect(isOpen('case-takeover-dialog')).toBe(true)
    expect(isOpen('case-macro-dialog')).toBe(false)

    const reason = control<HTMLTextAreaElement>('case-takeover-reason')

    reason.value = 'Taking it on'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await settle()
    await click('case-takeover-confirm')

    expect(isOpen('case-takeover-dialog')).toBe(false)
    expect(isOpen('case-macro-dialog')).toBe(true)
  })
})

describe('Form tile', () => {
  it('opens a lightbox whose first field is the choice and draws nothing until one is chosen', async () => {
    await mount()
    await click('case-decide-tab-form')

    expect(isOpen('case-forms-dialog')).toBe(true)
    expect(firstField('case-forms-dialog')).toBe(harness!.byTestId('case-form-choice'))
    expect(harness!.byTestId('case-form')).toBeNull()
    expect(control<HTMLButtonElement>('case-form-submit').disabled).toBe(true)
    expect(posts('/Form')).toHaveLength(0)
  })

  it('draws the chosen form in the same lightbox and submits it', async () => {
    await mount()
    await click('case-decide-tab-form')
    await choose('case-form-choice', '4')

    expect(harness!.byTestId('template-form')).not.toBeNull()
    expect(posts('/Form')[0]!.body).toMatchObject({ caseId: 9041, caseWorkflowFormId: 4 })

    await click('case-form-submit')

    expect(posts('/api/CaseWorkflowFormEntry')[0]!.body).toMatchObject({
      caseWorkflowFormId: 4,
      caseId: 9041,
    })
    expect(isOpen('case-forms-dialog')).toBe(false)
  })

  it('opens with the form already chosen from its palette command', async () => {
    await mount({ props: { showDecide: false } })

    activeCommands()
      .find((command) => command.id === 'decide.form.5')!
      .run()
    await settle()

    expect(isOpen('case-forms-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-form-choice').value).toBe('5')
    expect(posts('/Form')[0]!.body).toMatchObject({ caseWorkflowFormId: 5 })
  })

  it('opens from the address with the form chosen and strips the parameters', async () => {
    await mount({ url: '/?action=form&ref=4' })

    expect(isOpen('case-forms-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-form-choice').value).toBe('4')
    expect(router!.currentRoute.value.query).toEqual({})
  })

  it('opens from an address with no reference on the choice', async () => {
    await mount({ url: '/?action=form' })

    expect(isOpen('case-forms-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-form-choice').value).toBe('0')
  })

  it('chooses the only form by itself and still shows the choice', async () => {
    forms = [{ id: 4, name: 'Customer contact' }]
    await mount()
    await click('case-decide-tab-form')

    expect(control<HTMLSelectElement>('case-form-choice').value).toBe('4')
  })

  it('keeps the choice when the list is fetched again while it is open', async () => {
    await mount()
    await click('case-decide-tab-form')
    await choose('case-form-choice', '5')
    await harness!.client.invalidateQueries({ queryKey: ['service', 'Case'] })
    await settle()

    expect(isOpen('case-forms-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-form-choice').value).toBe('5')
  })

  it('shows a refusal on the problem line and stays open', async () => {
    routes.unshift([
      'POST',
      /^\/api\/CaseWorkflowFormEntry$/,
      () => ({ status: 409, body: { message: 'The form is withdrawn.' } }),
    ])

    try {
      await mount()
      await click('case-decide-tab-form')
      await choose('case-form-choice', '4')
      await click('case-form-submit')

      expect(harness!.byTestId('case-forms-dialog')!.textContent).toContain(
        'The form is withdrawn.',
      )
      expect(isOpen('case-forms-dialog')).toBe(true)
    } finally {
      routes.shift()
    }
  })
})

describe('Process tile', () => {
  it('opens a lightbox whose first field is the choice', async () => {
    await mount()
    await click('case-decide-tab-process')

    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(firstField('case-process-start-dialog')).toBe(harness!.byTestId('case-process-choice'))
    expect(control<HTMLButtonElement>('case-process-start-button').disabled).toBe(true)
    expect(posts('/Start')).toHaveLength(0)
  })

  it('starts a process with no start form with one choice and one Start, then closes', async () => {
    await mount()
    await click('case-decide-tab-process')
    await choose('case-process-choice', 'plain')

    expect(harness!.byTestId('case-process-ready')).not.toBeNull()

    await click('case-process-start-button')

    expect(posts('/Start')).toHaveLength(1)
    expect(posts('/Start')[0]!.body).toMatchObject({
      definitionKey: 'plain',
      businessKey: '9041',
      entry: null,
    })
    expect(isOpen('case-process-start-dialog')).toBe(false)
  })

  it('draws the start form of a chosen process and starts it with the entry', async () => {
    await mount()
    await click('case-decide-tab-process')
    await choose('case-process-choice', 'with-form')

    expect(harness!.byTestId('template-form')).not.toBeNull()
    expect(harness!.byTestId('case-process-ready')).toBeNull()

    await click('case-process-start-button')

    expect(posts('/Start')[0]!.body).toMatchObject({
      definitionKey: 'with-form',
      entry: { caseWorkflowFormId: 61, caseId: 9041 },
    })
  })

  it('opens from the p key with the pane hidden', async () => {
    await mount({ props: { showDecide: false } })

    press('p')
    await settle()

    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-process-choice').value).toBe('')
  })

  it('opens from the palette command of one process with that process chosen', async () => {
    await mount({ props: { showDecide: false } })

    activeCommands()
      .find((command) => command.id === 'decide.process.plain')!
      .run()
    await settle()

    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-process-choice').value).toBe('plain')
  })

  it('opens from the address, now also for a process that starts without a form', async () => {
    await mount({ url: '/?action=process&ref=plain' })

    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-process-choice').value).toBe('plain')
    expect(posts('/Start')).toHaveLength(0)
    expect(router!.currentRoute.value.query).toEqual({})
  })

  it('opens from an address with no reference on the choice, and ignores an unknown one', async () => {
    await mount({ url: '/?action=process' })

    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-process-choice').value).toBe('')

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=process&ref=nonsense' })

    expect(isOpen('case-process-start-dialog')).toBe(false)
  })

  it('shows a refused start on the problem line, stays open and keeps the choice', async () => {
    startRefusal = { status: 409, body: { message: 'Only these may be started from this status.' } }
    await mount()
    await click('case-decide-tab-process')
    await choose('case-process-choice', 'plain')
    await click('case-process-start-button')

    expect(harness!.byTestId('case-process-start-dialog')!.textContent).toContain(
      'Only these may be started from this status.',
    )
    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-process-choice').value).toBe('plain')
  })

  it('keeps the choice when what is offered is fetched again while it is open', async () => {
    await mount()
    await click('case-decide-tab-process')
    await choose('case-process-choice', 'with-form')
    await harness!.client.invalidateQueries()
    await settle()

    expect(isOpen('case-process-start-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-process-choice').value).toBe('with-form')
  })
})

describe('Macro tile', () => {
  it('opens a lightbox whose first field is the choice and runs nothing yet', async () => {
    await mount()
    await click('case-decide-tab-macro')

    expect(isOpen('case-macro-dialog')).toBe(true)
    expect(firstField('case-macro-dialog')).toBe(harness!.byTestId('case-macro-choice'))
    expect(control<HTMLButtonElement>('case-macro-run').disabled).toBe(true)
    expect(posts('/CaseWorkflowMacroExecution')).toHaveLength(0)
  })

  it('shows the description of the chosen macro, runs it with one Run and closes', async () => {
    await mount()
    await click('case-decide-tab-macro')
    await choose('case-macro-choice', '7')

    expect(harness!.byTestId('case-macro-description')!.textContent).toContain(
      'Escalates the case.',
    )

    await click('case-macro-run')

    expect(posts('/CaseWorkflowMacroExecution')[0]!.body).toEqual({
      caseId: 9041,
      caseWorkflowMacroId: 7,
    })
    expect(isOpen('case-macro-dialog')).toBe(false)
  })

  it('opens from the palette command of one macro with that macro chosen', async () => {
    await mount({ props: { showDecide: false } })

    activeCommands()
      .find((command) => command.id === 'decide.macro.8')!
      .run()
    await settle()

    expect(isOpen('case-macro-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-macro-choice').value).toBe('8')
  })

  it('shows a refusal on the problem line and stays open', async () => {
    macroRefusal = { status: 409, body: { message: 'The macro is withdrawn.' } }
    await mount()
    await click('case-decide-tab-macro')
    await choose('case-macro-choice', '7')
    await click('case-macro-run')

    expect(harness!.byTestId('case-macro-dialog')!.textContent).toContain('The macro is withdrawn.')
    expect(isOpen('case-macro-dialog')).toBe(true)
    expect(control<HTMLSelectElement>('case-macro-choice').value).toBe('7')
  })

  it('toasts the standard notice when the macro has no success message', async () => {
    await mount()
    await runMacro('7')

    expect(toasts()).toEqual([{ kind: 'success', text: 'Macro ran' }])
  })

  it('toasts the success message of the macro in place of the standard notice', async () => {
    macros = [{ id: 7, name: 'Escalate', successMessage: 'The branch has been told.' }]
    await mount()
    await runMacro('7')

    expect(toasts()).toEqual([{ kind: 'success', text: 'The branch has been told.' }])
    expect(isOpen('case-macro-dialog')).toBe(false)
  })

  it('treats a blank message as none', async () => {
    macros = [{ id: 7, name: 'Escalate', successMessage: '   ', failureMessage: '' }]
    await mount()
    await runMacro('7')

    expect(toasts()).toEqual([{ kind: 'success', text: 'Macro ran' }])
  })

  it('toasts the standard refusal when the macro has no failure message', async () => {
    macroRefusal = { status: 409, body: { message: 'The macro is withdrawn.' } }
    await mount()
    await runMacro('7')

    expect(toasts()).toEqual([{ kind: 'error', text: 'The macro is withdrawn.' }])
  })

  it('toasts the failure message of the macro when the run fails and keeps the refusal on the problem line', async () => {
    macros = [
      {
        id: 7,
        name: 'Escalate',
        successMessage: 'The branch has been told.',
        failureMessage: 'The branch could not be told.',
      },
    ]
    macroRefusal = { status: 409, body: { message: 'The macro is withdrawn.' } }
    await mount()
    await runMacro('7')

    expect(toasts()).toEqual([{ kind: 'error', text: 'The branch could not be told.' }])
    expect(harness!.byTestId('case-macro-dialog')!.textContent).toContain('The macro is withdrawn.')
    expect(isOpen('case-macro-dialog')).toBe(true)
  })

  it('keeps the choice when the list is fetched again while it is open', async () => {
    await mount()
    await click('case-decide-tab-macro')
    await choose('case-macro-choice', '8')
    await harness!.client.invalidateQueries({ queryKey: ['service', 'Case'] })
    await settle()

    expect(control<HTMLSelectElement>('case-macro-choice').value).toBe('8')
  })
})
