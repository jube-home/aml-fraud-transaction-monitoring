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

import { describe, expect, it, vi } from 'vitest'

vi.mock('vue-i18n', () => ({
  useI18n: () => ({
    t: (key: string, named?: Record<string, unknown>) =>
      named ? `${key}:${JSON.stringify(named)}` : key,
  }),
}))

import { usePagerLabels } from '../usePagerLabels'

describe('usePagerLabels', () => {
  it('names the navigation controls from the pager messages', () => {
    const labels = usePagerLabels().value

    expect(labels.navigation).toBe('grid.pager.navigation')
    expect(labels.first).toBe('grid.pager.first')
    expect(labels.previous).toBe('grid.pager.previous')
    expect(labels.next).toBe('grid.pager.next')
    expect(labels.last).toBe('grid.pager.last')
    expect(labels.pageSize).toBe('grid.pager.pageSize')
  })

  it('passes the range and the total to the summary message', () => {
    expect(usePagerLabels().value.summary(11, 20, 95)).toBe(
      'grid.pager.summary:{"from":11,"to":20,"total":95}',
    )
  })

  it('passes the page and the page count to the page message', () => {
    expect(usePagerLabels().value.page(3, 8)).toBe('grid.pager.page:{"page":3,"pages":8}')
  })
})
