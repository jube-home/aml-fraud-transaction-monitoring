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
import { mountWith, type Harness } from '../../checklist/__tests__/support'
import CaseResearchSection from '../CaseResearchSection.vue'

const stop = vi.fn()
let listener: ((change: { area: string }) => void) | undefined

vi.mock('../../../events/appEvents', async (original) => ({
  ...(await original<typeof import('../../../events/appEvents')>()),
  onServiceChange: (next: (change: { area: string }) => void) => {
    listener = next

    return stop
  },
}))

const invalidate = vi.fn()

vi.mock('@tanstack/vue-query', async (original) => ({
  ...(await original<typeof import('@tanstack/vue-query')>()),
  useQueryClient: () => ({ invalidateQueries: invalidate }),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  vi.clearAllMocks()
})

describe('CaseResearchSection', () => {
  it('refreshes research on a research change only, and stops listening when removed', async () => {
    harness = await mountWith(
      CaseResearchSection,
      { research: [], loading: false, failed: false },
      [],
    )

    listener!({ area: 'CaseNote' })
    expect(invalidate).not.toHaveBeenCalled()

    listener!({ area: 'CaseResearch' })
    expect(invalidate).toHaveBeenCalledWith({ queryKey: ['service', 'Case', 'research'] })

    harness.unmount()
    harness = undefined
    expect(stop).toHaveBeenCalled()
  })
})
