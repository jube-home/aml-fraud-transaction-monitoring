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

export interface FindToken {
  start: number
  end: number
  text: string
}

export function tokenAt(text: string, caret: number): FindToken {
  let start = caret
  let end = caret

  while (start > 0 && !/\s/.test(text[start - 1]!)) start--
  while (end < text.length && !/\s/.test(text[end]!)) end++

  return { start, end, text: text.slice(start, end) }
}

export function suggest(names: string[], token: string, limit = 8): string[] {
  const wanted = token.toLowerCase()

  if (wanted === '' || /["':=]/.test(wanted)) return []

  const starts = names.filter((name) => name.toLowerCase().startsWith(wanted))
  const contains = names.filter(
    (name) => !name.toLowerCase().startsWith(wanted) && name.toLowerCase().includes(wanted),
  )

  return [...starts, ...contains].filter((name) => name.toLowerCase() !== wanted).slice(0, limit)
}

export function complete(
  text: string,
  caret: number,
  name: string,
): { text: string; caret: number } {
  const token = tokenAt(text, caret)
  const inserted = `${name}:`

  return {
    text: text.slice(0, token.start) + inserted + text.slice(token.end),
    caret: token.start + inserted.length,
  }
}

export function canonicalise(text: string, names: string[]): string {
  const byLower = new Map(names.map((name) => [name.toLowerCase(), name]))

  return text
    .split(/(\s+)/)
    .map((part) => {
      const at = part.search(/[:=]/)

      if (at < 1) return part

      const canonical = byLower.get(part.slice(0, at).toLowerCase())

      return canonical === undefined ? part : canonical + part.slice(at)
    })
    .join('')
}
