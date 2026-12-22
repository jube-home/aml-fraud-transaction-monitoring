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
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

const root = join(import.meta.dirname, '..', '..')
const skipDirectories = new Set(['__tests__', 'node_modules'])

function files(directory: string, extensions: string[]): string[] {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name)

    if (statSync(path).isDirectory()) {
      return skipDirectories.has(name) ? [] : files(path, extensions)
    }

    return extensions.some((extension) => name.endsWith(extension)) ? [path] : []
  })
}

function relative(path: string): string {
  return path.slice(root.length + 1)
}

const evaluating = [
  /\beval\s*\(/,
  /\(\s*0\s*,\s*eval\s*\)/,
  /\bnew\s+Function\s*\(/,
  /(?<![\w.$])Function\s*\(/,
  /\bset(?:Timeout|Interval)\s*\(\s*['"`]/,
]

function offenders(paths: string[]): string[] {
  return paths
    .filter((path) => {
      const text = readFileSync(path, 'utf8')

      return evaluating.some((pattern) => pattern.test(text))
    })
    .map(relative)
}

function functionTypedDeepChatAttributes(): string[] {
  const source = readFileSync(
    join(root, 'node_modules', 'deep-chat', 'dist', 'deepChat.js'),
    'utf8',
  )

  return [...source.matchAll(/\[P\("function"\)\],\s*\w+\.prototype,\s*"(\w+)"/g)].map((match) =>
    match[1]!.toLowerCase(),
  )
}

function attributeName(raw: string): string {
  return raw
    .replace(/^(?:v-bind:|:|v-on:|@)/, '')
    .replace(/\..*$/, '')
    .replace(/-/g, '')
    .toLowerCase()
}

describe('no evaluation of strings as code', () => {
  it('the application source never evaluates a string as code', () => {
    expect(offenders(files(join(root, 'src'), ['.ts', '.vue', '.js', '.mjs']))).toEqual([])
  })

  it('no script the application ships from public evaluates a string as code', () => {
    const shipped = files(join(root, 'public'), ['.js', '.mjs'])

    expect(shipped.map(relative)).toContain(
      join('public', 'vendor', 'query-builder', 'query-builder.standalone.min.js'),
    )
    expect(offenders(shipped)).toEqual([])
  })

  it('the client shell loads no inline script and no script from another origin', () => {
    const shell = readFileSync(join(root, 'index.html'), 'utf8')

    expect(shell.match(/<script(?![^>]*\bsrc=)[^>]*>/g) ?? []).toEqual([])
    expect(shell.match(/<script[^>]*\bsrc=["']?(?:https?:)?\/\//g) ?? []).toEqual([])
  })

  it('no deep-chat attribute that deep-chat would compile with new Function is ever set as an attribute', () => {
    const forbidden = functionTypedDeepChatAttributes()

    expect(forbidden).toEqual(
      expect.arrayContaining(['requestinterceptor', 'responseinterceptor', 'onmessage']),
    )

    const sources = files(join(root, 'src'), ['.ts', '.vue'])
    const found: string[] = []

    for (const path of sources) {
      const text = readFileSync(path, 'utf8')

      for (const tag of text.matchAll(/<deep-chat\b([^>]*)>/g)) {
        for (const attribute of tag[1]!.matchAll(/([@:\w.-]+)(?==|\s|$)/g)) {
          if (forbidden.includes(attributeName(attribute[1]!))) {
            found.push(`${relative(path)}: ${attribute[1]}`)
          }
        }
      }

      for (const call of text.matchAll(/setAttribute(?:NS\([^,]+,|\()\s*['"`]([\w-]+)['"`]/g)) {
        if (forbidden.includes(attributeName(call[1]!))) {
          found.push(`${relative(path)}: setAttribute ${call[1]}`)
        }
      }
    }

    expect(found).toEqual([])
  })
})
