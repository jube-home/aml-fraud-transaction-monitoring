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
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { PathStep } from '../processPath'
import ProcessPath from '../ProcessPath.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

function step(patch: Partial<PathStep> & { id: string }): PathStep {
  return {
    name: patch.id,
    state: 'next',
    kind: 'task',
    documentation: null,
    explanation: { kind: { key: 'processDiagram.states.pending' }, who: null, due: null },
    branches: [],
    ...patch,
  } as PathStep
}

const steps = [
  step({ id: 'start', name: 'Start', state: 'done' }),
  step({ id: 'review', name: 'Review', state: 'current', documentation: 'Look at it carefully.' }),
  step({
    id: 'decide',
    name: 'Decide',
    state: 'next',
    kind: 'decision',
    branches: [
      { flow: 'yes', target: 'Approve' } as never,
      { flow: null, target: 'Reject' } as never,
    ],
  }),
  step({ id: 'approved', name: 'Approved', state: 'next', kind: 'end' }),
  step({ id: 'auto', name: 'Notify', state: 'next', kind: 'automatic' }),
]

const stateOf = (id: string) => harness!.byTestId(`case-process-step-${id}`)!.dataset.state

describe('ProcessPath', () => {
  it('lists the steps in order, labelled for the process', async () => {
    harness = await mountWith(ProcessPath, { steps })

    expect(harness.byTestId('case-process-path')!.getAttribute('aria-label')).toBe(
      'Where this process is up to',
    )
    expect(
      [...harness.byTestId('case-process-path')!.children].map(
        (item) => (item as HTMLElement).dataset.testid,
      ),
    ).toEqual(steps.map((entry) => `case-process-step-${entry.id}`))
    expect(stateOf('start')).toBe('done')
    expect(stateOf('review')).toBe('current')
  })

  it('marks the current step now and the following one next', async () => {
    harness = await mountWith(ProcessPath, { steps })

    expect(harness.byTestId('case-process-step-button-review')!.textContent).toContain('Now')
    expect(harness.byTestId('case-process-step-button-decide')!.textContent).toContain('Next')
  })

  it('says an end that has not been reached is where the process ends, and an automatic step is automatic', async () => {
    harness = await mountWith(ProcessPath, { steps })

    expect(harness.byTestId('case-process-step-button-approved')!.textContent).toContain(
      'Ends as: Approved',
    )
    expect(harness.byTestId('case-process-step-button-auto')!.textContent).toContain('Automatic')
  })

  it('opens the current step to its documentation at first', async () => {
    harness = await mountWith(ProcessPath, { steps })

    expect(harness.byTestId('case-process-step-explanation-review')!.textContent).toContain(
      'Look at it carefully.',
    )
    expect(harness.byTestId('case-process-step-button-review')!.getAttribute('aria-expanded')).toBe(
      'true',
    )
    expect(harness.byTestId('case-process-step-explanation-start')).toBeNull()
  })

  it('opens another step on a click, closing the first, and closes it on a second click', async () => {
    harness = await mountWith(ProcessPath, { steps })

    harness.byTestId('case-process-step-button-start')!.click()
    await harness.settle()

    expect(harness.byTestId('case-process-step-explanation-start')).not.toBeNull()
    expect(harness.byTestId('case-process-step-explanation-review')).toBeNull()

    harness.byTestId('case-process-step-button-start')!.click()
    await harness.settle()

    expect(harness.byTestId('case-process-step-explanation-start')).toBeNull()
  })

  it('falls back to the generated explanation when a step has no documentation', async () => {
    harness = await mountWith(ProcessPath, { steps })

    harness.byTestId('case-process-step-button-start')!.click()
    await harness.settle()

    expect(harness.byTestId('case-process-step-fallback')).not.toBeNull()
    expect(harness.byTestId('case-process-step-documentation')).toBeNull()
  })

  it('lists where a decision goes next, until it is done', async () => {
    harness = await mountWith(ProcessPath, { steps })

    const branches = [
      ...harness.byTestId('case-process-branches-decide')!.querySelectorAll('li'),
    ].map((item) => item.textContent!.trim())

    expect(branches).toEqual(['yes: goes to Approve', 'Reject'])
  })

  it('says in words how a step stands when the details know', async () => {
    harness = await mountWith(ProcessPath, {
      steps,
      details: { review: { state: 'waiting', waitingKind: 'timer' }, decide: { state: 'waiting' } },
    })

    expect(harness.byTestId('case-process-step-state-review')!.textContent!.trim()).toBe(
      'Waiting for a timer',
    )
    expect(harness.byTestId('case-process-step-state-decide')).toBeNull()
  })
})
