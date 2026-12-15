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
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { defaultAreaOf, defaultAreas } from '../areas'

const keysSource = readFileSync(
  join(import.meta.dirname, '..', '..', 'api', 'queryKeys.ts'),
  'utf8',
)
const serviceSources = [
  join(import.meta.dirname, '..', '..', 'process', 'ProcessPicker.vue'),
  join(import.meta.dirname, '..', '..', 'events', 'appEvents.ts'),
].map((path) => readFileSync(path, 'utf8'))
const workingCalendarSource = readFileSync(
  join(import.meta.dirname, '..', '..', 'process', 'workingHoursApi.ts'),
  'utf8',
)

describe('defaultAreas', () => {
  it('has the four areas with ids 1 to 4 and permissions 93 to 96', () => {
    expect(defaultAreas.map((area) => [area.id, area.permission])).toEqual([
      [1, 93],
      [2, 94],
      [3, 95],
      [4, 96],
    ])
  })

  it('names query families that exist elsewhere in the application', () => {
    for (const area of defaultAreas) {
      expect(area.families.length).toBeGreaterThan(0)

      for (const family of area.families) {
        const [head, second] = family

        if (head === 'service') {
          const used = [keysSource, workingCalendarSource, ...serviceSources].some((source) =>
            source.includes(`'${second}'`),
          )

          expect(used, `${head}.${second}`).toBe(true)
        } else {
          expect(keysSource).toContain(`'${head}'`)
        }
      }
    }
  })

  it('finds an area by id and nothing for an unknown one', () => {
    expect(defaultAreaOf(3)?.permission).toBe(95)
    expect(defaultAreaOf(0)).toBeUndefined()
    expect(defaultAreaOf(5)).toBeUndefined()
  })
})
