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
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h, type Component } from 'vue'
import CanvasSection from '../../../components/CanvasSection.vue'
import ChecklistHistoryList from '../../checklist/ChecklistHistoryList.vue'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  view,
  type Harness,
  type StubRoute,
} from '../../checklist/__tests__/support'
import { itemState, slaState } from '../../checklist/types'
import CaseActionLauncher from '../CaseActionLauncher.vue'
import CaseAssessment from '../CaseAssessment.vue'
import CaseHistorySection from '../CaseHistorySection.vue'
import CaseNotesSection from '../CaseNotesSection.vue'
import CaseProcesses from '../CaseProcesses.vue'
import CaseResearchSection from '../CaseResearchSection.vue'
import type { CaseDetail } from '../types'
import CanvasPlacementsHarness from './CanvasPlacementsHarness.vue'
import { record } from './caseActionsSupport'

vi.mock('../../../datasource/TemplateForm.vue', () => ({
  default: defineComponent({
    props: { html: { type: String, default: '' } },
    setup: (props) => () => h('div', { 'data-testid': 'template-form' }, props.html),
  }),
}))

const task = {
  taskId: 'a',
  name: 'Ask for the information',
  created: null,
  instanceId: 5,
  definitionKey: 'review',
  businessKey: '9041',
  caseId: 9041,
  caseKey: 'AccountId',
  caseKeyValue: 'A-1',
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

const instance = {
  instanceId: 5,
  definitionKey: 'review',
  definitionName: 'Review',
  state: 'ACTIVE',
  businessKey: '9041',
  createdDate: '2026-11-01T09:00:00Z',
}

let permissions: number[] = []
let lockedUser: string | null = null
let tasks: object[] = []
let items = [{ stateId: itemState.shown, slaStateId: slaState.none, id: 1 }]

const routes = (): StubRoute[] => [
  [
    'GET',
    /^\/api\/Me$/,
    () => ({
      status: 200,
      body: { userName: 'alex', permissions, landlord: false },
    }),
  ],
  [
    'GET',
    /^\/api\/CaseChecklist\/9041$/,
    () => ({
      status: 200,
      body: view(items as never),
    }),
  ],
  [
    'GET',
    /^\/api\/CaseAnalystAssessment\/ByCaseId\/9041$/,
    () => ({ status: 200, body: { current: null, history: [] } }),
  ],
  [
    'GET',
    /CaseWorkflowForm\//,
    () => ({ status: 200, body: [{ id: 4, name: 'Customer contact' }] }),
  ],
  ['GET', /CaseWorkflowMacro\//, () => ({ status: 200, body: [] })],
  ['GET', /^\/api\/ProcessOffer\/ForCase\/9041$/, () => ({ status: 200, body: [] })],
  ['GET', /^\/api\/ProcessTask$/, () => ({ status: 200, body: tasks })],
  ['GET', /^\/api\/ProcessInstance\/ByBusinessKey/, () => ({ status: 200, body: [instance] })],
  ['GET', /\/api\/ProcessInstance/, () => ({ status: 200, body: [instance] })],
  ['GET', /\/api\/ProcessDecision/, () => ({ status: 200, body: [] })],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  permissions = []
  lockedUser = null
  tasks = []
  items = [{ stateId: itemState.shown, slaStateId: slaState.none, id: 1 }]
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

const FormsBlock = defineComponent({
  setup: () => () =>
    h(
      CanvasSection,
      { id: 'forms', title: 'Forms', help: 'Help' },
      {
        actions: () => h(CaseActionLauncher, { action: 'form', density: 'button', place: 'forms' }),
        default: () => h('p', 'body'),
      },
    ),
})

async function mount(
  target: Component,
  targetProps: Record<string, unknown> = {},
): Promise<Harness> {
  stub = stubApi(routes())

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { template: '<div></div>' } }],
  })

  await router.push('/')
  await router.isReady()

  harness = await mountWith(
    CanvasPlacementsHarness,
    {
      detail: {
        ...record,
        caseKey: 'AccountId',
        caseKeyValue: 'A-1',
        locked: lockedUser !== null,
        lockedUser,
      } as unknown as CaseDetail,
      row: null,
      userName: 'alex',
      target,
      targetProps,
    },
    [],
    [router],
  )
  await harness.settle()
  await harness.settle()

  return harness
}

function launcher(id: string, place: string): HTMLButtonElement | null {
  return harness!.byTestId(`case-launch-${id}-${place}`) as HTMLButtonElement | null
}

function isOpen(testid: string): boolean {
  return harness!.byTestId(testid)?.hasAttribute('open') ?? false
}

describe('canvas launchers', () => {
  it('puts the Note launcher at the end of the notes header and opens the lightbox', async () => {
    await mount(CaseNotesSection, {
      caseId: 9041,
      closed: false,
      narrativeEnabled: false,
      notes: [],
      loading: false,
      failed: false,
    })

    const button = launcher('note', 'notes')!

    expect(button).not.toBeNull()
    expect(harness!.byTestId('case-notes')!.contains(button)).toBe(true)

    button.click()
    await harness!.settle()

    expect(isOpen('case-note-dialog')).toBe(true)
  })

  it('puts the Research launcher in the research header and opens the lightbox', async () => {
    await mount(CaseResearchSection, { research: [], loading: false, failed: false })

    launcher('research', 'research')!.click()
    await harness!.settle()

    expect(isOpen('case-research-dialog')).toBe(true)
  })

  it('opens the same Note lightbox as the pane tile, as the single open state', async () => {
    await mount(CaseNotesSection, {
      caseId: 9041,
      closed: false,
      narrativeEnabled: false,
      notes: [],
      loading: false,
      failed: false,
    })

    launcher('note', 'notes')!.click()
    await harness!.settle()
    launcher('note', 'notes')!.click()
    await harness!.settle()

    expect(document.querySelectorAll('[data-testid="case-note-dialog"]')).toHaveLength(1)
  })

  it('puts the Assessment launcher in the assessment header', async () => {
    await mount(CaseAssessment, { caseId: 9041 })

    const button = launcher('assessment', 'assessment')!

    expect(harness!.byTestId('case-assessment')!.contains(button)).toBe(true)

    button.click()
    await harness!.settle()

    expect(isOpen('case-assessment-dialog')).toBe(true)
  })

  it('puts the Status launcher at the end of the status history header', async () => {
    await mount(CaseHistorySection, {
      cases: [],
      events: [],
      statusNames: {},
      loading: false,
      failed: false,
    })

    const button = launcher('status', 'history')!

    expect(harness!.byTestId('case-history-events')!.contains(button)).toBe(true)

    button.click()
    await harness!.settle()

    expect(isOpen('case-status-dialog')).toBe(true)
  })

  it('disables the Status launcher with the reason when the case is held by another', async () => {
    lockedUser = 'sam'

    await mount(CaseHistorySection, {
      cases: [],
      events: [],
      statusNames: {},
      loading: false,
      failed: false,
    })

    const button = launcher('status', 'history')!

    expect(button.disabled).toBe(true)
    expect(button.parentElement!.getAttribute('data-tip')).toContain('sam')

    button.click()
    await harness!.settle()

    expect(isOpen('case-status-dialog')).toBe(false)
  })

  it('puts the Checklist launcher in the checklist history header', async () => {
    await mount(ChecklistHistoryList, { entries: [], loading: false, failed: false })

    const button = launcher('checklist', 'history')!

    expect(harness!.byTestId('checklist-history')!.contains(button)).toBe(true)

    button.click()
    await harness!.settle()

    expect(isOpen('checklist-dialog')).toBe(true)
  })

  it('greys the Checklist launcher with the reason when the case has no checklist', async () => {
    items = []

    await mount(ChecklistHistoryList, { entries: [], loading: false, failed: false })

    const button = launcher('checklist', 'history')!

    expect(button.disabled).toBe(true)
    expect(button.parentElement!.getAttribute('data-tip')).toBe('This status has no checklist.')

    button.click()
    await harness!.settle()

    expect(isOpen('checklist-dialog')).toBe(false)
  })

  it('puts the Form launcher in the forms block header beside the help button', async () => {
    await mount(FormsBlock)

    const button = launcher('form', 'forms')!

    expect(button).not.toBeNull()
    expect(harness!.byTestId('canvas-forms')!.contains(button)).toBe(true)

    button.click()
    await harness!.settle()

    expect(isOpen('case-forms-dialog')).toBe(true)
  })

  it('puts the step launcher in the next step block when a step waits', async () => {
    permissions = [83]
    tasks = [task]

    await mount(CaseProcesses, { caseId: 9041 })

    const button = launcher('step', 'step')

    expect(button).not.toBeNull()
    expect(harness!.byTestId('case-process-next')!.contains(button)).toBe(true)
  })

  it('hides the step launcher when no step waits for the viewer', async () => {
    permissions = [83]

    await mount(CaseProcesses, { caseId: 9041 })

    expect(launcher('step', 'step')).toBeNull()
  })

  it('draws nothing and does not fail when the canvas block is outside the Case page', async () => {
    const bare = mountWith(CaseHistorySection, {
      cases: [],
      events: [],
      statusNames: {},
      loading: false,
      failed: false,
    })
    harness = await bare
    stub = undefined

    expect(harness.byTestId('case-launch-status-history')).toBeNull()
  })
})
