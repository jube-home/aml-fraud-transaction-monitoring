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

import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

const root = join(import.meta.dirname, '..', '..')
const skipDirectories = new Set(['__tests__', 'node_modules', 'test-support'])

function files(directory: string, extensions: string[]): string[] {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name)

    if (statSync(path).isDirectory()) {
      return skipDirectories.has(name) ? [] : files(path, extensions)
    }

    return extensions.some((extension) => name.endsWith(extension)) ? [path] : []
  })
}

function relative(path: string): string {
  return path.slice(root.length + 1)
}

function template(source: string): string {
  const start = source.indexOf('<template>')

  return start < 0 ? '' : source.slice(start, source.lastIndexOf('</template>'))
}

function matching(paths: string[], pattern: RegExp, part: (text: string) => string): string[] {
  return paths
    .flatMap((path) =>
      [...part(readFileSync(path, 'utf8')).matchAll(pattern)].map(
        (match) => `${relative(path)}: ${match[0].trim()}`,
      ),
    )
    .sort()
}

const staticStyleAttribute = /(?<![:\w-])style\s*=\s*["']/g
const styleElementCreation = /createElement(?:NS)?\([^)]*['"`]style['"`]\s*\)/g
const styleAttributeWrite = /setAttribute(?:NS)?\([^)]*['"`]style['"`]\s*,/g
const styleInMarkup = /<style[\s>]|\sstyle=\\?["'`]/g

describe('no inline style that the content security policy would block', () => {
  const sources = files(join(root, 'src'), ['.ts', '.vue'])
  const scripts = sources.filter((path) => path.endsWith('.ts'))
  const components = sources.filter((path) => path.endsWith('.vue'))

  it('no component template carries a static style attribute', () => {
    expect(matching(components, staticStyleAttribute, template)).toEqual([])
  })

  it('the client shell carries no style element and no style attribute', () => {
    const shell = readFileSync(join(root, 'index.html'), 'utf8')

    expect(shell.match(/<style[\s>]/g) ?? []).toEqual([])
    expect(shell.match(staticStyleAttribute) ?? []).toEqual([])
    expect(shell).toMatch(/<link rel="stylesheet" href="\/src\/assets\/boot\.css"\/>/)
  })

  it('no source creates a style element or writes a style attribute', () => {
    expect(matching(sources, styleElementCreation, (text) => text)).toEqual([])
    expect(matching(sources, styleAttributeWrite, (text) => text)).toEqual([])
  })

  it('no source builds markup that carries a style element or a style attribute', () => {
    expect(matching(scripts, styleInMarkup, (text) => text)).toEqual([])
  })

  it('stylesheets built at run time are constructed and adopted', () => {
    const chart = readFileSync(join(root, 'src', 'datasource', 'chartStylesheet.ts'), 'utf8')
    const preview = readFileSync(join(root, 'src', 'components', 'previewDocument.ts'), 'utf8')

    expect(chart).toContain('new CSSStyleSheet()')
    expect(chart).toContain('document.adoptedStyleSheets')
    expect(preview).toContain('new view.CSSStyleSheet()')
    expect(preview).toContain('adoptedStyleSheets')
  })

  it('CodeMirror style modules are adopted, never written into a style element', () => {
    const styleMod = readFileSync(
      join(root, 'node_modules', 'style-mod', 'src', 'style-mod.js'),
      'utf8',
    )
    const config = readFileSync(join(root, 'vite.config.ts'), 'utf8')

    expect(styleMod.split('!root.head && root.adoptedStyleSheets')).toHaveLength(2)
    expect(config).toMatch(/plugins:\s*\[[\s\S]*adoptedStyleModules\(\)/)
  })
})
