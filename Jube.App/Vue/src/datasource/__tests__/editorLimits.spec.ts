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

import { describe, expect, it, vi } from 'vitest'
import { EditorState } from '@codemirror/state'
import { editorLimit, maximumEditorCharacters } from '../editorLimits'

describe('editorLimit', () => {
  it('matches the server limit for SQL and template text', () => {
    expect(maximumEditorCharacters).toBe(65536)
  })

  it('accepts a change that stays within the limit', () => {
    const state = EditorState.create({ doc: 'abc', extensions: [editorLimit(undefined, 10)] })
    const next = state.update({ changes: { from: 3, insert: 'defg' } }).state

    expect(next.doc.toString()).toBe('abcdefg')
  })

  it('rejects a paste that would take the document over the limit', () => {
    const state = EditorState.create({ doc: 'abc', extensions: [editorLimit(undefined, 10)] })
    const next = state.update({ changes: { from: 3, insert: 'x'.repeat(20) } }).state

    expect(next.doc.toString()).toBe('abc')
  })

  it('still allows deleting from a document that is already at the limit', () => {
    const state = EditorState.create({
      doc: 'x'.repeat(10),
      extensions: [editorLimit(undefined, 10)],
    })
    const next = state.update({ changes: { from: 0, to: 4 } }).state

    expect(next.doc.length).toBe(6)
  })

  it('lets a document that was loaded over the limit shrink, and refuses to let it grow', () => {
    const state = EditorState.create({
      doc: 'x'.repeat(14),
      extensions: [editorLimit(undefined, 10)],
    })

    expect(state.update({ changes: { from: 0, to: 2 } }).state.doc.length).toBe(12)
    expect(state.update({ changes: { from: 0, to: 1, insert: 'y' } }).state.doc.length).toBe(14)
    expect(state.update({ changes: { from: 0, insert: 'y' } }).state.doc.length).toBe(14)
  })

  it('reports a refused change, and says nothing about an accepted one', async () => {
    const refused = vi.fn()
    const state = EditorState.create({ doc: 'abc', extensions: [editorLimit(refused, 10)] })

    expect(state.update({ changes: { from: 3, insert: 'd' } }).state.doc.length).toBe(4)
    await Promise.resolve()
    expect(refused).not.toHaveBeenCalled()

    expect(state.update({ changes: { from: 3, insert: 'x'.repeat(20) } }).state.doc.length).toBe(3)
    await Promise.resolve()
    expect(refused).toHaveBeenCalled()
  })
})
