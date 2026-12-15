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
import { mountWith, type Harness } from '../checklist/__tests__/support'
import CasesAnalyticsStats from '../CasesAnalyticsStats.vue'
import type { CaseAnalyticsHeadline } from '../types'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const headline: CaseAnalyticsHeadline = {
  opened: 40,
  closed: 1200,
  openNow: 318,
  netChange: 5,
  unassessedOpen: 12,
  urgentOpen: 9,
  decided: 800,
  confirmedRate: 0.25,
  medianFirstViewMinutes: 30,
  medianResolutionMinutes: 2880,
  slaBreachedOpen: 7,
  slaAtRiskOpen: 11,
  reopenRate: 0.05,
}

const stats = () => harness!.byTestId('cases-analytics-stats')!
const cards = () => [...stats().querySelectorAll('.stats')]

describe('CasesAnalyticsStats', () => {
  it('shows the queue figures on the queue canvas', async () => {
    harness = await mountWith(CasesAnalyticsStats, { canvas: 'queue', headline })

    expect(stats().getAttribute('aria-label')).toBe('Queue at a glance')
    expect(cards()).toHaveLength(4)
    expect(stats().textContent).toContain('Open now')
    expect(stats().textContent).toContain('318')
    expect(stats().textContent).toContain('9 urgent')
    expect(stats().textContent).toContain('7')
    expect(stats().textContent).toContain('11 at risk')
    expect(stats().textContent).toContain('1,200 closed in the period')
  })

  it('shows the first look and the resolution time as durations', async () => {
    harness = await mountWith(CasesAnalyticsStats, { canvas: 'queue', headline })

    const first = cards()[2]!.querySelector('.stat-value')!.textContent!.trim()
    const resolution = cards()[3]!.querySelector('.stat-value')!.textContent!.trim()

    expect(first).toBe('30 min')
    expect(resolution).toBe('2 d')
  })

  it('says none yet and shrinks the value when there are no medians', async () => {
    harness = await mountWith(CasesAnalyticsStats, {
      canvas: 'queue',
      headline: { ...headline, medianFirstViewMinutes: null, medianResolutionMinutes: null },
    })

    for (const index of [2, 3]) {
      const value = cards()[index]!.querySelector('.stat-value')!

      expect(value.textContent?.trim()).toBe('None yet')
      expect(value.className).toContain('text-xl')
    }
  })

  it('shows the quality figures on the quality canvas', async () => {
    harness = await mountWith(CasesAnalyticsStats, { canvas: 'quality', headline })

    expect(cards()).toHaveLength(4)
    expect(stats().textContent).toContain('Confirmed rate')
    expect(stats().textContent).toContain('25%')
    expect(stats().textContent).toContain('800 decided')
    expect(stats().textContent).toContain('Reopen rate')
    expect(stats().textContent).toContain('5%')
    expect(stats().textContent).toContain('Not yet assessed')
    expect(stats().textContent).toContain('12')
    expect(stats().textContent).toContain('40 opened')
    expect(stats().textContent).not.toContain('Open now')
  })

  it('says none yet when there is no confirmed rate', async () => {
    harness = await mountWith(CasesAnalyticsStats, {
      canvas: 'quality',
      headline: { ...headline, confirmedRate: null },
    })

    expect(cards()[0]!.querySelector('.stat-value')?.textContent?.trim()).toBe('None yet')
  })
})
