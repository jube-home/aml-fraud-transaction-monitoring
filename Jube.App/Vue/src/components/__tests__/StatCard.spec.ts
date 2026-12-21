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
import StatCardHost from './StatCardHost.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('StatCard', () => {
  it('shows the title and the value slot', async () => {
    harness = await mountWith(StatCardHost, { title: 'Open cases' })

    expect(harness.root.querySelector('.stat-title')?.textContent).toContain('Open cases')
    expect(harness.byTestId('stat-value-body')?.textContent).toBe('42')
  })

  it('puts the test id on the value so a test can read it', async () => {
    harness = await mountWith(StatCardHost, { title: 'Open cases', valueTestid: 'open-cases' })

    expect(harness.byTestId('open-cases')?.textContent).toBe('42')
  })

  it('draws the value large by default and smaller when asked', async () => {
    harness = await mountWith(StatCardHost, { title: 'x', valueTestid: 'v' })
    expect(harness.byTestId('v')?.className).toContain('text-3xl')
    harness.unmount()

    harness = await mountWith(StatCardHost, { title: 'x', valueTestid: 'v', small: true })
    expect(harness.byTestId('v')?.className).toContain('text-xl')
  })

  it('offers help only when help text is given', async () => {
    harness = await mountWith(StatCardHost, { title: 'x' })
    expect(harness.byTestId('field-help')).toBeNull()
    harness.unmount()

    harness = await mountWith(StatCardHost, { title: 'x', help: 'Counts open cases' })
    expect(harness.byTestId('field-help')).not.toBeNull()
    expect(harness.byTestId('field-help-text')?.textContent).toContain('Counts open cases')
  })

  it('shows the more slot when it is supplied', async () => {
    harness = await mountWith(StatCardHost, { title: 'x', more: true })

    expect(harness.byTestId('stat-more')?.textContent).toBe('trend')
  })
})
