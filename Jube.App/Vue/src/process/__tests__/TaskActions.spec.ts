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
import TaskActions from '../TaskActions.vue'
import type { ProcessTask } from '../taskApi'

vi.mock('../../datasource/TemplateForm.vue', () => ({
  default: defineComponent({
    props: { html: { type: String, default: '' }, errors: { type: Object, default: () => ({}) } },
    setup: (props) => () =>
      h(
        'div',
        { 'data-testid': 'template-form', 'data-errors': JSON.stringify(props.errors) },
        props.html,
      ),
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

const plain: ProcessTask = {
  taskId: 't1',
  name: 'Acknowledge',
  created: null,
  instanceId: 3,
  definitionKey: 'review',
  businessKey: '42',
  caseId: 42,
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

const complete: StubRoute = [
  'POST',
  /\/api\/ProcessTask\/t1\/Complete$/,
  () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
]

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('TaskActions', () => {
  it('completes a plain task with no submission, outcome or reason and says it is done', async () => {
    api = stubApi([complete])
    harness = await mountWith(TaskActions, { task: plain }, ['done'])
    await click('task-complete')

    expect(api.calls.find((c) => c.path.endsWith('/Complete'))?.body).toEqual({
      entry: null,
      outcome: null,
      reason: null,
    })
    expect(harness.mounted.emitted.done).toHaveLength(1)
  })

  it('invalidates the task, instance and case queries after completing', async () => {
    api = stubApi([complete])
    harness = await mountWith(TaskActions, { task: plain })

    const invalidate = vi.spyOn(harness.client, 'invalidateQueries')

    await click('task-complete')

    const keys = invalidate.mock.calls.map((c) =>
      JSON.stringify((c[0] as { queryKey: unknown }).queryKey),
    )

    expect(keys).toContain(JSON.stringify(['service', 'ProcessTask']))
    expect(keys).toContain(JSON.stringify(['service', 'ProcessInstance']))
    expect(keys).toContain(JSON.stringify(['service', 'Case']))
  })

  it('offers approve and reject, sends the trimmed reason and offers cancel only when asked to', async () => {
    api = stubApi([complete])
    harness = await mountWith(TaskActions, {
      task: { ...plain, offersOutcome: true, subject: 'A change' },
    })

    expect(harness.byTestId('task-complete')).toBeNull()
    expect(harness.root.textContent).not.toContain('Cancel')

    const reason = harness.byTestId('task-reason') as HTMLInputElement

    reason.value = '  Looks fine  '
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    await click('task-approve')

    expect(api.calls.find((c) => c.path.endsWith('/Complete'))?.body).toEqual({
      entry: null,
      outcome: 'approve',
      reason: 'Looks fine',
    })
  })

  it('emits cancel from the cancel button when cancellable', async () => {
    api = stubApi([])
    harness = await mountWith(TaskActions, { task: plain, cancellable: true }, ['cancel'])

    const cancel = Array.from(harness.root.querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === 'Cancel',
    )

    cancel?.click()
    await harness.settle()

    expect(harness.mounted.emitted.cancel).toHaveLength(1)
  })

  it('disables completion of a task held by someone else', async () => {
    api = stubApi([])
    harness = await mountWith(TaskActions, { task: { ...plain, assignee: 'sam' } })

    expect((harness.byTestId('task-complete') as HTMLButtonElement).disabled).toBe(true)
  })

  it('keeps the form and shows the validators field errors when the case form is refused', async () => {
    api = stubApi([
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '<input/>', visibleFields: [], fields: [] } }),
      ],
      [
        'POST',
        /\/api\/ProcessTask\/t1\/Complete$/,
        () => ({ status: 400, body: { errors: { 'Payload.note': ['A note is required.'] } } }),
      ],
    ])
    harness = await mountWith(
      TaskActions,
      { task: { ...plain, caseWorkflowFormId: 9, formName: 'Review form' } },
      ['done'],
    )
    await click('task-submit')

    expect(harness.mounted.emitted.done).toBeUndefined()
    expect(harness.byTestId('template-form')?.getAttribute('data-errors')).toContain(
      'A note is required.',
    )
  })

  describe('task choices', () => {
    const three = [
      { key: 'cleared', label: 'Cleared', needsReason: false },
      { key: 'escalate', label: 'Escalate', needsReason: true },
      { key: 'defer', label: 'Defer', needsReason: false },
    ]

    const four = [...three, { key: 'other', label: 'Something else', needsReason: false }]

    async function choose(testId: string): Promise<void> {
      const radio = harness!.byTestId(testId) as HTMLInputElement

      radio.checked = true
      radio.dispatchEvent(new Event('change', { bubbles: true }))
      await harness!.settle()
    }

    async function type(testId: string, text: string): Promise<void> {
      const input = harness!.byTestId(testId) as HTMLInputElement

      input.value = text
      input.dispatchEvent(new Event('input', { bubbles: true }))
      await harness!.settle()
    }

    it('shows radios for three outcomes or fewer and one Done button disabled until a choice is made', async () => {
      api = stubApi([complete])
      harness = await mountWith(TaskActions, {
        task: { ...plain, offersOutcome: true, outcomes: three },
      })

      expect(harness.byTestId('task-outcome-radios')).not.toBeNull()
      expect(harness.byTestId('task-outcome-select')).toBeNull()
      expect(harness.byTestId('task-approve')).toBeNull()
      expect(harness.byTestId('task-complete')).toBeNull()
      expect(harness.root.textContent).toContain('Cleared')

      const done = harness.byTestId('task-done') as HTMLButtonElement

      expect(done.disabled).toBe(true)
      expect(done.textContent?.trim()).toBe('Done')

      await choose('task-outcome-cleared')

      expect(done.disabled).toBe(false)

      await click('task-done')

      expect(api.calls.find((c) => c.path.endsWith('/Complete'))?.body).toEqual({
        entry: null,
        outcome: 'cleared',
        reason: null,
      })
    })

    it('shows a labelled select for more than three outcomes', async () => {
      api = stubApi([complete])
      harness = await mountWith(TaskActions, {
        task: { ...plain, offersOutcome: true, outcomes: four },
      })

      const select = harness.byTestId('task-outcome-select') as HTMLSelectElement

      expect(harness.byTestId('task-outcome-radios')).toBeNull()
      expect(Array.from(select.options).map((o) => o.value)).toEqual([
        '',
        'cleared',
        'escalate',
        'defer',
        'other',
      ])
      expect(harness.root.querySelector('label[for="task-outcome-select"]')?.textContent).toContain(
        'Outcome',
      )

      select.value = 'other'
      select.dispatchEvent(new Event('change', { bubbles: true }))
      await harness.settle()
      await click('task-done')

      expect(api.calls.find((c) => c.path.endsWith('/Complete'))?.body).toMatchObject({
        outcome: 'other',
      })
    })

    it('requires a reason for an outcome that needs one and sends it trimmed', async () => {
      api = stubApi([complete])
      harness = await mountWith(TaskActions, {
        task: { ...plain, offersOutcome: true, outcomes: three },
      })
      await choose('task-outcome-escalate')

      const done = harness.byTestId('task-done') as HTMLButtonElement

      expect(done.disabled).toBe(true)
      expect((harness.byTestId('task-outcome-reason') as HTMLInputElement).required).toBe(true)

      await type('task-outcome-reason', '  Needs a second pair of eyes  ')

      expect(done.disabled).toBe(false)

      await click('task-done')

      expect(api.calls.find((c) => c.path.endsWith('/Complete'))?.body).toEqual({
        entry: null,
        outcome: 'escalate',
        reason: 'Needs a second pair of eyes',
      })
    })

    it('does not require a reason for an outcome that does not need one', async () => {
      api = stubApi([])
      harness = await mountWith(TaskActions, { task: { ...plain, outcomes: three } })
      await choose('task-outcome-defer')

      expect((harness.byTestId('task-outcome-reason') as HTMLInputElement).required).toBe(false)
      expect((harness.byTestId('task-done') as HTMLButtonElement).disabled).toBe(false)
    })

    it('keeps the approve and reject buttons when there are no outcomes', async () => {
      api = stubApi([])
      harness = await mountWith(TaskActions, {
        task: { ...plain, offersOutcome: true, subject: 'A change', outcomes: [] },
      })

      expect(harness.byTestId('task-approve')).not.toBeNull()
      expect(harness.byTestId('task-outcomes')).toBeNull()
    })
  })
})
