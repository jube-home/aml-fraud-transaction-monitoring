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
import { EditorView, keymap } from '@codemirror/view'
import { afterEach, describe, expect, it } from 'vitest'
import { readOnlyGate, replaceDocument } from '../editorSync'

let view: EditorView | undefined

afterEach(() => {
  view?.destroy()
  view = undefined
})

function mount(doc: string, gate = readOnlyGate(false)) {
  view = new EditorView({
    state: EditorState.create({ doc, extensions: [gate.extension] }),
    parent: document.body,
  })

  return view
}

describe('readOnlyGate', () => {
  it('starts in the state it is given and stays focusable, so read-only text can be selected', () => {
    const editor = mount('abc', readOnlyGate(true))

    expect(editor.state.readOnly).toBe(true)
    expect(editor.contentDOM.getAttribute('contenteditable')).toBe('true')
  })

  it('switches a live editor between read-only and editable without losing its text or selection', () => {
    const gate = readOnlyGate(false)
    const editor = mount('abcdef', gate)

    editor.dispatch({ selection: { anchor: 1, head: 4 } })
    gate.set(editor, true)

    expect(editor.state.readOnly).toBe(true)
    expect(editor.state.doc.toString()).toBe('abcdef')
    expect(editor.state.selection.main.from).toBe(1)
    expect(editor.state.selection.main.to).toBe(4)

    gate.set(editor, false)

    expect(editor.state.readOnly).toBe(false)
  })

  it('holds the editing extensions only while the editor is editable', () => {
    const bound = keymap.of([{ key: 'F9', run: () => true }])
    const gate = readOnlyGate(true, () => bound)
    const editor = mount('abc', gate)
    const bindings = () =>
      editor.state
        .facet(keymap)
        .flat()
        .filter((binding) => binding.key === 'F9')

    expect(bindings()).toHaveLength(0)

    gate.set(editor, false)

    expect(bindings()).toHaveLength(1)

    gate.set(editor, true)

    expect(bindings()).toHaveLength(0)
  })
})

describe('replaceDocument', () => {
  it('leaves the editor alone when the text is already what it holds', () => {
    const editor = mount('abc')
    const before = editor.state

    replaceDocument(editor, 'abc')

    expect(editor.state).toBe(before)
  })

  it('replaces the text and keeps the selection where it was, clamped to the new length', () => {
    const editor = mount('abcdef')

    editor.dispatch({ selection: { anchor: 2, head: 5 } })
    replaceDocument(editor, 'abcdefgh')

    expect(editor.state.doc.toString()).toBe('abcdefgh')
    expect(editor.state.selection.main.anchor).toBe(2)
    expect(editor.state.selection.main.head).toBe(5)

    replaceDocument(editor, 'abc')

    expect(editor.state.selection.main.anchor).toBe(2)
    expect(editor.state.selection.main.head).toBe(3)
  })
})
