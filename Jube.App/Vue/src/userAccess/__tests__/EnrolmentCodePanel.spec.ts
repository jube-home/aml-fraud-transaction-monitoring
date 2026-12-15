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
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { handleKeydown } from '../../hotkeys/dispatcher'
import { useToastStore } from '../../stores/toasts'
import EnrolmentCodePanel from '../EnrolmentCodePanel.vue'

let harness: Harness | undefined
let launcher: HTMLButtonElement | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  launcher?.remove()
  launcher = undefined
  vi.unstubAllGlobals()
})

const props = {
  userName: 'Ada',
  enrolmentCode: 'ABCD-1234',
  returnTo: '[data-testid="launcher"]',
}

const escape = () => handleKeydown(new KeyboardEvent('keydown', { key: 'Escape' }))

describe('EnrolmentCodePanel', () => {
  it('shows the code for the user inline, read only, with focus on it', async () => {
    harness = await mountWith(EnrolmentCodePanel, props)

    const panel = harness.byTestId('enrolment-code-panel')!
    const value = harness.byTestId('enrolment-code-value') as HTMLInputElement

    expect(panel.tagName).toBe('SECTION')
    expect(panel.closest('dialog')).toBeNull()
    expect(panel.textContent).toContain('Give Ada this enrolment code')
    expect(value.value).toBe('ABCD-1234')
    expect(value.readOnly).toBe(true)
    expect(document.activeElement).toBe(value)
  })

  it('closes only from the done button, and escape moves focus to it instead', async () => {
    harness = await mountWith(EnrolmentCodePanel, props, ['close'])

    escape()
    await harness.settle()

    expect(harness.mounted.emitted.close ?? []).toHaveLength(0)
    expect(document.activeElement).toBe(harness.byTestId('enrolment-code-done'))

    harness.byTestId('enrolment-code-done')!.click()

    expect(harness.mounted.emitted.close).toHaveLength(1)
  })

  it('returns focus to the launcher when it goes', async () => {
    launcher = document.createElement('button')
    launcher.dataset.testid = 'launcher'
    document.body.append(launcher)
    harness = await mountWith(EnrolmentCodePanel, props)

    harness.unmount()
    harness = undefined
    await new Promise((resolve) => setTimeout(resolve, 0))

    expect(document.activeElement).toBe(launcher)
  })

  it('copies the code to the clipboard and says so', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined)

    vi.stubGlobal('navigator', { clipboard: { writeText } })
    harness = await mountWith(EnrolmentCodePanel, props)

    harness.byTestId('enrolment-code-copy')!.click()
    await harness.settle()

    expect(writeText).toHaveBeenCalledExactlyOnceWith('ABCD-1234')
    expect(harness.byTestId('enrolment-code-copy')!.textContent!.trim()).toBe('Copied')
    expect(useToastStore(harness.pinia).items.map((toast) => [toast.kind, toast.text])).toEqual([
      ['success', 'Copied'],
    ])
  })

  it('tells the user to copy it themselves when the clipboard refuses', async () => {
    vi.stubGlobal('navigator', {
      clipboard: { writeText: vi.fn().mockRejectedValue(new Error('denied')) },
    })
    harness = await mountWith(EnrolmentCodePanel, props)

    harness.byTestId('enrolment-code-copy')!.click()
    await harness.settle()

    expect(harness.byTestId('enrolment-code-copy')!.textContent!.trim()).toBe('Copy')
    expect(useToastStore(harness.pinia).items.map((toast) => toast.kind)).toEqual(['error'])
  })
})
