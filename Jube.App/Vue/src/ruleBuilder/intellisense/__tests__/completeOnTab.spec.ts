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
import { afterEach, describe, expect, it, vi } from 'vitest'
import { EditorState } from '@codemirror/state'
import { EditorView, keymap } from '@codemirror/view'
import { defaultKeymap, indentWithTab } from '@codemirror/commands'
import {
  autocompletion,
  completionStatus,
  currentCompletions,
  moveCompletionSelection,
  startCompletion,
  type CompletionSource,
} from '@codemirror/autocomplete'
import { ruleIntellisense, type IntellisenseOptions } from '../extension'
import { buildVocabulary } from '../typeResolver'

const options: IntellisenseOptions = {
  getFields: () => [],
  getVocabulary: () => buildVocabulary([]),
  labels: {} as IntellisenseOptions['labels'],
}

const names = ['Payload.Amount', 'Payload.Country']

const source: CompletionSource = (context) => {
  const word = context.matchBefore(/[\w.]*/)!

  return word.from === word.to && !context.explicit
    ? null
    : { from: word.from, options: names.map((label) => ({ label })) }
}

let view: EditorView | undefined

function editor(doc: string): EditorView {
  view = new EditorView({
    parent: document.body,
    state: EditorState.create({
      doc,
      selection: { anchor: doc.length },
      extensions: [
        keymap.of([...defaultKeymap, indentWithTab]),
        autocompletion({ selectOnOpen: false, override: [source], interactionDelay: 0 }),
        ...ruleIntellisense(options),
      ],
    }),
  })

  return view
}

async function opened(target: EditorView): Promise<void> {
  startCompletion(target)
  await vi.waitFor(() => expect(currentCompletions(target.state).length).toBeGreaterThan(0))
}

function press(target: EditorView, key: string, keyCode: number): boolean {
  const event = new KeyboardEvent('keydown', { key, keyCode, bubbles: true, cancelable: true })

  target.contentDOM.dispatchEvent(event)

  return event.defaultPrevented
}

const tab = (target: EditorView) => press(target, 'Tab', 9)
const escape = (target: EditorView) => press(target, 'Escape', 27)

afterEach(() => {
  view?.destroy()
  view = undefined
})

describe('Tab in the rule coder', () => {
  it('accepts the open completion up to and including the delimiter, then lists what follows', async () => {
    const target = editor('Pay')

    await opened(target)
    tab(target)

    expect(target.state.doc.toString()).toBe('Payload.')
    expect(target.state.selection.main.head).toBe(8)
    await vi.waitFor(() => expect(completionStatus(target.state)).toBe('active'))
  })

  it('accepts the highlighted completion in full once no delimiter remains', async () => {
    const target = editor('Payload.')

    await opened(target)
    target.dispatch({ effects: [] })
    moveCompletionSelection(true)(target)
    moveCompletionSelection(true)(target)
    tab(target)

    expect(target.state.doc.toString()).toBe('Payload.Country')
  })

  it('accepts in full when what was typed is not the start of the completion', async () => {
    const target = editor('amo')

    names.splice(0, names.length, 'Payload.Amount')
    await opened(target)
    tab(target)
    names.splice(0, names.length, 'Payload.Amount', 'Payload.Country')

    expect(target.state.doc.toString()).toBe('Payload.Amount')
  })

  it('indents when no completion list is open', () => {
    const target = editor('Return True')

    tab(target)

    expect(target.state.doc.toString()).toBe('  Return True')
  })

  it('lets the keyboard leave the editor with Escape then Tab', () => {
    const target = editor('Return True')

    escape(target)

    expect(tab(target)).toBe(false)
    expect(target.state.doc.toString()).toBe('Return True')
  })
})
