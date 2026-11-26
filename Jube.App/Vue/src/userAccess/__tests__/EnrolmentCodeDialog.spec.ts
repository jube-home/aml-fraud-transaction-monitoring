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
import {
  installDialogStubs,
  mountWith,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import { useToastStore } from '../../stores/toasts'
import EnrolmentCodeDialog from '../EnrolmentCodeDialog.vue'

let harness: Harness | undefined

beforeEach(() => {
  installDialogStubs()
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  vi.unstubAllGlobals()
})

const props = { open: false, userName: 'Ada', enrolmentCode: 'ABCD-1234' }

const dialog = () => harness!.byTestId('enrolment-code-dialog') as HTMLDialogElement

describe('EnrolmentCodeDialog', () => {
  it('stays closed until opened, then shows the code for the user', async () => {
    harness = await mountWith(EnrolmentCodeDialog, props)

    expect(dialog().hasAttribute('open')).toBe(false)

    harness.mounted.setProps({ open: true })
    await harness.settle()

    expect(dialog().hasAttribute('open')).toBe(true)
    expect(dialog().textContent).toContain('Give Ada this enrolment code')
    expect((harness.byTestId('enrolment-code-value') as HTMLInputElement).value).toBe('ABCD-1234')
    expect((harness.byTestId('enrolment-code-value') as HTMLInputElement).readOnly).toBe(true)
  })

  it('closes again when told to close', async () => {
    harness = await mountWith(EnrolmentCodeDialog, { ...props, open: true })
    harness.mounted.setProps({ open: false })
    await harness.settle()

    expect(dialog().hasAttribute('open')).toBe(false)
  })

  it('asks to close from the done button, the backdrop and the escape key', async () => {
    harness = await mountWith(EnrolmentCodeDialog, { ...props, open: true }, ['close'])

    harness.byTestId('enrolment-code-done')!.click()
    ;(dialog().querySelector('.modal-backdrop button') as HTMLButtonElement).click()
    dialog().dispatchEvent(new Event('cancel', { cancelable: true }))

    expect(harness.mounted.emitted.close).toHaveLength(3)
  })

  it('copies the code to the clipboard and says so', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined)

    vi.stubGlobal('navigator', { clipboard: { writeText } })
    harness = await mountWith(EnrolmentCodeDialog, { ...props, open: true })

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
    harness = await mountWith(EnrolmentCodeDialog, { ...props, open: true })

    harness.byTestId('enrolment-code-copy')!.click()
    await harness.settle()

    expect(harness.byTestId('enrolment-code-copy')!.textContent!.trim()).toBe('Copy')
    expect(useToastStore(harness.pinia).items.map((toast) => toast.kind)).toEqual(['error'])
  })
})
