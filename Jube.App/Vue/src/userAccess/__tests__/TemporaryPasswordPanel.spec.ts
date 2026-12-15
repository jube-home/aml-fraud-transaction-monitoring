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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { handleKeydown } from '../../hotkeys/dispatcher'
import TemporaryPasswordPanel from '../TemporaryPasswordPanel.vue'

let harness: Harness | undefined
let api: { restore: () => void } | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const props = {
  userRegistryId: 7,
  userName: 'sam',
  wirePasswordHash: false,
  returnTo: '[data-testid="launcher"]',
}

const escape = () => handleKeydown(new KeyboardEvent('keydown', { key: 'Escape' }))

describe('TemporaryPasswordPanel', () => {
  it('asks inline first, with focus on cancel, and escape closes it before anything is issued', async () => {
    harness = await mountWith(TemporaryPasswordPanel, props, ['close'])

    const panel = harness.byTestId('temporary-password-panel')!

    expect(panel.closest('dialog')).toBeNull()
    expect(panel.textContent).toContain('Issue a temporary password for sam?')
    expect(document.activeElement).toBe(harness.byTestId('temporary-password-cancel'))

    escape()

    expect(harness.mounted.emitted.close).toHaveLength(1)
  })

  it('reveals the password once and holds it until done is pressed', async () => {
    api = stubApi([
      ['POST', /SetPassword$/, () => ({ status: 200, body: { password: 'Fresh-Pass-1' } })],
    ])
    harness = await mountWith(TemporaryPasswordPanel, props, ['close', 'issued'])

    harness.byTestId('temporary-password-issue')!.click()
    await harness.settle()
    await harness.settle()

    const value = harness.byTestId('temporary-password-value') as HTMLInputElement

    expect(value.value).toBe('Fresh-Pass-1')
    expect(document.activeElement).toBe(value)
    expect(harness.mounted.emitted.issued).toHaveLength(1)

    escape()
    await harness.settle()

    expect(harness.mounted.emitted.close ?? []).toHaveLength(0)
    expect(document.activeElement).toBe(harness.byTestId('temporary-password-done'))

    harness.byTestId('temporary-password-done')!.click()

    expect(harness.mounted.emitted.close).toHaveLength(1)
  })
})
