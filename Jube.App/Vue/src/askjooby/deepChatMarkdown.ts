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

interface MarkdownToken {
  align?: string
}

type MarkdownRule = (tokens: MarkdownToken[], index: number) => string

interface MarkdownRenderer {
  renderer: { rules: Record<string, MarkdownRule> }
}

interface MarkdownPlugin {
  plugin: (markdown: MarkdownRenderer) => void
}

declare global {
  interface Window {
    remarkable_plugins?: MarkdownPlugin[]
  }
}

const alignments = new Set(['left', 'center', 'right'])

function openCell(tag: string): MarkdownRule {
  return (tokens, index) => {
    const align = tokens[index]?.align

    return align && alignments.has(align) ? `<${tag} class="jooby-align-${align}">` : `<${tag}>`
  }
}

export function alignTableCellsByClass(markdown: MarkdownRenderer): void {
  markdown.renderer.rules.th_open = openCell('th')
  markdown.renderer.rules.td_open = openCell('td')
}

export function installDeepChatMarkdown(): void {
  const plugins = window.remarkable_plugins ?? []

  if (plugins.some((entry) => entry.plugin === alignTableCellsByClass)) return

  window.remarkable_plugins = [...plugins, { plugin: alignTableCellsByClass }]
}
