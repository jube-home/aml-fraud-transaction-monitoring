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
import WorkflowProcesses from '../WorkflowProcesses.vue'
import { hiddenProcessChildren, recordProcessHost } from '../recordProcessHost'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-workflow-processes-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const guid = 'b4444444-4444-4444-4444-444444444444'

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

async function mount(): Promise<Harness> {
  me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })

  const routes = [
    [
      'GET',
      /^\/api\/ProcessHook\/ByScopeId\/7$/,
      () => ({
        status: 200,
        body: [
          {
            id: 1,
            name: 'a',
            eventKind: 1,
            mode: 1,
            definitionKey: 'decision-review',
            definitionName: 'Decision review',
            managedByBinding: false,
            enabled: true,
          },
          {
            id: 2,
            name: 'b',
            eventKind: 1,
            mode: 1,
            definitionKey: 'managed-one',
            managedByBinding: true,
            enabled: true,
          },
        ],
      }),
    ],
    [
      'GET',
      /^\/api\/ProcessHook\/Events$/,
      () => ({ status: 200, body: [{ kind: 1, name: 'a case is created', variables: [] }] }),
    ],
    [
      'GET',
      new RegExp(`^/api/ProcessBinding/ByEntityGuid/${guid}$`),
      () => ({
        status: 200,
        body: [
          {
            id: 3,
            decisionKindId: 1,
            definitionKey: 'decision-review',
            definitionName: 'Decision review',
            enabled: true,
          },
          {
            id: 4,
            decisionKindId: 4,
            definitionKey: 'payment-hold-decision',
            definitionName: null,
            enabled: false,
          },
        ],
      }),
    ],
    [
      'GET',
      new RegExp(`^/api/ProcessBinding/DecisionsByEntityGuid/${guid}$`),
      () => ({
        status: 200,
        body: [
          { id: 1, name: 'Closing a case' },
          { id: 4, name: 'Releasing a held payment' },
        ],
      }),
    ],
    [
      'GET',
      /^\/api\/ProcessOffer\/ByEntityKindEntityGuid\//,
      () => ({ status: 200, body: [{ id: 1, definitionKey: 'escalate', sortOrder: 0 }] }),
    ],
  ] satisfies StubRoute[]

  api = stubApi(routes)

  return mountWith(WorkflowProcesses, { workflowId: 7, guid })
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('WorkflowProcesses', () => {
  it('summarises the three kinds of process with a count each, leaving out hooks a binding manages', async () => {
    harness = await mount()

    expect(harness.byTestId('workflow-processes-hooks')!.textContent).toContain('1')
    expect(harness.byTestId('workflow-processes-offers')!.textContent).toContain('1')
    expect(harness.byTestId('workflow-processes-decides')!.textContent).toContain('2')
    expect(harness.byTestId('workflow-processes-hooks-panel')).toBeNull()
  })

  it('writes a hook as a sentence naming the event and the process', async () => {
    harness = await mount()
    await click('workflow-processes-toggle-hooks')

    expect(harness.byTestId('workflow-processes-hooks-panel')!.textContent).toContain(
      'When a case is created, start Decision review',
    )
  })

  it('names what a decision binding decides instead of showing its number, and marks one that is off', async () => {
    harness = await mount()
    await click('workflow-processes-toggle-decides')

    const text = harness.byTestId('workflow-processes-decides-panel')!.textContent!

    expect(text).toContain('Closing a case: Decision review')
    expect(text).toContain('Releasing a held payment: payment-hold-decision')
    expect(text).toContain('Off')
  })

  it('opens one section at a time and closes it again', async () => {
    harness = await mount()
    await click('workflow-processes-toggle-hooks')
    await click('workflow-processes-toggle-decides')

    expect(harness.byTestId('workflow-processes-hooks-panel')).toBeNull()
    expect(harness.byTestId('workflow-processes-decides-panel')).not.toBeNull()

    await click('workflow-processes-toggle-decides')

    expect(harness.byTestId('workflow-processes-decides-panel')).toBeNull()
  })

  it('replaces the separate hooks and processes cards on a case workflow only', () => {
    expect(recordProcessHost('CaseWorkflow')?.combined).toBe(true)
    expect(hiddenProcessChildren('CaseWorkflow')).toEqual(['ProcessHook', 'ProcessBinding'])
    expect(recordProcessHost('CaseWorkflowStatus')?.combined).toBeUndefined()
  })

  it('leaves the approval process on the Processes card of the model itself', () => {
    expect(hiddenProcessChildren('EntityAnalysisModel')).toBeUndefined()
    expect(recordProcessHost('EntityAnalysisModel')).toBeUndefined()
  })
})
