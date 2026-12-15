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
import en from '../en.json'

const trees = [
  'askJooby',
  'askJoobyRuns',
  'askJoobyConversations',
  'askJoobySettings',
  'turnHealth',
  'promptAdditions',
  'adminHub',
  'nav',
]

const verbUses = /\bturns? (it|them|on|off|out)\b|\bin turn\b/gi

function strings(node: unknown, path: string): [string, string][] {
  if (typeof node === 'string') return [[path, node]]

  if (node === null || typeof node !== 'object') return []

  return Object.entries(node).flatMap(([key, value]) => strings(value, `${path}.${key}`))
}

describe('Ask Jooby run wording', () => {
  const all = trees.flatMap((tree) => strings((en as Record<string, unknown>)[tree], tree))

  it('reads every Ask Jooby subtree', () => {
    expect(all.length).toBeGreaterThan(200)
    expect(all.some(([, text]) => /\bruns?\b/i.test(text))).toBe(true)
  })

  it('calls the record of one ask a run, never a turn', () => {
    expect(all.filter(([, text]) => /\bturns?\b/i.test(text.replace(verbUses, '')))).toEqual([])
  })
})
