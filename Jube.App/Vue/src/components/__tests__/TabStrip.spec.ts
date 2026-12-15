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
import TabStrip from '../TabStrip.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const tabs = [
  { key: 'queue', label: 'Queue' },
  { key: 'health', label: 'Health' },
]

describe('TabStrip', () => {
  it('is a tab list with the given accessible name and one tab per entry', async () => {
    harness = await mountWith(TabStrip, { label: 'Cases views', current: 'queue', tabs })

    const list = harness.root.querySelector('[role="tablist"]')!

    expect(list.getAttribute('aria-label')).toBe('Cases views')
    expect(
      [...list.querySelectorAll('[role="tab"]')].map((tab) => tab.textContent?.trim()),
    ).toEqual(['Queue', 'Health'])
  })

  it('marks only the current tab as selected', async () => {
    harness = await mountWith(TabStrip, { label: 'x', current: 'health', tabs })

    expect(harness.byTestId('tab-queue')?.getAttribute('aria-selected')).toBe('false')
    expect(harness.byTestId('tab-health')?.getAttribute('aria-selected')).toBe('true')
    expect(harness.byTestId('tab-health')?.className).toContain('tab-active')
    expect(harness.byTestId('tab-queue')?.className).not.toContain('tab-active')
  })

  it('emits the key of the tab that is clicked', async () => {
    harness = await mountWith(TabStrip, { label: 'x', current: 'queue', tabs }, ['choose'])

    harness.byTestId('tab-health')!.click()

    expect(harness.mounted.emitted.choose).toEqual([['health']])
  })

  it('moves the selection when the current tab changes', async () => {
    harness = await mountWith(TabStrip, { label: 'x', current: 'queue', tabs })

    harness.mounted.setProps({ current: 'health' })
    await harness.settle()

    expect(harness.byTestId('tab-health')?.getAttribute('aria-selected')).toBe('true')
    expect(harness.byTestId('tab-queue')?.getAttribute('aria-selected')).toBe('false')
  })
})
