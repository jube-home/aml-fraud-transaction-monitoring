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

import type { Text } from '@codemirror/state'
import type { ErrorSpan, ParseResult } from '../types'

export interface ServerRange {
  from: number
  to: number
  message: string
  code?: string | null
}

export function serverRanges(doc: Text, errors: ErrorSpan[]): ServerRange[] {
  return errors.map((error) => {
    const lineNumber = Number.isFinite(error.line) ? error.line + 1 : 1
    const line = doc.line(Math.min(Math.max(lineNumber, 1), doc.lines))
    const located =
      typeof error.column === 'number' && error.column >= 0 && error.column < line.length

    if (!located) return { from: line.from, to: line.to, message: error.message, code: error.code }

    const from = line.from + error.column!
    const end = typeof error.endColumn === 'number' ? error.endColumn : error.column! + 1
    const to = Math.min(line.from + Math.max(end, error.column! + 1), line.to)

    return { from, to, message: error.message, code: error.code }
  })
}

export function compiledCleanly(result: ParseResult): boolean {
  return result.message === 'Compiled' && (result.errorSpans ?? []).length === 0
}

export function spansOf(result: ParseResult, fallback: string): ErrorSpan[] {
  const spans = result.errorSpans ?? []

  if (spans.length > 0 || compiledCleanly(result)) return spans

  return [{ start: 0, length: 0, line: 0, message: result.message || fallback }]
}
