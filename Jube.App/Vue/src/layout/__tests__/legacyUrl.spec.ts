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
import { legacyUrl } from '../legacyUrl'

afterEach(() => {
  vi.unstubAllEnvs()
})

describe('legacyUrl', () => {
  it('prefixes the configured legacy origin to the path', () => {
    vi.stubEnv('VITE_LEGACY_ORIGIN', 'https://legacy.example.test')

    expect(legacyUrl('/Cases/Search')).toBe('https://legacy.example.test/Cases/Search')
  })

  it('returns the path alone when no legacy origin is configured', () => {
    vi.stubEnv('VITE_LEGACY_ORIGIN', undefined)

    expect(legacyUrl('/Cases/Search')).toBe('/Cases/Search')
  })
})
