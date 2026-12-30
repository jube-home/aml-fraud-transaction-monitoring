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

import { EditorState } from '@codemirror/state'
import { EditorView } from '@codemirror/view'
import { afterEach, describe, expect, it } from 'vitest'
import {
  bodyLanguage,
  longMembers,
  memberFold,
  wireLanguage,
  type CodeLanguage,
} from '../languages'

let view: EditorView | undefined

afterEach(() => {
  view?.destroy()
  view = undefined
})

function coloured(doc: string, language: CodeLanguage): string[] {
  const parent = document.createElement('div')

  document.body.append(parent)
  view = new EditorView({
    state: EditorState.create({ doc, extensions: wireLanguage(language) }),
    parent,
  })

  const pieces = [...view.dom.querySelectorAll('.cm-line span')].map((span) => span.textContent!)

  parent.remove()

  return pieces
}

describe('bodyLanguage', () => {
  it.each([
    ['{"a":1}', '', 'json'],
    ['  <a/>', '', 'xml'],
    ['', 'application/xml', 'xml'],
    ['', 'application/json', 'json'],
  ])('reads %j sent as %j as %s', (text, contentType, language) => {
    expect(bodyLanguage(text, contentType)).toBe(language)
  })
})

describe('wireLanguage', () => {
  it('colours the keys, strings and numbers of JSON', () => {
    const pieces = coloured('{"TxnId": "1", "Amount": 2.5, "Held": true}', 'json')

    expect(pieces).toEqual(expect.arrayContaining(['"TxnId"', '"1"', '2.5', 'true']))
  })

  it('colours the tags of XML', () => {
    expect(coloured('<Txn id="1">a</Txn>', 'xml')).toEqual(
      expect.arrayContaining(['Txn', 'id', '"1"']),
    )
  })

  it('colours the request line and the headers of raw HTTP, then the body as JSON', () => {
    const pieces = coloured(
      'POST http://host/api/Invoke HTTP/1.1\nContent-Type: application/json\n\n{"TxnId": "1"}',
      'http',
    )

    expect(pieces).toEqual(
      expect.arrayContaining([
        'POST',
        'http://host/api/Invoke',
        'HTTP/1.1',
        'Content-Type',
        ' application/json',
        '"TxnId"',
      ]),
    )
  })

  it('colours a status line and a body of XML', () => {
    const pieces = coloured('HTTP/1.1 403 Forbidden\ncontent-type: text/xml\n\n<a>b</a>', 'http')

    expect(pieces).toEqual(expect.arrayContaining(['HTTP/1.1', '403', 'content-type', 'a']))
  })

  it('colours the strings of a curl command and leaves plain text alone', () => {
    expect(coloured("curl -i -X POST 'http://host'", 'shell')).toContain("'http://host'")
    expect(coloured('plain', 'text')).toEqual([])
  })
})

describe('folding', () => {
  const member = (lines: number) =>
    Object.fromEntries(Array.from({ length: lines }, (_, i) => [`k${i}`, i]))
  const state = (doc: string) => EditorState.create({ doc })

  it('folds a JSON member from its opening brace to its closing one', () => {
    const doc = state(JSON.stringify({ a: { b: 1 } }, null, 2))

    const range = memberFold(doc, 2)!

    expect(doc.sliceDoc(0, range.from) + '…' + doc.sliceDoc(range.to)).toBe('{\n  "a": {…}\n}')
  })

  it('starts folded only the members over ten lines, never the root', () => {
    const doc = state(JSON.stringify({ ten: member(10), eleven: member(11), list: [1] }, null, 2))

    expect(longMembers(doc).map((range) => doc.doc.lineAt(range.from).text.trim())).toEqual([
      '"eleven": {',
    ])
  })

  it('folds an XML element by its indentation', () => {
    const inner = Array.from({ length: 11 }, (_, i) => `    <k${i}>1</k${i}>`)
    const doc = state(['<a>', '  <b id="1">', ...inner, '  </b>', '  <c/>', '</a>'].join('\n'))

    expect(longMembers(doc)).toHaveLength(1)
    expect(memberFold(doc, 3)).toBeNull()
  })
})
