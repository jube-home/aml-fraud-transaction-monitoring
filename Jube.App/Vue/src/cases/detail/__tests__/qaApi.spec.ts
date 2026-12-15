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

import { beforeEach, describe, expect, it, vi } from 'vitest'

const useApi = vi.hoisted(() => vi.fn())

vi.mock('../../../api/useApi', () => ({ useApi }))

import { maximumComment, qaApi, qaKey, verdictKeys } from '../qaApi'

beforeEach(() => {
  useApi.mockReset()
  useApi.mockResolvedValue({})
})

describe('qaApi', () => {
  it('reads the qa state of a case from its by-case route with no body', async () => {
    await qaApi.state(55)

    expect(useApi).toHaveBeenCalledTimes(1)
    expect(useApi).toHaveBeenCalledWith('/api/CaseQaReview/ByCaseId/55')
  })

  it('posts the case, both verdicts and the comment to the submit route', async () => {
    await qaApi.submit(55, 1, 2, 'agreed')

    expect(useApi).toHaveBeenCalledWith('/api/CaseQaReview/Submit', {
      method: 'POST',
      body: { caseId: 55, analystVerdictId: 1, agentVerdictId: 2, comment: 'agreed' },
    })
  })

  it('posts null for an absent agent verdict and comment', async () => {
    await qaApi.submit(55, 3, null, null)

    expect(useApi).toHaveBeenCalledWith('/api/CaseQaReview/Submit', {
      method: 'POST',
      body: { caseId: 55, analystVerdictId: 3, agentVerdictId: null, comment: null },
    })
  })

  it('passes a failure through to the caller', async () => {
    const failure = new Error('refused')
    useApi.mockRejectedValue(failure)

    await expect(qaApi.submit(1, 1, null, null)).rejects.toBe(failure)
    await expect(qaApi.state(1)).rejects.toBe(failure)
  })
})

describe('qaKey', () => {
  it('keys the state by case id', () => {
    expect(qaKey(9)).toEqual(['service', 'CaseQaReview', 'byCase', 9])
  })
})

describe('qa constants', () => {
  it('limits a comment to a thousand characters', () => {
    expect(maximumComment).toBe(1000)
  })

  it('has a message key for each of the three verdicts', () => {
    expect(verdictKeys).toEqual({
      1: 'caseDetail.qa.pass',
      2: 'caseDetail.qa.fail',
      3: 'caseDetail.qa.notApplicable',
    })
  })
})
