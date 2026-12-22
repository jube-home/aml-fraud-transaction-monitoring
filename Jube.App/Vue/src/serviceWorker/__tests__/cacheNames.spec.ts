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

import { buildCacheName, staleCacheNames } from '../cacheNames'

describe('cache names', () => {
  it('keys a cache by the build id', () => {
    expect(buildCacheName('42')).toBe('jube-build-42')
  })

  it('selects every older build cache and keeps the current one', () => {
    expect(staleCacheNames(['jube-build-41', 'jube-build-42', 'jube-build-40'], '42')).toEqual([
      'jube-build-41',
      'jube-build-40',
    ])
  })

  it('never selects a cache that this worker does not own', () => {
    expect(staleCacheNames(['other-app', 'workbox-precache', 'jube-build-42'], '42')).toEqual([])
  })

  it('selects nothing when there is nothing cached', () => {
    expect(staleCacheNames([], '42')).toEqual([])
  })
})
