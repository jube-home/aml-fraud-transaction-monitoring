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
import PlanTracker from '../PlanTracker.vue'
import { emptyTiming } from '../planTracker'
import { parsePlan } from '../render'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const plan = parsePlan(
  JSON.stringify({
    revision: 2,
    current: 2,
    auto: true,
    steps: [
      { number: 1, step: 'Find it', status: 'done' },
      { number: 2, step: 'Read it', status: 'in_progress', check: 'The settings are listed' },
      { number: 3, step: 'Explain it', status: 'pending', check: 'An answer is written' },
    ],
  }),
)!

describe('PlanTracker', () => {
  it('says which step is running and what finishes it', async () => {
    harness = await mountWith(PlanTracker, { plan, timing: emptyTiming(), running: true })
    const chip = harness.byTestId('plan-tracker')!

    expect(chip.textContent).toContain('Step 2 of 3')
    expect(chip.textContent).toContain('Read it')

    const details = harness.byTestId('plan-tracker-details')!
    const steps = details.querySelectorAll('li')

    expect(steps).toHaveLength(3)
    expect(steps[1]!.getAttribute('aria-current')).toBe('step')
    expect(details.textContent).toContain('Done when: The settings are listed')
    expect(details.textContent).not.toContain('An answer is written')
    expect(details.textContent).toContain('Updated by the platform')
  })
})
