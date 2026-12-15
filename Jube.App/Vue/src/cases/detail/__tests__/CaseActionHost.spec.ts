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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { activeCommands } from '../../../hotkeys/commands'
import { handleKeydown } from '../../../hotkeys/dispatcher'
import {
  installDialogStubs,
  settle,
  type Harness,
  type stubApi,
} from '../../checklist/__tests__/support'
import { mountActions } from './caseActionsSupport'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(props: Record<string, unknown> = {}): Promise<Harness> {
  const mounted = await mountActions(props)

  harness = mounted.harness
  stub = mounted.stub

  return harness
}

function isOpen(testid: string): boolean {
  return harness!.byTestId(testid)?.hasAttribute('open') ?? false
}

function press(key: string): void {
  handleKeydown(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }))
}

describe('CaseActionHost', () => {
  it('holds one lightbox of each kind however the page is laid out', async () => {
    await mount()

    expect(harness!.root.querySelectorAll('[data-testid="case-note-dialog"]')).toHaveLength(1)
    expect(harness!.root.querySelectorAll('[data-testid="case-research-dialog"]')).toHaveLength(1)
    expect(harness!.root.querySelectorAll('[data-testid="case-decide"]')).toHaveLength(1)
  })

  it('opens one lightbox at a time and replaces the open one', async () => {
    await mount()

    harness!.byTestId('case-decide-tab-note')!.click()
    await settle()

    expect(isOpen('case-note-dialog')).toBe(true)
    expect(isOpen('case-research-dialog')).toBe(false)

    harness!.byTestId('case-decide-tab-research')!.click()
    await settle()

    expect(isOpen('case-note-dialog')).toBe(false)
    expect(isOpen('case-research-dialog')).toBe(true)
  })

  it('closes on Escape', async () => {
    await mount()

    harness!.byTestId('case-decide-tab-note')!.click()
    await settle()

    harness!
      .byTestId('case-note-dialog')!
      .dispatchEvent(new Event('cancel', { cancelable: true, bubbles: false }))
    await settle()

    expect(isOpen('case-note-dialog')).toBe(false)
  })

  it('lets the pane be hidden without losing the lightboxes', async () => {
    await mount({ showDecide: false })

    expect(harness!.byTestId('case-decide')).toBeNull()
    expect(harness!.byTestId('case-note-dialog')).not.toBeNull()
    expect(harness!.byTestId('case-research-dialog')).not.toBeNull()
  })
})

describe('CaseActionHost keys and commands with the pane hidden', () => {
  it('opens the note lightbox from its key', async () => {
    await mount({ showDecide: false })

    press('n')
    await settle()

    expect(isOpen('case-note-dialog')).toBe(true)
  })

  it('opens the research lightbox from its palette command', async () => {
    await mount({ showDecide: false })

    activeCommands()
      .find((command) => command.id === 'decide.research')!
      .run()
    await settle()

    expect(isOpen('case-research-dialog')).toBe(true)
  })

  it('registers the same commands with the pane shown and hidden', async () => {
    await mount()

    const shown = activeCommands()
      .map((command) => command.id)
      .filter((id) => id.startsWith('decide.'))
      .sort()

    harness!.unmount()
    stub!.restore()
    await mount({ showDecide: false })

    const hidden = activeCommands()
      .map((command) => command.id)
      .filter((id) => id.startsWith('decide.'))
      .sort()

    expect(hidden).toEqual(shown)
    expect(hidden).toContain('decide.note')
  })
})
