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
import { typeModelCache } from '../typeModelCache'

describe('typeModelCache', () => {
  it('keeps a fetched model fresh and in memory for the whole session', () => {
    expect(typeModelCache.staleTime).toBe(Infinity)
    expect(typeModelCache.gcTime).toBe(Infinity)
  })

  it('never refetches on mount, on window focus or on reconnect', () => {
    expect(typeModelCache.refetchOnMount).toBe(false)
    expect(typeModelCache.refetchOnWindowFocus).toBe(false)
    expect(typeModelCache.refetchOnReconnect).toBe(false)
  })

  it('does not retry a failed fetch', () => {
    expect(typeModelCache.retry).toBe(false)
  })

  it('holds exactly those six options', () => {
    expect(Object.keys(typeModelCache).sort()).toEqual([
      'gcTime',
      'refetchOnMount',
      'refetchOnReconnect',
      'refetchOnWindowFocus',
      'retry',
      'staleTime',
    ])
  })
})
