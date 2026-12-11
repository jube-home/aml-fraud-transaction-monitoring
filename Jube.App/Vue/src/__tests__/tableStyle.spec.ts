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

import { readdirSync, readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

const sources = join(process.cwd(), 'src')

const style = 'class="table table-sm table-zebra jube-table"'
const pinnedStyle = 'class="table table-sm table-zebra table-pin-rows jube-table"'

const tables = (readdirSync(sources, { recursive: true }) as string[])
  .filter((name) => name.endsWith('.vue') && !name.includes('__tests__'))
  .flatMap((name) => {
    const text = readFileSync(join(sources, name), 'utf8')

    return [...text.matchAll(/<table\b(?:"[^"]*"|[^>"])*>/g)].map((match) => {
      const before = text.slice(0, match.index)
      const ported =
        (before.match(/<TablePort\b/g)?.length ?? 0) > (before.match(/<\/TablePort>/g)?.length ?? 0)

      return { name, tag: match[0], expected: ported ? pinnedStyle : style }
    })
  })

describe('tables', () => {
  it('are found', () => {
    expect(tables.length).toBeGreaterThan(5)
  })

  it.each(tables)('$name uses the one table style', ({ tag, expected }) => {
    expect(tag).toContain(expected)
  })

  it('pins the header of every table inside a scrolling port and of no other', () => {
    expect(tables.filter((table) => table.tag.includes('table-pin-rows'))).toEqual(
      tables.filter((table) => table.expected === pinnedStyle),
    )
  })
})
