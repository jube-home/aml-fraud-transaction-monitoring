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

import { beforeEach, describe, expect, it } from 'vitest'
import {
  activeCommands,
  clearCommands,
  readRecents,
  registerCommand,
  rememberRecent,
  searchCommands,
  type Command,
} from '../commands'

function command(id: string, title: string, extra: Partial<Command> = {}): Command {
  return { id, title, group: 'Decide', run: () => undefined, ...extra }
}

beforeEach(() => {
  clearCommands()
  localStorage.clear()
})

describe('searchCommands', () => {
  const all = [
    command('a', 'Add a note'),
    command('b', 'Open the form Alert intake'),
    command('c', 'Run the macro ExampleMacro'),
    command('d', 'Go to Cases', { keywords: 'queue list' }),
    command('e', 'Start the process Review and decide'),
  ]

  it('keeps everything in order for an empty query', () => {
    expect(searchCommands(all, '  ').map((c) => c.id)).toEqual(['a', 'b', 'c', 'd', 'e'])
  })

  it('needs every word to match somewhere and ignores capitals', () => {
    expect(searchCommands(all, 'REVIEW decide').map((c) => c.id)).toEqual(['e'])
    expect(searchCommands(all, 'review nothing')).toEqual([])
  })

  it('puts a title that starts with the word first, then a word start, then anywhere, then the group and keywords', () => {
    const ranked = searchCommands(
      [
        command('keywords', 'Zebra', { keywords: 'note' }),
        command('inside', 'Footnote'),
        command('word', 'Open a note'),
        command('start', 'Note'),
      ],
      'note',
    )

    expect(ranked.map((c) => c.id)).toEqual(['start', 'word', 'inside', 'keywords'])
  })

  it('breaks a tie with what was run recently, then the shorter title', () => {
    const tied = [command('x', 'Note one'), command('y', 'Note two'), command('z', 'Note')]

    expect(searchCommands(tied, 'note', ['y']).map((c) => c.id)).toEqual(['y', 'z', 'x'])
  })
})

describe('recents', () => {
  it('remembers the latest first, without repeats, and keeps only a few', () => {
    for (let i = 0; i < 12; i++) rememberRecent(`c${i}`)
    rememberRecent('c5')

    const recents = readRecents()

    expect(recents[0]).toBe('c5')
    expect(recents).toHaveLength(8)
    expect(new Set(recents).size).toBe(8)
  })

  it('reads nothing from a damaged store', () => {
    localStorage.setItem('jube.palette.recent', 'not json')

    expect(readRecents()).toEqual([])

    localStorage.setItem('jube.palette.recent', '{"a":1}')

    expect(readRecents()).toEqual([])
  })
})

describe('the registry', () => {
  it('lists enabled commands only and lets the last of an id win without being released by the first', () => {
    const releaseFirst = registerCommand(command('same', 'First'))
    const releaseSecond = registerCommand(command('same', 'Second'))

    registerCommand(command('off', 'Off', { enabled: () => false }))

    expect(activeCommands().map((c) => c.title)).toEqual(['Second'])

    releaseFirst()
    expect(activeCommands()).toHaveLength(1)

    releaseSecond()
    expect(activeCommands()).toHaveLength(0)
  })
})
