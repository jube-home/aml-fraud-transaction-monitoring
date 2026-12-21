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
import { stubApi } from '../../checklist/__tests__/support'
import { valuesOf, workflowTestApi } from '../api'

let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => stub?.restore())

describe('workflowTestApi', () => {
  it('posts the validator, the case and the values to the validator test route and nothing else', async () => {
    stub = stubApi([
      [
        'POST',
        /\/api\/CaseWorkflowFormValidator\/Test$/,
        () => ({ status: 200, body: { passed: true, code: null, message: null, milliseconds: 1 } }),
      ],
    ])

    const result = await workflowTestApi.validator(12, 'AccountId', 'A1', { last: 'x' })

    expect(result.passed).toBe(true)
    expect(stub.calls).toHaveLength(1)
    expect(stub.calls[0]!.body).toEqual({
      id: 12,
      caseKey: 'AccountId',
      caseKeyValue: 'A1',
      values: { last: 'x' },
    })
  })

  it('posts the item, the condition and the case to the item test route and nothing else', async () => {
    stub = stubApi([
      [
        'POST',
        /\/api\/CaseWorkflowChecklistItem\/Test$/,
        () => ({
          status: 200,
          body: { passed: false, code: 'sql', message: 'No.', milliseconds: 4 },
        }),
      ],
    ])

    const result = await workflowTestApi.checklistItem(3, 2, 'AccountId', 'A1')

    expect(result.code).toBe('sql')
    expect(stub.calls[0]!.body).toEqual({
      id: 3,
      conditionId: 2,
      caseKey: 'AccountId',
      caseKeyValue: 'A1',
    })
  })
})

describe('valuesOf', () => {
  it('keeps the rows that carry a name, trimmed, and drops blank names', () => {
    expect(
      valuesOf([
        { name: ' last ', value: 'a' },
        { name: '', value: 'b' },
        { name: ' ', value: 'c' },
      ]),
    ).toEqual({ last: 'a' })
  })

  it('lets a later row replace an earlier one of the same name', () => {
    expect(
      valuesOf([
        { name: 'x', value: '1' },
        { name: 'x', value: '2' },
      ]),
    ).toEqual({ x: '2' })
  })
})
