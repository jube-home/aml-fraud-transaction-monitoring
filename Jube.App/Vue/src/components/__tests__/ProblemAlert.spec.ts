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
import ProblemAlert from '../ProblemAlert.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('ProblemAlert', () => {
  it('announces itself as an alert listing each reason', async () => {
    harness = await mountWith(ProblemAlert, { reasons: ['Name is required', 'Rate is too high'] })

    const alert = harness.root.querySelector('[role="alert"]')!

    expect([...alert.querySelectorAll('li')].map((item) => item.textContent)).toEqual([
      'Name is required',
      'Rate is too high',
    ])
  })

  it('shows the title above the reasons when given', async () => {
    harness = await mountWith(ProblemAlert, { reasons: ['x'], title: 'Cannot save' })

    expect(harness.root.querySelector('[role="alert"] p')?.textContent).toBe('Cannot save')
  })

  it('shows no title element when none is given', async () => {
    harness = await mountWith(ProblemAlert, { reasons: ['x'] })

    expect(harness.root.querySelector('[role="alert"] p')).toBeNull()
  })

  it('lists nothing for no reasons', async () => {
    harness = await mountWith(ProblemAlert, { reasons: [] })

    expect(harness.root.querySelectorAll('li')).toHaveLength(0)
  })
})
