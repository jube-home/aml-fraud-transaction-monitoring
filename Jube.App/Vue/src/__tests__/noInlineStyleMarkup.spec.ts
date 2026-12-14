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

import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { inlineStyleMarkups, withoutInlineStyleMarkup } from '../../vite.config.deepChat.ts'
import { auxiliaryStyle } from '../askjooby/deepChatTheme'

const root = join(import.meta.dirname, '..', '..')
const deepChatSource = join(root, 'node_modules', 'deep-chat', 'dist', 'deepChat.js')

describe('no markup carrying a style attribute in the chat widget', () => {
  it('recognises markup with a style attribute and passes over the table cells the markdown plugin replaces', () => {
    expect(
      inlineStyleMarkups(
        [
          `e.innerHTML = '<div style="color:red">.</div>'`,
          '"<button style=\\"margin-top: 5px\\" class=\\"a\\">"',
          `"<th" + (t.align ? ' style="text-align:' + t.align + '"' : "") + ">"`,
          'element.style.color = "red"',
        ].join('\n'),
      ),
    ).toHaveLength(2)
  })

  it('deep-chat builds three pieces of markup with a style attribute and the transform leaves none', () => {
    const source = readFileSync(deepChatSource, 'utf8')

    expect(inlineStyleMarkups(source)).toHaveLength(3)

    const transformed = withoutInlineStyleMarkup(source)

    expect(transformed).not.toBeNull()
    expect(inlineStyleMarkups(transformed!)).toEqual([])
    expect(transformed).toContain('e.firstElementChild.style.color = "#00000000"')
    expect(transformed).toContain('<span class="jooby-scroll-arrow">&darr;</span>')
  })

  it('the scroll arrow keeps its size from the style sheet given to the widget', () => {
    expect(auxiliaryStyle).toContain(
      '.jooby-scroll-arrow { font-size: 1.2rem; user-select: none; }',
    )
  })

  it('the transform refuses a deep-chat that no longer carries the markup', () => {
    expect(withoutInlineStyleMarkup('console.error("nothing to replace")')).toBeNull()
  })
})
