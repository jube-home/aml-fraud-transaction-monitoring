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
import { readdirSync, readFileSync } from 'node:fs'
import { join } from 'node:path'
import { defaultAreas } from '../areas'

const directory = join(import.meta.dirname, '..', '..', 'locales')

function flatten(value: unknown, prefix: string): [string, string][] {
  if (typeof value === 'string') return [[prefix, value]]

  if (typeof value !== 'object' || value === null) return []

  return Object.entries(value).flatMap(([key, child]) => flatten(child, `${prefix}.${key}`))
}

const loaded = readdirSync(directory)
  .filter((name) => name.endsWith('.json'))
  .map((name) => {
    const all = JSON.parse(readFileSync(join(directory, name), 'utf8')) as { defaults: unknown }

    return { name: name.replace('.json', ''), entries: new Map(flatten(all.defaults, 'defaults')) }
  })

const english = loaded.find((locale) => locale.name === 'en')!
const placeholders = (text: string) =>
  [...text.matchAll(/\{(\w+)\}/g)].map((match) => match[1]).sort()

describe('defaults locale keys', () => {
  it('has all ten locales', () => {
    expect(loaded.map((locale) => locale.name).sort()).toEqual(
      ['ar', 'en', 'es', 'fr', 'hi', 'id', 'ka', 'pl', 'sv', 'ur'].sort(),
    )
  })

  it('has a provision label, reset label and reset body for every area in the table', () => {
    for (const area of defaultAreas) {
      for (const key of [area.provisionLabel, area.resetLabel, area.resetBody]) {
        expect(english.entries.has(key), key).toBe(true)
      }
    }
  })

  it('mentions the three counts in every reset body', () => {
    for (const area of defaultAreas) {
      expect(placeholders(english.entries.get(area.resetBody)!)).toEqual([
        'edited',
        'missing',
        'pristine',
      ])
    }
  })

  it.each(loaded.filter((locale) => locale.name !== 'en').map((locale) => [locale.name, locale]))(
    '%s is translated and keeps every placeholder of the English message',
    (_name, locale) => {
      for (const [key, text] of english.entries) {
        const translated = locale.entries.get(key)

        expect(translated, key).toBeDefined()
        expect(translated, key).not.toBe(text)
        expect(placeholders(translated!), key).toEqual(placeholders(text))
      }
    },
  )
})
