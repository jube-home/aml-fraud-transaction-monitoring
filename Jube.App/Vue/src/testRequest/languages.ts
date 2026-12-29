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

import {
  HighlightStyle,
  StreamLanguage,
  foldService,
  syntaxHighlighting,
  type StreamParser,
  type StringStream,
} from '@codemirror/language'
import type { EditorState, Extension } from '@codemirror/state'
import { tags } from '@lezer/highlight'
import { shell } from '@codemirror/legacy-modes/mode/shell'
import { xml } from '@codemirror/legacy-modes/mode/xml'

export type CodeLanguage = 'json' | 'xml' | 'http' | 'shell' | 'text'

type Phase = 'start' | 'headers' | 'body'
type Body = 'json' | 'xml'

interface HttpState {
  phase: Phase
  value: boolean
  body: Body | null
  inner: unknown
}

interface JsonState {
  depth: number
}

export const jsonBody: StreamParser<JsonState> = {
  name: 'json-body',
  startState: () => ({ depth: 0 }),
  token(stream, state) {
    if (stream.eatSpace()) return null

    if (stream.match(/^"(?:[^"\\]|\\.)*"?/))
      return stream.match(/^\s*:/, false) ? 'propertyName' : 'string'

    if (stream.match(/^-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?/)) return 'number'
    if (stream.match(/^(?:true|false|null)\b/)) return 'atom'

    const character = stream.next()

    if (character === '{' || character === '[') state.depth += 1
    if (character === '}' || character === ']') state.depth = Math.max(state.depth - 1, 0)

    return character === ':' || character === ',' ? 'punctuation' : null
  },
  indent: (state, textAfter, context) =>
    Math.max(state.depth - (/^\s*[}\]]/.test(textAfter) ? 1 : 0), 0) * context.unit,
  languageData: { closeBrackets: { brackets: ['[', '{', '"'] }, indentOnInput: /^\s*[}\]]$/ },
}

const bodies: Record<Body, StreamParser<unknown>> = {
  json: jsonBody as StreamParser<unknown>,
  xml: xml as StreamParser<unknown>,
}

function copied(state: unknown): unknown {
  if (state === null || typeof state !== 'object') return state

  const next: Record<string, unknown> = { ...(state as Record<string, unknown>) }

  for (const [name, value] of Object.entries(next)) {
    if (Array.isArray(value)) next[name] = [...value]
  }

  return next
}

function startLine(stream: StringStream): string | null {
  if (stream.eatSpace()) return null
  if (stream.match(/^HTTP\/\d(?:\.\d)?/)) return 'meta'
  if (stream.match(/^[1-3]\d\d\b/)) return 'number'
  if (stream.match(/^[45]\d\d\b/)) return 'invalid'
  if (stream.match(/^(?:GET|POST|PUT|PATCH|DELETE|HEAD|OPTIONS)\b/)) return 'keyword'
  if (stream.match(/^(?:https?:\/\/|\/)\S*/)) return 'url'

  stream.eatWhile(/\S/)

  return null
}

function headerLine(stream: StringStream, state: HttpState): string | null {
  if (!state.value) {
    state.value = true

    if (stream.match(/^[^:\s]+(?=:)/)) return 'propertyName'
  }

  if (stream.eat(':')) return 'punctuation'

  stream.skipToEnd()

  return 'string'
}

export const httpMessage: StreamParser<HttpState> = {
  name: 'http-message',
  startState: () => ({ phase: 'start', value: false, body: null, inner: null }),
  copyState: (state) => ({ ...state, inner: copied(state.inner) }),
  token(stream, state) {
    if (state.phase === 'body') {
      if (state.body === null) {
        state.body = stream.string.trimStart().startsWith('<') ? 'xml' : 'json'
        state.inner = bodies[state.body].startState?.(2) ?? null
      }

      return bodies[state.body].token(stream, state.inner)
    }

    if (stream.sol()) state.value = false

    const colour = state.phase === 'start' ? startLine(stream) : headerLine(stream, state)

    if (stream.eol() && state.phase === 'start') state.phase = 'headers'

    return colour
  },
  blankLine(state, indentUnit) {
    if (state.phase !== 'body') state.phase = 'body'
    else if (state.body !== null) bodies[state.body].blankLine?.(state.inner, indentUnit)
  },
}

const wire = HighlightStyle.define([
  { tag: tags.keyword, color: 'var(--color-code-language)', fontWeight: '600' },
  { tag: [tags.atom, tags.bool, tags.null], color: 'var(--color-code-language)' },
  { tag: [tags.tagName, tags.angleBracket], color: 'var(--color-code-language)' },
  { tag: [tags.number, tags.url], color: 'var(--color-code-method)' },
  { tag: [tags.string, tags.attributeValue], color: 'var(--color-code-literal)' },
  {
    tag: [tags.propertyName, tags.attributeName, tags.standard(tags.variableName)],
    color: 'var(--color-code-data)',
  },
  { tag: [tags.meta, tags.comment, tags.punctuation], color: 'var(--color-code-comment)' },
  { tag: tags.invalid, color: 'var(--color-error)', fontWeight: '600' },
])

const parsers: Record<Exclude<CodeLanguage, 'text'>, StreamParser<unknown>> = {
  json: jsonBody as StreamParser<unknown>,
  xml: xml as StreamParser<unknown>,
  http: httpMessage as StreamParser<unknown>,
  shell: shell as StreamParser<unknown>,
}

export function bodyLanguage(text: string, contentType = ''): CodeLanguage {
  if (text.trim() === '') return /xml/i.test(contentType) ? 'xml' : 'json'

  return text.trimStart().startsWith('<') ? 'xml' : 'json'
}

export function wireLanguage(language: CodeLanguage): Extension[] {
  return language === 'text'
    ? []
    : [StreamLanguage.define(parsers[language]), syntaxHighlighting(wire)]
}

export const longMemberLines = 10

export interface FoldRange {
  from: number
  to: number
}

function indentOf(text: string): number {
  return text.length - text.trimStart().length
}

export function memberFold(state: EditorState, lineNumber: number): FoldRange | null {
  const opener = state.doc.line(lineNumber)
  const indent = indentOf(opener.text)

  if (!/(?:[{[]|<[^!?/][^>]*[^/]>|<[^!?/>]>)$/.test(opener.text) || /<\//.test(opener.text))
    return null

  for (let number = lineNumber + 1; number <= state.doc.lines; number += 1) {
    const line = state.doc.line(number)

    if (line.text.trim() === '' || indentOf(line.text) > indent) continue

    if (number === lineNumber + 1 || !/^\s*(?:[}\]]|<\/)/.test(line.text)) return null

    return { from: opener.to, to: line.from + indentOf(line.text) }
  }

  return null
}

export function longMembers(state: EditorState, lines = longMemberLines): FoldRange[] {
  const found: FoldRange[] = []

  for (let number = 1; number <= state.doc.lines; number += 1) {
    if (indentOf(state.doc.line(number).text) === 0) continue

    const range = memberFold(state, number)

    if (range && state.doc.lineAt(range.to).number - number - 1 > lines) found.push(range)
  }

  return found
}

export const memberFolding = foldService.of((state, lineStart) =>
  memberFold(state, state.doc.lineAt(lineStart).number),
)
