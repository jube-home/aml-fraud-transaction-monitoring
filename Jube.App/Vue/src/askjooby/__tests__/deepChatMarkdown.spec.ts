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

import { afterEach, describe, expect, it } from 'vitest'
import { alignTableCellsByClass, installDeepChatMarkdown } from '../deepChatMarkdown'

afterEach(() => {
  delete window.remarkable_plugins
})

function renderer() {
  const markdown = {
    renderer: {
      rules: {} as Record<string, (tokens: { align?: string }[], index: number) => string>,
    },
  }

  alignTableCellsByClass(markdown)

  return markdown.renderer.rules
}

describe('deep-chat markdown', () => {
  it('aligns table cells with a class instead of a style attribute', () => {
    const rules = renderer()

    expect(rules.th_open!([{ align: 'center' }], 0)).toBe('<th class="jooby-align-center">')
    expect(rules.td_open!([{ align: 'right' }], 0)).toBe('<td class="jooby-align-right">')
    expect(rules.td_open!([{}], 0)).toBe('<td>')
  })

  it('never writes an alignment it does not know into the markup', () => {
    expect(renderer().td_open!([{ align: '"><img src=x>' }], 0)).toBe('<td>')
  })

  it('registers the plugin with deep-chat once', () => {
    installDeepChatMarkdown()
    installDeepChatMarkdown()

    expect(window.remarkable_plugins).toHaveLength(1)
    expect(window.remarkable_plugins![0]!.plugin).toBe(alignTableCellsByClass)
  })
})
