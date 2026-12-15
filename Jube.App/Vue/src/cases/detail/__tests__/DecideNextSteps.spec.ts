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
import { mountWith, type Harness } from '../../checklist/__tests__/support'
import DecideNextSteps from '../DecideNextSteps.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const first = { taskId: 'n1', name: 'Ask for the information', assignee: null, claimedByMe: false }
const second = { taskId: 'n2', name: 'Check the account', assignee: 'sam', claimedByMe: false }

describe('DecideNextSteps', () => {
  it('says that nothing waits when there is no task', async () => {
    harness = await mountWith(DecideNextSteps, { tasks: [] })

    expect(harness.byTestId('case-decide-next-steps-empty')!.textContent).toContain(
      'Nothing is waiting for you on this case',
    )
  })

  it('has a tile per task, says who else it is assigned to and hands back the task', async () => {
    harness = await mountWith(DecideNextSteps, { tasks: [first, second] }, ['select'])

    expect(harness.byTestId('case-decide-next-steps-empty')).toBeNull()
    expect(harness.byTestId('case-decide-tab-nextstep-n1')!.textContent).toContain(
      'Next step: Ask for the information',
    )
    expect(harness.byTestId('case-decide-tab-nextstep-n2')!.textContent).toContain(
      'Assigned to sam',
    )

    harness.byTestId('case-decide-tab-nextstep-n2')!.click()

    expect(harness.mounted.emitted.select).toEqual([[second]])
  })
})
