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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import PageTrail from '../PageTrail.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const crumb = (id: number) => ({
  id,
  label: `Level ${id}`,
  backLabel: `Back to level ${id}`,
  testid: `crumb-${id}`,
})
const crumbs = (count: number) => Array.from({ length: count }, (_, index) => crumb(index + 1))

describe('PageTrail', () => {
  it('is a navigation landmark with the given name', async () => {
    harness = await mountWith(PageTrail, { crumbs: crumbs(2), label: 'Where you are' })

    expect(harness.root.querySelector('nav')?.getAttribute('aria-label')).toBe('Where you are')
  })

  it('marks the last crumb as the current page and the others as buttons', async () => {
    harness = await mountWith(PageTrail, { crumbs: crumbs(3), label: 'x' })

    expect(harness.byTestId('crumb-3')?.getAttribute('aria-current')).toBe('page')
    expect(harness.byTestId('crumb-3')?.tagName).toBe('SPAN')
    expect(harness.byTestId('crumb-1')?.tagName).toBe('BUTTON')
    expect(harness.byTestId('crumb-2')?.getAttribute('aria-label')).toBe('Back to level 2')
  })

  it('emits the id of an earlier crumb when it is clicked', async () => {
    harness = await mountWith(PageTrail, { crumbs: crumbs(3), label: 'x' }, ['select'])

    harness.byTestId('crumb-2')!.click()

    expect(harness.mounted.emitted.select).toEqual([[2]])
  })

  it('shows every crumb and no overflow button while the trail is short', async () => {
    harness = await mountWith(PageTrail, { crumbs: crumbs(4), label: 'x' })

    expect(harness.byTestId('trail-more')).toBeNull()
    for (const id of [1, 2, 3, 4]) expect(harness.byTestId(`crumb-${id}`)).not.toBeNull()
  })

  it('keeps the first crumb and the tail and folds the middle into an overflow menu', async () => {
    harness = await mountWith(PageTrail, { crumbs: crumbs(6), label: 'x' })

    expect(harness.byTestId('trail-more')?.getAttribute('aria-label')).toBe('Show earlier steps')

    const visible = [1, 5, 6]
    const folded = [2, 3, 4]
    const popover = harness.root.querySelector('[popover]')!

    for (const id of visible) {
      expect(popover.querySelector(`[data-testid="crumb-${id}"]`)).toBeNull()
      expect(harness.byTestId(`crumb-${id}`)).not.toBeNull()
    }

    for (const id of folded) {
      expect(popover.querySelector(`[data-testid="crumb-${id}"]`)).not.toBeNull()
    }
  })

  it('emits the id of a folded crumb picked from the overflow menu', async () => {
    const hidePopover = vi.fn()

    HTMLElement.prototype.hidePopover = hidePopover
    harness = await mountWith(PageTrail, { crumbs: crumbs(6), label: 'x' }, ['select'])

    harness.root.querySelector<HTMLElement>('[popover] [data-testid="crumb-3"]')!.click()

    expect(harness.mounted.emitted.select).toEqual([[3]])
    expect(hidePopover).toHaveBeenCalledTimes(1)
  })

  it('keeps as many tail crumbs as asked', async () => {
    harness = await mountWith(PageTrail, { crumbs: crumbs(7), label: 'x', keepTail: 3 })

    const popover = harness.root.querySelector('[popover]')!

    expect(popover.querySelectorAll('button')).toHaveLength(3)
    expect(harness.byTestId('crumb-5')?.closest('[popover]')).toBeNull()
  })
})
