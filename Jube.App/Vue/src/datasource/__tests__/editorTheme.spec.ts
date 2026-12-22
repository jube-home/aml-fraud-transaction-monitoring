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
import { editorLook } from '../editorTheme'

let view: EditorView | undefined

afterEach(() => {
  view?.destroy()
  view = undefined
})

describe('editorLook', () => {
  it('is a highlighter and a theme, ready to add to an editor', () => {
    expect(editorLook()).toHaveLength(2)
  })

  it('builds an editor that takes the theme classes from the application palette', () => {
    const parent = document.createElement('div')

    document.body.append(parent)
    view = new EditorView({
      state: EditorState.create({ doc: 'select 1', extensions: editorLook() }),
      parent,
    })

    expect(view.dom.classList.contains('cm-editor')).toBe(true)
    expect([...view.dom.classList].some((name) => name.startsWith('ͼ'))).toBe(true)
    expect(view.state.doc.toString()).toBe('select 1')

    parent.remove()
  })

  it('paints the active line and the selection see-through, so a selection on the cursor line shows', () => {
    const parent = document.createElement('div')

    document.body.append(parent)
    view = new EditorView({
      state: EditorState.create({ doc: 'select 1', extensions: editorLook() }),
      parent,
    })

    const sheets = [...(document.adoptedStyleSheets ?? []), ...document.styleSheets]
    const scope = [...view.dom.classList].filter((name) => name.startsWith('ͼ'))
    const rules = sheets
      .flatMap((sheet) => [...sheet.cssRules])
      .filter((rule): rule is CSSStyleRule => 'selectorText' in rule)
      .filter((rule) => scope.some((name) => rule.selectorText.includes(name)))
    const backgroundOf = (selector: string) =>
      rules
        .filter((rule) => rule.selectorText.endsWith(selector))
        .map((rule) => rule.style.backgroundColor)
        .filter((colour) => colour.includes('--color-'))

    expect(backgroundOf('.cm-activeLine')).toHaveLength(1)
    expect(backgroundOf('.cm-activeLine')[0]).toContain('transparent')
    expect(backgroundOf('.cm-selectionLayer .cm-selectionBackground')).toHaveLength(2)

    for (const colour of backgroundOf('.cm-selectionLayer .cm-selectionBackground')) {
      expect(colour).toContain('transparent')
    }

    parent.remove()
  })

  it('gives each call its own extensions so editors do not share state', () => {
    expect(editorLook()).not.toBe(editorLook())
  })
})
