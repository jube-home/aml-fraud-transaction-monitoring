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
import { ref } from 'vue'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../../cases/checklist/__tests__/support'
import TryItPanel from '../TryItPanel.vue'
import type { TryItTarget } from '../tryItApi'

vi.mock('../tryIt.css', () => ({}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const addMarker = vi.fn()
const removeMarker = vi.fn()
const focus = vi.fn(() => true)
const exportXml = vi.fn(async () => '<bpmn:definitions id="draft"/>')

const modeler = {
  get: (name: string) => {
    switch (name) {
      case 'canvas':
        return { addMarker, removeMarker }
      case 'elementRegistry':
        return { get: (id: string) => ({ id, businessObject: {} }) }
      default:
        return { add: vi.fn(), remove: vi.fn() }
    }
  },
}

const elements = [
  { id: 'review', businessObject: { $type: 'bpmn:UserTask', name: 'Review the alert' } },
  { id: 'route', businessObject: { $type: 'bpmn:ExclusiveGateway' } },
]

const handle = {
  modeler: ref(modeler),
  elements: ref(elements),
  revision: ref(0),
  exportXml,
  focus,
  exists: (id: string) => id === 'review',
} as never

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  target = { versionId: 9, dirty: false, blocked: null, save }
  vi.clearAllMocks()
})

const walked = {
  ran: true,
  findings: [],
  completed: true,
  outcome: 'Approved',
  outcomeElementId: 'ok',
  problem: null,
  steps: [
    {
      sequence: 1,
      elementId: 'start',
      name: 'Start',
      kind: 'startEvent',
      sentence: 'The process starts at Start.',
      flowId: null,
    },
    {
      sequence: 2,
      elementId: 'review',
      name: 'Review the alert',
      kind: 'userTask',
      sentence: 'Review the alert asks a person to choose.',
      flowId: null,
    },
  ],
  flowsTaken: ['f1'],
  variables: [{ name: 'review_outcome', value: 'approve' }],
  decisions: [
    {
      elementId: 'review',
      name: 'Review the alert',
      kindId: 1,
      used: 'approve',
      options: [
        { key: 'approve', label: 'Approve' },
        { key: 'reject', label: 'Reject' },
      ],
    },
  ],
  simulated: [
    {
      elementId: 'note',
      name: 'Write a note',
      kindId: 1,
      target: 'CaseNoteInsert',
      accessId: 2,
      arguments: [{ name: 'caseId', value: '42' }],
      result: '{}',
    },
  ],
  unreached: [{ elementId: 'no', name: 'Rejected' }],
}

const backtested = {
  ran: true,
  findings: [],
  sampled: 10,
  completed: 8,
  stopped: 2,
  outcomes: [{ elementId: 'ok', name: 'Approved', count: 8 }],
  branches: [
    { flowId: 'toNo', name: 'Rejected', fromElementId: 'route', fromName: 'Route', count: 2 },
    { flowId: 'toOk', name: 'Approved', fromElementId: 'route', fromName: 'Route', count: 8 },
  ],
  neverReached: [{ elementId: 'never', name: 'Never step' }],
  stoppedCases: [
    {
      caseId: 17,
      caseKeyValue: 'k',
      elementId: 'route',
      code: 'ConditionNotEvaluated',
      message: 'No answer for x',
    },
  ],
}

const scopes = [
  {
    guid: 'w1',
    name: 'Alerts',
    statuses: [
      { guid: 's1', name: 'Open' },
      { guid: 's2', name: 'Closed' },
    ],
  },
  { guid: 'w2', name: 'Fraud', statuses: [{ guid: 's3', name: 'Review' }] },
]

const save = vi.fn()
let target: TryItTarget = { versionId: 9, dirty: false, blocked: null, save }

async function mount(extra: StubRoute[] = []): Promise<void> {
  api = stubApi([
    ...extra,
    ['POST', /^\/api\/ProcessDryRun\/Version\/\d+$/, () => ({ status: 200, body: walked })],
    ['POST', /^\/api\/ProcessBacktest\/Version\/\d+$/, () => ({ status: 200, body: backtested })],
    ['GET', /^\/api\/ProcessBacktest\/Scopes$/, () => ({ status: 200, body: scopes })],
  ])
  harness = await mountWith(TryItPanel, { handle, target }, ['close'])
}

async function set(testId: string, value: string): Promise<void> {
  const field = harness!.byTestId(testId) as
    HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement

  expect(field, testId).not.toBeNull()
  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
  field.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId)

  expect(element, testId).not.toBeNull()
  ;(element as HTMLElement).click()
  await harness!.settle()
}

function posts(path: string): { body: Record<string, unknown> }[] {
  return api!.calls.filter((call) => call.method === 'POST' && call.path === path) as never
}

describe('TryItPanel dry run', () => {
  it('runs the saved version by its id with the start variables and sends no document', async () => {
    await mount()
    await click('try-dry-variables-add')
    await set('try-dry-variables-name-0', 'priority')
    await set('try-dry-variables-value-0', '4')
    await click('try-dry-run')

    expect(save).not.toHaveBeenCalled()
    expect(posts('/api/ProcessDryRun/Version/9')[0]!.body).toEqual({
      variables: [{ name: 'priority', value: '4' }],
      choices: [],
      results: [],
      failingSteps: [],
    })
    expect(harness!.byTestId('try-dry-outcome')?.textContent).toContain(
      'The process ends at: Approved',
    )
    expect(harness!.byTestId('try-step-2')?.textContent).toContain('asks a person to choose')
    expect(harness!.byTestId('try-dry-unreached')?.textContent).toContain('Rejected')
    expect(harness!.byTestId('try-dry-variables-end')?.textContent).toContain('review_outcome')
    expect(addMarker).toHaveBeenCalledWith('review', 'jube-try-visited')
    expect(addMarker).toHaveBeenCalledWith('f1', 'jube-try-flow')
  })

  it('asks the choice at a person step and runs again with it', async () => {
    await mount()
    await click('try-dry-run')

    const select = harness!.byTestId('try-decision-review') as HTMLSelectElement

    expect([...select.options].map((option) => option.value)).toEqual(['approve', 'reject'])

    await set('try-decision-review', 'reject')

    const last = posts('/api/ProcessDryRun/Version/9').at(-1)!.body

    expect(posts('/api/ProcessDryRun/Version/9')).toHaveLength(2)
    expect(last.choices).toEqual([{ name: 'review', value: 'reject' }])
  })

  it('shows a step that would act with its inputs, takes its simulated result and can make it fail', async () => {
    await mount()
    await click('try-dry-run')

    expect(harness!.byTestId('try-simulated-note')?.textContent).toContain('CaseNoteInsert')
    expect(harness!.byTestId('try-simulated-note')?.textContent).toContain('Changes data')
    expect(harness!.byTestId('try-simulated-note')?.textContent).toContain('caseId')
    expect((harness!.byTestId('try-result-note') as HTMLTextAreaElement).value).toBe('{}')

    await set('try-result-note', '{"id":9}')
    await click('try-fail-note')

    const last = posts('/api/ProcessDryRun/Version/9').at(-1)!.body

    expect(last.results).toEqual([{ name: 'note', value: '{"id":9}' }])
    expect(last.failingSteps).toEqual(['note'])
  })

  it('selects the element when a step is clicked', async () => {
    await mount()
    await click('try-dry-run')
    await click('try-step-2')

    expect(focus).toHaveBeenCalledWith('review')
  })

  it('shows where the walk stopped, marks it and offers to show it', async () => {
    await mount([
      [
        'POST',
        /^\/api\/ProcessDryRun\/Version\/9$/,
        () => ({
          status: 200,
          body: {
            ...walked,
            completed: false,
            outcome: null,
            problem: {
              elementId: 'review',
              code: 'ConditionNotEvaluated',
              message: 'No answer for x',
            },
          },
        }),
      ],
    ])
    await click('try-dry-run')

    expect(harness!.byTestId('try-dry-problem')?.textContent).toContain(
      'The walk stopped: No answer for x',
    )
    expect(addMarker).toHaveBeenCalledWith('review', 'jube-try-problem')

    await click('try-dry-problem-show')

    expect(focus).toHaveBeenCalledWith('review')
  })

  it('shows the checker findings instead of a walk when the diagram is refused, with a way to select the element', async () => {
    await mount([
      [
        'POST',
        /^\/api\/ProcessDryRun\/Version\/9$/,
        () => ({
          status: 200,
          body: {
            ...walked,
            ran: false,
            steps: [],
            decisions: [],
            simulated: [],
            unreached: [],
            findings: [
              {
                code: 'ToolNotAllowed',
                message: "The step 'review' names a tool that is not allowed.",
                line: null,
                column: null,
              },
            ],
          },
        }),
      ],
    ])
    await click('try-dry-run')

    expect(harness!.byTestId('try-dry-refused')?.textContent).toContain('ToolNotAllowed')
    expect(harness!.byTestId('try-dry-path')).toBeNull()

    ;(harness!.root.querySelector('[data-testid^="try-finding-"]') as HTMLElement).click()

    expect(focus).toHaveBeenCalledWith('review')
    expect(removeMarker).not.toHaveBeenCalled()
  })

  it('saves unsaved changes first and runs the version the save returns', async () => {
    target = { versionId: 9, dirty: true, blocked: null, save }
    save.mockResolvedValueOnce({ versionId: 12, findings: [] })
    await mount()

    expect(harness!.byTestId('try-dry-run')!.textContent).toContain('Save draft and run')

    await click('try-dry-run')

    expect(save).toHaveBeenCalledTimes(1)
    expect(posts('/api/ProcessDryRun/Version/12')).toHaveLength(1)
    expect(posts('/api/ProcessDryRun/Version/9')).toHaveLength(0)
  })

  it('shows the findings of a refused save and does not run', async () => {
    target = { versionId: null, dirty: true, blocked: null, save }
    save.mockResolvedValueOnce({
      versionId: null,
      findings: [{ code: 'ElementNotAllowed', message: 'Not allowed', elementId: null }],
    })
    await mount()
    await click('try-dry-run')

    expect(harness!.byTestId('try-dry-refused')!.textContent).toContain('ElementNotAllowed')
    expect(api!.calls.filter((call) => call.method === 'POST')).toHaveLength(0)
  })

  it('cannot save and run while the process cannot be saved, and says why', async () => {
    target = { versionId: null, dirty: true, blocked: 'Name it first.', save }
    await mount()

    const button = harness!.byTestId('try-dry-run') as HTMLButtonElement

    expect(button.disabled).toBe(true)
    expect(button.title).toBe('Name it first.')
  })
})

describe('TryItPanel backtest', () => {
  it('lists the workflows the person may open and narrows the statuses to the chosen one', async () => {
    await mount()
    await click('try-mode-back')

    const status = harness!.byTestId('try-back-status') as HTMLSelectElement

    expect(status.disabled).toBe(true)

    await set('try-back-workflow', 'w1')

    expect(
      [...(harness!.byTestId('try-back-status') as HTMLSelectElement).options].map((o) =>
        o.textContent?.trim(),
      ),
    ).toEqual(['Any status', 'Open', 'Closed'])
  })

  it('sends the filter, sample size, dates, variables and weights and shows the aggregate', async () => {
    await mount()
    await click('try-mode-back')
    await set('try-back-workflow', 'w1')
    await set('try-back-status', 's2')
    await set('try-back-sample', '50')
    await set('try-back-from', '2026-01-02')
    await set('try-back-to', '2026-02-03')
    await click('try-back-variables-add')
    await set('try-back-variables-name-0', 'to')
    await set('try-back-variables-value-0', 'a@b.c')
    await click('try-back-weight-add')
    await set('try-back-weight-key-0', 'reject')
    await set('try-back-weight-value-0', '2')
    await click('try-back-run')

    expect(posts('/api/ProcessBacktest/Version/9')[0]!.body).toEqual({
      caseWorkflowGuid: 'w1',
      caseWorkflowStatusGuid: 's2',
      sampleSize: 50,
      from: '2026-01-02T00:00:00.000Z',
      to: '2026-02-03T23:59:59.000Z',
      variables: [{ name: 'to', value: 'a@b.c' }],
      weights: [{ elementId: 'review', key: 'reject', weight: 2 }],
    })
    expect(harness!.byTestId('try-back-summary')?.textContent).toContain(
      '10 cases sampled: 8 reached an end, 2 stopped.',
    )
    expect(harness!.byTestId('try-back-outcomes')?.textContent).toContain('80%')
    expect(harness!.byTestId('try-branch-toNo')?.textContent).toContain('20%')
    expect(harness!.byTestId('try-branch-toOk')?.textContent).toContain('80%')
    expect(harness!.byTestId('try-back-never')?.textContent).toContain('Never step')
    expect(addMarker).toHaveBeenCalledWith('toOk', 'jube-try-freq-4')
    expect(addMarker).toHaveBeenCalledWith('toNo', 'jube-try-freq-1')
  })

  it('lists the stopped cases with the reason and selects the step they stopped at', async () => {
    await mount()
    await click('try-mode-back')
    await click('try-back-run')

    expect(harness!.byTestId('try-stopped-17')?.textContent).toContain('Case 17: No answer for x')

    await click('try-stopped-17')

    expect(focus).toHaveBeenCalledWith('route')
  })

  it('will not run a sample outside 1 to 500', async () => {
    await mount()
    await click('try-mode-back')
    await set('try-back-sample', '501')

    expect((harness!.byTestId('try-back-run') as HTMLButtonElement).disabled).toBe(true)

    await set('try-back-sample', '0')

    expect((harness!.byTestId('try-back-run') as HTMLButtonElement).disabled).toBe(true)
  })

  it('says so when no case matched', async () => {
    await mount([
      [
        'POST',
        /^\/api\/ProcessBacktest\/Version\/9$/,
        () => ({
          status: 200,
          body: {
            ...backtested,
            sampled: 0,
            completed: 0,
            stopped: 0,
            outcomes: [],
            branches: [],
            neverReached: [],
            stoppedCases: [],
          },
        }),
      ],
    ])
    await click('try-mode-back')
    await click('try-back-run')

    expect(harness!.byTestId('try-back-none')).not.toBeNull()
    expect(harness!.byTestId('try-back-summary')).toBeNull()
  })

  it('shows the checker findings when the draft is refused', async () => {
    await mount([
      [
        'POST',
        /^\/api\/ProcessBacktest\/Version\/9$/,
        () => ({
          status: 200,
          body: {
            ...backtested,
            ran: false,
            findings: [{ code: 'Malformed', message: 'bad', line: null, column: null }],
          },
        }),
      ],
    ])
    await click('try-mode-back')
    await click('try-back-run')

    expect(harness!.byTestId('try-back-refused')?.textContent).toContain('Malformed')
  })

  it('says the workflows could not be loaded', async () => {
    await mount([['GET', /^\/api\/ProcessBacktest\/Scopes$/, () => ({ status: 500 })]])
    await click('try-mode-back')
    await harness!.settle()

    expect(harness!.byTestId('try-back-scopes-failed')).not.toBeNull()
  })
})

describe('TryItPanel lifecycle', () => {
  it('clears the canvas markers when the mode is switched and when it is closed', async () => {
    await mount()
    await click('try-dry-run')

    removeMarker.mockClear()

    await click('try-mode-back')

    expect(removeMarker).toHaveBeenCalled()

    await click('try-mode-dry')
    await click('try-dry-run')
    removeMarker.mockClear()

    await click('try-close')

    expect(removeMarker).toHaveBeenCalled()
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })
})
