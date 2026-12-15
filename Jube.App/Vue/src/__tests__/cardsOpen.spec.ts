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

const pages = (readdirSync(sources, { recursive: true }) as string[]).filter((name) =>
  name.endsWith('.vue'),
)

const cards = pages.flatMap((name) =>
  [...readFileSync(join(sources, name), 'utf8').matchAll(/<details\b(?:"[^"]*"|[^>"])*>/g)]
    .map((match) => ({ name, tag: match[0] }))
    .filter(
      (card) =>
        /\bclass="[^"]*\bcollapse\b/.test(card.tag) && !card.name.endsWith('CanvasSection.vue'),
    ),
)

describe('cards', () => {
  it('are found', () => {
    expect(cards.length).toBeGreaterThan(10)
  })

  it.each(cards)('$name takes its open state from what the user collapsed', ({ tag }) => {
    expect(tag).toMatch(/:open="[^"]*cards\.isOpen\(/)
    expect(tag).toMatch(/@toggle="[^"]*[tT]oggled\(/)
  })

  it('has no canvas whose sections start closed', () => {
    for (const name of pages) {
      expect(readFileSync(join(sources, name), 'utf8'), name).not.toMatch(
        /useCanvasSections[^(]*\([^)]*\bfalse\b/,
      )
    }
  })
})
