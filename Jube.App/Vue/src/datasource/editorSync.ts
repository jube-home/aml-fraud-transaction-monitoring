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

import { Compartment, EditorState, Transaction, type Extension } from '@codemirror/state'
import type { EditorView } from '@codemirror/view'

export interface ReadOnlyGate {
  extension: Extension

  set(view: EditorView, readOnly: boolean): void
}

export function readOnlyGate(readOnly: boolean, editing: () => Extension = () => []): ReadOnlyGate {
  const gate = new Compartment()
  const content = (value: boolean): Extension =>
    value ? EditorState.readOnly.of(true) : [EditorState.readOnly.of(false), editing()]

  return {
    extension: gate.of(content(readOnly)),
    set(view, value) {
      if (view.state.readOnly !== value)
        view.dispatch({ effects: gate.reconfigure(content(value)) })
    },
  }
}

export function replaceDocument(view: EditorView, value: string, addToHistory = true): void {
  if (value === view.state.doc.toString()) return

  const { anchor, head } = view.state.selection.main

  view.dispatch({
    changes: { from: 0, to: view.state.doc.length, insert: value },
    selection: { anchor: Math.min(anchor, value.length), head: Math.min(head, value.length) },
    annotations: addToHistory ? [] : [Transaction.addToHistory.of(false)],
  })
}
