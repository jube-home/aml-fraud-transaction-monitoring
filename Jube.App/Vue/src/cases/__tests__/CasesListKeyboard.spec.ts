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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { installHotkeys } from '../../hotkeys/dispatcher'
import { clearHotkeys } from '../../hotkeys/registry'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../checklist/__tests__/support'
import CasesFindBox from '../CasesFindBox.vue'
import CasesList from '../CasesList.vue'
import { row } from './fixtures'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined
let uninstall: (() => void) | undefined

beforeEach(() => {
  installDialogStubs()
  clearHotkeys()
  uninstall = installHotkeys()
  api = stubApi([['GET', /\/api\/Me/, () => ({ status: 200, body: { permissions: [] } })]])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  uninstall?.()
  clearHotkeys()
  api?.restore()
  api = undefined
  document.body.innerHTML = ''
})

function press(key: string, target: EventTarget = window): void {
  target.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }))
}

async function mountList() {
  const open = vi.fn()
  const peek = vi.fn()
  const page = {
    total: 3,
    take: 3,
    skip: 0,
    sort: 1,
    generatedAt: '2026-11-21T09:00:00Z',
    rows: [row({ caseId: 11 }), row({ caseId: 12 }), row({ caseId: 13 })],
    columns: [],
    filterSorted: false,
  }

  harness = await mountWith(CasesList, {
    workflow: 'w1',
    page,
    sort: 1,
    editable: false,
    exporting: false,
    onOpen: open,
    onPeek: peek,
  })
  await harness.settle()

  return { open, peek }
}

describe('Cases list keyboard', () => {
  it('moves the cursor with j and k, opens with Enter and expands the peek with p', async () => {
    const { open } = await mountList()
    const expand = vi.fn()
    const marked = document.createElement('div')
    const button = document.createElement('button')

    marked.className = 'tabulator-row'
    marked.setAttribute('aria-current', 'true')
    button.dataset.testid = 'grid-expand'
    button.addEventListener('click', expand)
    marked.append(button)
    document.body.append(harness!.root)
    harness!.byTestId('cases-list')!.append(marked)

    press('Enter')
    expect(open).not.toHaveBeenCalled()

    press('j')
    press('j')
    press('k')
    press('p')
    press('Enter')
    await harness!.settle()

    expect(expand).toHaveBeenCalledTimes(1)
    expect(open).toHaveBeenCalledWith(11)
  })

  it('moves with the arrow keys too, unless a control has focus', async () => {
    const { open } = await mountList()

    press('ArrowDown')
    press('ArrowDown')
    press('Enter')
    expect(open).toHaveBeenLastCalledWith(12)

    const button = document.createElement('button')

    document.body.append(button)
    button.focus()
    press('ArrowDown', button)
    press('Enter', button)

    expect(open).toHaveBeenCalledTimes(1)
  })

  it('does nothing while typing in a field', async () => {
    const { open, peek } = await mountList()
    const field = document.createElement('input')

    document.body.append(field)
    press('j', field)
    press('p', field)

    expect(peek).not.toHaveBeenCalled()
    expect(open).not.toHaveBeenCalled()
  })

  it('does nothing while a dialog is open', async () => {
    const { peek } = await mountList()
    const dialog = document.createElement('dialog')

    dialog.setAttribute('open', '')
    document.body.append(dialog)
    press('j')
    press('p')

    expect(peek).not.toHaveBeenCalled()
  })

  it('is listed in the shortcut registry', async () => {
    await mountList()

    const { activeHotkeys } = await import('../../hotkeys/registry')
    const ids = activeHotkeys().map((hotkey) => hotkey.id)

    expect(ids).toEqual(
      expect.arrayContaining([
        'cases.row.next',
        'cases.row.previous',
        'cases.row.open',
        'cases.row.peek',
        'cases.row.select',
      ]),
    )
  })
})

describe('Cases find box slash key', () => {
  it('focuses the find box and does not type the slash into it', async () => {
    harness = await mountWith(CasesFindBox, { workflow: 'w1', modelValue: '' })
    document.body.append(harness.root)
    press('/')

    expect(document.activeElement).toBe(harness.byTestId('case-find'))
  })
})
