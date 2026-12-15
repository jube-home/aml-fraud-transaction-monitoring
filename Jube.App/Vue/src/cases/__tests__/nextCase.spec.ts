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

import { describe, expect, it } from 'vitest'
import { probeRequest, stillFirstCandidate } from '../nextCase'
import type { CasesPageState } from '../pageState'
import type { CaseRow } from '../types'

function row(over: Partial<CaseRow>): CaseRow {
  return { caseId: 9, closedStatusId: 0, locked: true, lockedUser: 'me', ...over } as CaseRow
}

describe('stillFirstCandidate', () => {
  it('counts an open case locked to the caller', () => {
    expect(stillFirstCandidate([row({})], 9, 'me')).toBe(true)
  })

  it('counts an open unlocked case', () => {
    expect(stillFirstCandidate([row({ locked: false, lockedUser: null })], 9, 'me')).toBe(true)
  })

  it('does not count a case locked to someone else', () => {
    expect(stillFirstCandidate([row({ lockedUser: 'other' })], 9, 'me')).toBe(false)
  })

  it('counts a suspended case that is still open', () => {
    expect(stillFirstCandidate([row({ closedStatusId: 1 })], 9, 'me')).toBe(true)
  })

  it.each([2, 3, 4])('does not count closed status %i', (closedStatusId) => {
    expect(stillFirstCandidate([row({ closedStatusId })], 9, 'me')).toBe(false)
  })

  it('does not count a case the rows do not carry', () => {
    expect(stillFirstCandidate([row({ caseId: 10 })], 9, 'me')).toBe(false)
  })
})

describe('probeRequest', () => {
  it('asks with the last used filter, narrowed to the key value', () => {
    const state: CasesPageState = {
      workflow: 'wf',
      source: { kind: 'own', guid: 'filter' },
      sort: 7,
      caseId: null,
      tab: 'queue',
    }

    expect(probeRequest(state, 'ACC-441')).toMatchObject({
      caseWorkflowGuid: 'wf',
      caseSearchFilterGuid: 'filter',
      sort: 7,
      skip: 0,
      caseKeyValue: 'ACC-441',
    })
  })
})
