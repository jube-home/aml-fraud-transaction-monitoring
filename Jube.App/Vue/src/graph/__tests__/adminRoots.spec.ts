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
import type { Me } from '../../auth/me'
import { adminGraphRoots } from '../adminRoots'

const me = (...permissions: number[]) => ({ permissions }) as unknown as Me

describe('adminGraphRoots', () => {
  it.each([
    [[50], ['adminGraphs']],
    [[51], ['resolution']],
    [[49], ['resolution']],
    [
      [50, 51],
      ['adminGraphs', 'resolution'],
    ],
    [[1], []],
  ])('with permissions %j offers %j', (permissions, expected) => {
    expect(adminGraphRoots(me(...permissions)).map((root) => root.id)).toEqual(expected)
  })

  it('offers nothing before the user is known', () => {
    expect(adminGraphRoots(undefined)).toEqual([])
  })
})
