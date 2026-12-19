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

import { readdirSync, readFileSync } from 'node:fs'
import { join, relative } from 'node:path'
import { fileURLToPath } from 'node:url'
import { expect } from '@playwright/test'
import { test } from './fixtures'
import { caseActionHotkeys } from '../src/cases/detail/caseActionKeys'
import { arrive, ledger, stubFor, type DocsSection } from './caseKeyboardLedger'

const askJoobyHotkeys = ['askJooby.conversations', 'askJooby.message', 'askJooby.newConversation']

const source = fileURLToPath(new URL('../src', import.meta.url))
const shortcutsDocs = fileURLToPath(
  new URL('../../../docs/Navigation/KeyboardShortcuts/index.md', import.meta.url),
)
const casesScope = ['cases']
const pagesScope = [
  'pages/CasesPage.vue',
  'pages/CaseDetailPage.vue',
  'suppression/DecideOverridesDialog.vue',
  'components/ConfirmDialog.vue',
  'hotkeys/HotkeyHost.vue',
  'hotkeys/CommandPalette.vue',
]
const administrationOnly = ['cases/ExtractionSourceControl.vue', 'cases/ExtractionSourcePicker.vue']

function sourceFiles(directory: string): string[] {
  return readdirSync(directory, { withFileTypes: true }).flatMap((entry) => {
    const full = join(directory, entry.name)

    if (entry.isDirectory()) return entry.name === '__tests__' ? [] : sourceFiles(full)

    return /\.(vue|ts)$/.test(entry.name) ? [full] : []
  })
}

function read(file: string): string {
  return readFileSync(join(source, file), 'utf8')
}

function sectionCount(): number {
  const ids = /const ids = \[([^\]]+)\]/.exec(read('pages/CaseDetailPage.vue'))![1]!

  return ids.split(',').filter((id) => id.trim() !== '').length
}

function slotCount(): number {
  return /slotNumbers = \[([^\]]+)\]/.exec(read('hotkeys/slots.ts'))![1]!.split(',').length
}

function expand(prefix: string): string[] {
  const numbered = (count: number) =>
    Array.from({ length: count }, (_, index) => `${prefix}${index + 1}`)

  if (prefix === 'case.section.') return numbered(sectionCount())
  if (prefix === 'slot.') return numbered(slotCount())
  if (prefix === 'decide.key.') return caseActionHotkeys.map((key) => `${prefix}${key}`)

  return [`${prefix}*`]
}

function registeredHotkeys(): string[] {
  const sources = sourceFiles(source).map((file) => readFileSync(file, 'utf8'))
  const builders = new Map(
    sources.flatMap((text) =>
      [
        ...text.matchAll(
          /function (\w+)\(\w+: string\): string \{\s*return `([^`$]+)\$\{\w+\}`\s*\}/g,
        ),
      ].map((match) => [match[1]!, match[2]!] as const),
    ),
  )

  return [
    ...new Set(
      sources.flatMap((text) =>
        [
          ...text.matchAll(
            /(?:useHotkey|registerHotkey)\(\{\s*id: (?:'([^']+)'|`([^`$]+)\$\{|(\w+)\()/g,
          ),
        ].flatMap((match) =>
          match[1] ? [match[1]] : expand(match[2] ?? builders.get(match[3]!) ?? `${match[3]}(`),
        ),
      ),
    ),
  ].sort()
}

function scopedFiles(): string[] {
  return [
    ...casesScope.flatMap((folder) =>
      sourceFiles(join(source, folder)).map((file) => relative(source, file)),
    ),
    ...pagesScope,
  ]
    .filter((file) => !administrationOnly.includes(file))
    .sort()
}

function keyHandlers(): string[] {
  return scopedFiles()
    .flatMap((file) => {
      const text = read(file)

      return [
        ...[...text.matchAll(/@(key(?:down|up|press)(?:\.[\w-]+)*)="([^"]+)"/g)].map(
          (match) => `${file}:${match[1]}=${match[2]}`,
        ),
        ...[...text.matchAll(/addEventListener\('(key\w+)',\s*(\w+)/g)].map(
          (match) => `${file}:${match[1]}=${match[2]}`,
        ),
        ...(/useEscapeLayer\(/.test(text) ? [`${file}:useEscapeLayer`] : []),
      ]
    })
    .filter((handler, index, all) => all.indexOf(handler) === index)
    .sort()
}

function keyCaps(): string[] {
  return scopedFiles()
    .flatMap((file) =>
      [...read(file).matchAll(/<HotkeyHint\b[^>]*?\s(?:id|spec)="([^"]+)"/g)].map(
        (match) => `${file}:hint=${match[1]}`,
      ),
    )
    .filter((hint, index, all) => all.indexOf(hint) === index)
    .sort()
}

function documentedKeys(): string[] {
  const headings: Record<string, DocsSection> = {
    '## The Cases list': 'cases',
    '## A case': 'case',
    '### The Decide actions': 'decide',
  }
  let current: DocsSection | null = null
  const found: string[] = []

  for (const line of readFileSync(shortcutsDocs, 'utf8').split('\n')) {
    if (line.startsWith('#')) current = headings[line.trim()] ?? null
    else if (current && /^\|(?!\s*Keys?\s*\||\s*-)/.test(line))
      found.push(`${current}:${line.split('|')[1]!.trim()}`)
  }

  return [...new Set(found)].sort()
}

const covered = (pick: (entry: (typeof ledger)[number]) => string[] | undefined) =>
  [...new Set(ledger.flatMap((entry) => pick(entry) ?? []))].sort()

test.describe('Keyboard ledger', () => {
  test('every hot key registered in the source has its own journey, with no wildcards', () => {
    expect([...covered((entry) => entry.registry), ...askJoobyHotkeys].sort()).toEqual(
      registeredHotkeys(),
    )
  })

  test('every key handler and Escape layer of the Cases page and the case page has a journey', () => {
    expect(covered((entry) => entry.handlers)).toEqual(keyHandlers())
  })

  test('every key cap a form or a control shows has a journey', () => {
    expect(covered((entry) => entry.hints)).toEqual(keyCaps())
  })

  test('every key the keyboard shortcuts page lists has a journey', () => {
    expect(covered((entry) => entry.docs?.map(([section, keys]) => `${section}:${keys}`))).toEqual(
      documentedKeys(),
    )
  })
})

test.describe('Keyboard on the Cases page and the case page', () => {
  test.use({ viewport: { width: 1600, height: 1000 } })

  for (const entry of ledger) {
    test(entry.title, async ({ page }) => {
      const stubbed = await stubFor(page, entry)
      const sent: string[] = []
      const failures: string[] = []

      page.on('pageerror', (error) => failures.push(error.message))

      page.on('request', (request) => {
        if (request.method() !== 'GET' && new URL(request.url()).pathname.startsWith('/api/'))
          sent.push(new URL(request.url()).pathname)
      })

      await entry.setup?.(page)

      await arrive(page, entry.start)

      await entry.run(page, stubbed, { to: (path) => sent.filter((sentTo) => path.test(sentTo)) })

      expect(failures).toEqual([])
    })
  }
})
