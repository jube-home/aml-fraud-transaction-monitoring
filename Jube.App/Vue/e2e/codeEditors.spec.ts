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

import { expect, type Locator, type Page } from '@playwright/test'
import { test } from './fixtures'
import { openEditorHost, stubEditorHost, type HostEditor } from './editorHost'

interface Subject {
  name: string
  editor: HostEditor
  field: string
  host: string
  frame: string
  text: string
}

const subjects: Subject[] = [
  {
    name: 'rule coder',
    editor: 'rule',
    field: 'functionScript',
    host: 'rule-coder',
    frame: 'editor-ruleBuilder',
    text: 'Matched = True',
  },
  {
    name: 'case SQL editor',
    editor: 'caseSql',
    field: 'sql',
    host: 'datasource-sql',
    frame: 'editor-caseSql',
    text: 'select 1 as n',
  },
  {
    name: 'case HTML template editor',
    editor: 'caseTemplate',
    field: 'html',
    host: 'datasource-template',
    frame: 'editor-caseTemplate',
    text: '<b>[@Payload.AccountId@]</b> one',
  },
  {
    name: 'datasource SQL editor',
    editor: 'datasource',
    field: 'command',
    host: 'datasource-sql',
    frame: 'editor-datasource',
    text: 'select region from sales',
  },
]

async function open(page: Page, subject: Subject, values: Record<string, unknown> = {}) {
  await stubEditorHost(page, {
    editor: subject.editor,
    values: { scriptType: 2, ...values },
  })
  await page.route('**/api/VisualisationRegistryDatasource/CheckSql', (route) =>
    route.fulfill({ json: { valid: true, findings: [] } }),
  )
  await page.route('**/api/VisualisationRegistryParameter/**', (route) =>
    route.fulfill({ json: [] }),
  )
  await page.route('**/api/VisualisationRegistryDatasource/ChartKinds', (route) =>
    route.fulfill({ json: [] }),
  )
  await page.route('**/api/VisualisationRegistryDatasource/Introspect', (route) =>
    route.fulfill({
      json: {
        valid: true,
        columns: [],
        error: null,
        errorLine: null,
        errorColumn: null,
        kinds: [],
      },
    }),
  )
  await page.route('**/api/QueryBuilder/Operators', (route) =>
    route.fulfill({
      json: [
        {
          type: 'equal',
          label: 'is equal to',
          group: 'Comparison',
          arguments: [{ name: 'Value', kind: 'value', many: false }],
          applyTo: ['string'],
          template: ' = ?',
        },
      ],
    }),
  )
  await page.route('**/api/Completions/ByEntityAnalysisModelIdParseTypeId**', (route) =>
    route.fulfill({
      json: [
        {
          name: 'Payload.Name',
          value: 'Payload.Name',
          meta: 'Name:string',
          score: 1000,
          dataType: 'string',
          group: 'Payload',
        },
      ],
    }),
  )
  await openEditorHost(page)

  const editor = page.getByTestId(subject.host).first().locator('.cm-editor')

  await expect(editor).toBeVisible()
  await editor.evaluate((node) => node.scrollIntoView({ block: 'center' }))

  return editor
}

const documentOf = (editor: Locator) =>
  editor.evaluate((node) =>
    [...node.querySelectorAll('.cm-line')]
      .map((line) => {
        const copy = line.cloneNode(true) as HTMLElement

        copy.querySelector('.cm-placeholder')?.remove()

        return copy.textContent ?? ''
      })
      .join('\n'),
  )

const selected = (page: Page) => page.evaluate(() => window.getSelection()?.toString() ?? '')

const clipboard = (page: Page) => page.evaluate(() => navigator.clipboard.readText())

function paint(editor: Locator) {
  return editor.evaluate(async (node) => {
    await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)))

    const canvas = document.createElement('canvas').getContext('2d', { willReadFrequently: true })!
    const alpha = (colour: string) => {
      canvas.clearRect(0, 0, 1, 1)
      canvas.fillStyle = colour
      canvas.fillRect(0, 0, 1, 1)

      return canvas.getImageData(0, 0, 1, 1).data[3]! / 255
    }
    const active = node.querySelector('.cm-activeLine')
    const marks = [...node.querySelectorAll('.cm-selectionLayer .cm-selectionBackground')]

    return {
      activeLine: active ? alpha(getComputedStyle(active).backgroundColor) : 0,
      selection: marks.map((mark) => alpha(getComputedStyle(mark).backgroundColor)),
      width: marks.reduce((sum, mark) => sum + mark.getBoundingClientRect().width, 0),
    }
  })
}

async function expectSelectionShows(editor: Locator) {
  const seen = await paint(editor)

  expect(seen.activeLine).toBeLessThan(0.5)
  expect(seen.selection.length).toBeGreaterThan(0)
  expect(Math.min(...seen.selection)).toBeGreaterThan(0.1)
  expect(seen.width).toBeGreaterThan(20)
}

test.use({
  permissions: ['clipboard-read', 'clipboard-write'],
  viewport: { width: 1440, height: 1000 },
})

for (const subject of subjects) {
  test.describe(subject.name, () => {
    test('shows the selection on the line that holds the cursor, in light and dark', async ({
      page,
    }) => {
      const editor = await open(page, subject, { [subject.field]: subject.text })

      await editor.locator('.cm-content').click()
      await page.keyboard.press('ControlOrMeta+a')
      expect(await selected(page)).toBe(subject.text)
      await expectSelectionShows(editor)

      await page.evaluate(() => {
        document.documentElement.dataset.theme = 'jube-dark'
      })
      await expectSelectionShows(editor)

      await page.getByTestId('field-name').click()
      await expectSelectionShows(editor)
    })

    test('selects with the mouse and the keyboard', async ({ page }) => {
      const editor = await open(page, subject, { [subject.field]: `${subject.text}\nsecond line` })
      const first = editor.locator('.cm-line').first()
      const box = (await first.boundingBox())!
      const middle = box.y + box.height / 2

      await page.mouse.move(box.x + 6, middle)
      await page.mouse.down()
      await page.mouse.move(box.x + 60, middle, { steps: 6 })
      await page.mouse.up()
      expect((await selected(page)).length).toBeGreaterThan(3)
      expect(subject.text).toContain(await selected(page))
      await expectSelectionShows(editor)

      await first.click({ clickCount: 3, position: { x: 20, y: box.height / 2 } })
      expect((await selected(page)).trimEnd()).toBe(subject.text)

      await first.click({ position: { x: 6, y: box.height / 2 } })
      await editor
        .locator('.cm-line')
        .nth(1)
        .click({ modifiers: ['Shift'], position: { x: 30, y: box.height / 2 } })
      expect(await selected(page)).toContain('\n')
      await expectSelectionShows(editor)

      await page.keyboard.press('ControlOrMeta+Home')
      await page.keyboard.press('Shift+ArrowRight')
      await page.keyboard.press('Shift+ArrowRight')
      expect(await selected(page)).toBe(subject.text.slice(0, 2))

      await first.dblclick({ position: { x: 20, y: box.height / 2 } })
      expect((await selected(page)).trim().length).toBeGreaterThan(0)
      expect(subject.text).toContain((await selected(page)).trim())
    })

    test('copies, cuts, pastes and undoes through the clipboard', async ({ page }) => {
      const editor = await open(page, subject, { [subject.field]: subject.text })

      await editor.locator('.cm-content').click()
      await page.keyboard.press('ControlOrMeta+a')
      await page.keyboard.press('ControlOrMeta+c')
      expect(await clipboard(page)).toBe(subject.text)

      await page.evaluate(() => navigator.clipboard.writeText(''))
      await page.keyboard.press('ControlOrMeta+x')
      expect(await clipboard(page)).toBe(subject.text)
      expect(await documentOf(editor)).toBe('')

      await page.keyboard.press('ControlOrMeta+v')
      expect(await documentOf(editor)).toBe(subject.text)

      await page.keyboard.press('ControlOrMeta+z')
      expect(await documentOf(editor)).toBe('')
      await page.keyboard.press('ControlOrMeta+z')
      expect(await documentOf(editor)).toBe(subject.text)
    })

    test('keeps every keystroke and the cursor while the form echoes the value back', async ({
      page,
    }) => {
      const editor = await open(page, subject, { [subject.field]: 'ab' })

      await editor.locator('.cm-content').click()
      await page.keyboard.press('ControlOrMeta+Home')
      await page.keyboard.press('ArrowRight')
      await page.keyboard.type('0123456789', { delay: 0 })
      expect(await documentOf(editor)).toBe('a0123456789b')

      await page.keyboard.type('x')
      expect(await documentOf(editor)).toBe('a0123456789xb')
    })

    test('lets a locked record be selected and copied but not changed', async ({ page }) => {
      const editor = await open(page, subject, { [subject.field]: subject.text, locked: true })

      await expect(page.getByTestId(subject.frame)).not.toHaveAttribute('inert')

      await editor.locator('.cm-content').click()
      await expect(editor).toContainClass('cm-focused')
      await page.keyboard.press('ControlOrMeta+a')
      expect(await selected(page)).toBe(subject.text)
      await expectSelectionShows(editor)

      await page.keyboard.press('ControlOrMeta+c')
      expect(await clipboard(page)).toBe(subject.text)

      await page.keyboard.press('ControlOrMeta+x')
      await page.keyboard.type('zz')
      await page.keyboard.press('Enter')
      await page.keyboard.press('Backspace')
      await page.keyboard.press('ControlOrMeta+v')
      expect(await documentOf(editor)).toBe(subject.text)

      const box = (await editor.locator('.cm-line').first().boundingBox())!

      await page.mouse.move(box.x + 6, box.y + box.height / 2)
      await page.mouse.down()
      await page.mouse.move(box.x + 60, box.y + box.height / 2, { steps: 6 })
      await page.mouse.up()
      expect((await selected(page)).length).toBeGreaterThan(3)
      await expectSelectionShows(editor)
    })
  })
}
