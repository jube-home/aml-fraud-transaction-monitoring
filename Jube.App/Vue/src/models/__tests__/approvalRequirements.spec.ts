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
import { operationPermitted } from '../../permissions/areaOperations'
import { modelArea } from '../../story/path'
import type { Me } from '../../auth/me'
import en from '../../locales/en.json'
import {
  entriesKey,
  entriesOf,
  requirementKinds,
  requirementValid,
  requirementsOf,
} from '../approvalRequirements'

const me = (permissions: number[]) => ({ permissions }) as Me

describe('approval requirements', () => {
  it('lists the twenty five kinds of record, each with a name', () => {
    const names = en.integrity.approvalKind as Record<string, string>

    expect(requirementKinds).toHaveLength(25)
    expect(requirementKinds[0]).toBe(1)
    expect(requirementKinds.at(-1)).toBe(25)
    expect(requirementKinds.filter((kind) => !names[String(kind)])).toEqual([])
  })

  it.each([
    ['0', true],
    ['1', true],
    ['10', true],
    ['11', false],
    ['-1', false],
    ['1.5', false],
    ['', false],
    ['abc', false],
  ])('takes %s as a number of approvals: %s', (text, valid) => {
    expect(requirementValid(text)).toBe(valid)
  })

  it('reads the entries of a model and leaves out a kind it does not know', () => {
    const entries = entriesOf({
      approvalRequirements: [
        { entityApprovalKindId: 16, requiredApprovals: 2 },
        { entityApprovalKindId: 99, requiredApprovals: 2 },
      ],
    })

    expect([...entries]).toEqual([[16, '2']])
    expect(entriesOf({ approvalRequirements: null }).size).toBe(0)
    expect(entriesOf(undefined).size).toBe(0)
  })

  it('writes the entries in the order of the kinds, and nothing for a kind left at the default', () => {
    const entries = new Map([
      [16, '2'],
      [1, '0'],
    ])

    expect(requirementsOf(entries)).toEqual([
      { entityApprovalKindId: 1, requiredApprovals: 0 },
      { entityApprovalKindId: 16, requiredApprovals: 2 },
    ])
    expect(requirementsOf(new Map())).toEqual([])
    expect(entriesKey(entries)).toBe('1:0,16:2')
  })

  it('is open to the user who may update the model, and to no other', () => {
    expect(operationPermitted(modelArea, 'update', me([6]))).toBe(true)
    expect(operationPermitted(modelArea, 'update', me([40]))).toBe(false)
    expect(operationPermitted(modelArea, 'update', undefined)).toBe(false)
  })
})
