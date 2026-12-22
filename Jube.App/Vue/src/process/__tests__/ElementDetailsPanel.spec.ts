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
import ElementDetailsPanel from '../ElementDetailsPanel.vue'
import type { Explanation } from '../diagramExplain'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const explanation: Explanation = {
  kind: { key: 'processDiagram.kinds.userTask' },
  instruction: 'Check the evidence.',
  who: { key: 'processDiagram.who.group', params: { name: 'Reviewer' } },
  due: { key: 'processDiagram.due', params: { duration: '4 hours' } },
  next: [
    { flow: 'Approved', target: 'Apply' },
    { flow: null, target: 'Stop' },
  ],
}

describe('ElementDetailsPanel', () => {
  it('shows the title, kind, instruction, who, due and what happens next in a labelled region', async () => {
    harness = await mountWith(ElementDetailsPanel, { title: 'Review', explanation })

    const panel = harness.byTestId('element-details')!

    expect(panel.getAttribute('role')).toBe('region')
    expect(panel.getAttribute('aria-label')).toContain('Review')
    expect(harness.byTestId('element-details-kind')?.textContent).toContain(
      'A person does this step.',
    )
    expect(harness.byTestId('element-details-instruction')?.textContent).toContain('What to do')
    expect(harness.byTestId('element-details-instruction')?.textContent).toContain(
      'Check the evidence.',
    )
    expect(harness.byTestId('element-details-who')?.textContent).toContain('Reviewer')
    expect(harness.byTestId('element-details-due')?.textContent).toContain('4 hours')
    expect(harness.byTestId('element-details-next')?.textContent).toContain(
      'Approved: goes to Apply',
    )
    expect(harness.byTestId('element-details-next')?.textContent).toContain('Stop')
    expect(harness.byTestId('element-details-state')).toBeNull()
  })

  it('shows a waiting state with an overdue badge and prefers the live instruction', async () => {
    harness = await mountWith(ElementDetailsPanel, {
      title: 'Review',
      explanation,
      detail: {
        state: 'waiting',
        waitingKind: 'person',
        waitingName: 'ann',
        overdue: true,
        instruction: 'Live text',
      },
    })

    expect(harness.byTestId('element-details-state')?.textContent).toContain('Waiting for ann')
    expect(harness.byTestId('element-details-overdue')).not.toBeNull()
    expect(harness.byTestId('element-details-instruction')?.textContent).toContain('Live text')
  })

  it('shows failure, attempts and the last outcome of an automatic step', async () => {
    harness = await mountWith(ElementDetailsPanel, {
      title: 'Apply',
      explanation: { ...explanation, instruction: null },
      detail: {
        state: 'failed',
        failure: 'boom',
        attempts: 3,
        stepStatus: 4,
        errorCode: 'StepFailed',
      },
    })

    expect(harness.byTestId('element-details-state')?.textContent).toContain('Failed: boom')
    expect(harness.byTestId('element-details-attempts')?.textContent).toContain('3')
    expect(harness.byTestId('element-details-outcome')?.textContent).toContain('StepFailed')
    expect(harness.byTestId('element-details-instruction')).toBeNull()
  })

  it('shows not reached, done and skipped', async () => {
    harness = await mountWith(ElementDetailsPanel, {
      title: 'x',
      explanation,
      detail: { state: 'pending' },
    })
    expect(harness.byTestId('element-details-state')?.textContent).toContain('Not reached yet')
    harness.unmount()

    harness = await mountWith(ElementDetailsPanel, {
      title: 'x',
      explanation,
      detail: { state: 'skipped' },
    })
    expect(harness.byTestId('element-details-state')?.textContent).toContain('Skipped')
    harness.unmount()

    harness = await mountWith(ElementDetailsPanel, {
      title: 'x',
      explanation,
      detail: { state: 'done', endedAt: new Date(Date.now() - 3 * 3_600_000).toISOString() },
    })
    expect(harness.byTestId('element-details-state')?.textContent).toContain('Done')
    expect(harness.byTestId('element-details-state')?.textContent).toContain('ago')
  })

  it('closes from its button and from Escape', async () => {
    harness = await mountWith(ElementDetailsPanel, { title: 'x', explanation }, ['close'])
    ;(harness.byTestId('element-details-close') as HTMLElement).click()
    await harness.settle()

    expect(harness.mounted.emitted.close).toHaveLength(1)

    harness
      .byTestId('element-details')!
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))
    await harness.settle()

    expect(harness.mounted.emitted.close).toHaveLength(2)
  })
})
