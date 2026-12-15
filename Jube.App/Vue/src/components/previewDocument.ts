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

import { clean, decorate } from '../datasource/templateForm'

export interface PreviewLook {
  theme: string | null
  dir: string
  lang: string
}

const policy = "default-src 'none'; img-src data:"

let cachedStyles: string | undefined

export function previewBody(template: string): string {
  const parsed = new DOMParser().parseFromString(template, 'text/html')

  clean(parsed.body)
  decorate(parsed.body, 'preview')

  return parsed.body.innerHTML
}

function attribute(name: string, value: string | null): string {
  if (!value) return ''

  return ` ${name}="${value.replaceAll('&', '&amp;').replaceAll('"', '&quot;')}"`
}

export function previewDocument(template: string, look: PreviewLook): string {
  const root = [
    attribute('data-theme', look.theme),
    attribute('dir', look.dir),
    attribute('lang', look.lang),
  ].join('')

  return [
    '<!doctype html>',
    `<html${root}>`,
    '<head>',
    '<meta charset="utf-8">',
    `<meta http-equiv="Content-Security-Policy" content="${policy}">`,
    '</head>',
    `<body class="bg-base-100 p-3 text-base-content">${previewBody(template)}</body>`,
    '</html>',
  ].join('')
}

function rulesOf(sheet: CSSStyleSheet): string[] {
  try {
    return [...sheet.cssRules]
      .map((rule) => rule.cssText)
      .filter((text) => !text.startsWith('@font-face') && !text.startsWith('@import'))
  } catch {
    return []
  }
}

export function hostStyles(): string {
  cachedStyles ??= [...document.styleSheets].flatMap(rulesOf).join('\n')

  return cachedStyles
}

export function adoptHostStyles(frame: HTMLIFrameElement): void {
  const view = frame.contentWindow as (Window & typeof globalThis) | null
  const framed = frame.contentDocument

  if (!view || !framed) return

  const sheet = new view.CSSStyleSheet()

  sheet.replaceSync(hostStyles())
  framed.adoptedStyleSheets = [sheet]
}
