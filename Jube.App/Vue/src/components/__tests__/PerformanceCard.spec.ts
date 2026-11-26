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

import { Gauge } from 'lucide-vue-next'
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import PerformanceCard from '../PerformanceCard.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const props = { id: 'latency', title: 'Latency', icon: Gauge, openLabel: 'Open latency' }

describe('PerformanceCard', () => {
  it('shows the title and the hint as a hub tile', async () => {
    harness = await mountWith(PerformanceCard, { ...props, hint: 'p95 under a second' })

    const tile = harness.byTestId('hub-latency')!

    expect(tile.textContent).toContain('Latency')
    expect(tile.textContent).toContain('p95 under a second')
  })

  it('shows a pill only when one is given', async () => {
    harness = await mountWith(PerformanceCard, props)
    expect(harness.byTestId('hub-pill-latency')).toBeNull()
    harness.unmount()

    harness = await mountWith(PerformanceCard, { ...props, pill: 'Slow' })
    expect(harness.byTestId('hub-pill-latency')?.textContent).toBe('Slow')
  })

  it('emits open when clicked', async () => {
    harness = await mountWith(PerformanceCard, props, ['open'])

    harness.byTestId('hub-open-latency')!.click()

    expect(harness.mounted.emitted.open).toHaveLength(1)
  })
})
