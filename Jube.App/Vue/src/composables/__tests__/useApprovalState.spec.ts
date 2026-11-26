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
import type { ApprovalState } from '../../approval/model'

vi.mock('vue-i18n', () => ({
  useI18n: () => ({ t: (key: string) => `t:${key}` }),
}))

import { useApprovalState } from '../useApprovalState'

describe('useApprovalState', () => {
  it.each<[ApprovalState, string]>([
    ['approved', 't:approval.state.approved'],
    ['awaiting', 't:approval.state.awaiting'],
    ['rejected', 't:approval.state.rejected'],
    ['deleted', 't:approval.state.deleted'],
    ['deletionAwaiting', 't:approval.state.deletionAwaiting'],
    ['deletionRejected', 't:approval.state.deletionRejected'],
    ['draft', 't:process.statuses.1'],
  ])('labels %s with its message', (state, expected) => {
    expect(useApprovalState().label(state)).toBe(expected)
  })

  it.each<[ApprovalState, string]>([
    ['approved', 'success'],
    ['awaiting', 'warning'],
    ['deletionAwaiting', 'warning'],
    ['rejected', 'error'],
    ['deletionRejected', 'error'],
    ['deleted', 'neutral'],
    ['draft', 'neutral'],
  ])('gives %s the %s tone', (state, tone) => {
    expect(useApprovalState().tone(state)).toBe(tone)
  })
})
