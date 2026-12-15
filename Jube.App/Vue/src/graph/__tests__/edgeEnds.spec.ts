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
import { endIconName, fromNodeName, toNodeName } from '../edgeEnds'

const edge = { fromKey: 'AccountId', toKey: 'ToAccountId' }

describe('edgeEnds', () => {
  it('names each end after its field', () => {
    expect(fromNodeName(edge)).toBe('AccountId')
    expect(toNodeName(edge)).toBe('ToAccountId')
  })

  it('files To under the From node when they are the same kind of thing', () => {
    expect(toNodeName({ ...edge, toSameAsFrom: true })).toBe('AccountId')
    expect(toNodeName({ ...edge, toSameAsFrom: true, joinNodes: true, fromNodeKey: 'Payer' })).toBe(
      'Payer',
    )
  })

  it('uses a joined node only while joining is not switched off', () => {
    const joined = { ...edge, fromNodeKey: 'Customer', toNodeKey: 'Device' }

    expect(fromNodeName(joined)).toBe('Customer')
    expect(toNodeName(joined)).toBe('Device')
    expect(fromNodeName({ ...joined, joinNodes: false })).toBe('AccountId')
    expect(toNodeName({ ...joined, joinNodes: false })).toBe('ToAccountId')
  })

  it('has no node before a field is chosen', () => {
    expect(fromNodeName({})).toBeNull()
    expect(toNodeName({ toSameAsFrom: true })).toBeNull()
  })

  it('draws the configured icon, else the one the node name suggests', () => {
    expect(endIconName('mail', 'AccountId')).toBe('mail')
    expect(endIconName(null, 'AccountId')).toBe('landmark')
    expect(endIconName('not-an-icon', 'Email')).toBe('mail')
  })
})
