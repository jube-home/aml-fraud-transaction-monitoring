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
import {
  installDialogStubs,
  mountWith,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import ConfirmDialog from '../ConfirmDialog.vue'

let harness: Harness | undefined

const props = {
  id: 'drop',
  open: false,
  title: 'Delete the rule',
  body: 'This cannot be undone',
  confirmLabel: 'Delete',
  cancelLabel: 'Keep',
}

beforeEach(() => installDialogStubs())

afterEach(() => harness?.unmount())

describe('ConfirmDialog', () => {
  it('shows the title, body and both labels', async () => {
    harness = await mountWith(ConfirmDialog, props)

    const dialog = harness.byTestId('drop-dialog')!

    expect(dialog.textContent).toContain('Delete the rule')
    expect(dialog.textContent).toContain('This cannot be undone')
    expect(harness.byTestId('drop-confirm')?.textContent).toContain('Delete')
    expect(harness.byTestId('drop-cancel')?.textContent).toContain('Keep')
  })

  it('stays closed until opened, then opens as a modal', async () => {
    harness = await mountWith(ConfirmDialog, props)

    expect(harness.byTestId('drop-dialog')?.hasAttribute('open')).toBe(false)

    harness.mounted.setProps({ open: true })
    await harness.settle()

    expect(harness.byTestId('drop-dialog')?.hasAttribute('open')).toBe(true)
  })

  it('closes again when open goes back to false', async () => {
    harness = await mountWith(ConfirmDialog, { ...props, open: true })

    harness.mounted.setProps({ open: false })
    await harness.settle()

    expect(harness.byTestId('drop-dialog')?.hasAttribute('open')).toBe(false)
  })

  it('emits confirm from the confirm button and cancel from the cancel button', async () => {
    harness = await mountWith(ConfirmDialog, props, ['confirm', 'cancel'])

    harness.byTestId('drop-confirm')!.click()
    harness.byTestId('drop-cancel')!.click()

    expect(harness.mounted.emitted.confirm).toHaveLength(1)
    expect(harness.mounted.emitted.cancel).toHaveLength(1)
  })

  it('emits cancel when the backdrop is clicked', async () => {
    harness = await mountWith(ConfirmDialog, props, ['cancel'])

    ;(harness.root.querySelector('.modal-backdrop button') as HTMLButtonElement).click()

    expect(harness.mounted.emitted.cancel).toHaveLength(1)
  })

  it('emits cancel instead of closing itself when escape is pressed', async () => {
    harness = await mountWith(ConfirmDialog, { ...props, open: true }, ['cancel'])

    const cancel = new Event('cancel', { cancelable: true })

    harness.byTestId('drop-dialog')!.dispatchEvent(cancel)

    expect(cancel.defaultPrevented).toBe(true)
    expect(harness.mounted.emitted.cancel).toHaveLength(1)
  })

  it('disables the confirm button when told to', async () => {
    harness = await mountWith(ConfirmDialog, { ...props, confirmDisabled: true })

    expect((harness.byTestId('drop-confirm') as HTMLButtonElement).disabled).toBe(true)
  })

  it('confirms on the submit key only when it is asked to', async () => {
    harness = await mountWith(ConfirmDialog, { ...props, submitKey: true }, ['confirm'])

    harness.byTestId('drop-dialog')!.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: 'Enter',
        ctrlKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )

    expect(harness.mounted.emitted.confirm).toHaveLength(1)
  })

  it('ignores the submit key without the option and while confirm is disabled', async () => {
    harness = await mountWith(ConfirmDialog, props, ['confirm'])
    harness.byTestId('drop-dialog')!.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: 'Enter',
        ctrlKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )
    harness.unmount()

    harness = await mountWith(ConfirmDialog, { ...props, submitKey: true, confirmDisabled: true }, [
      'confirm',
    ])
    harness.byTestId('drop-dialog')!.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: 'Enter',
        ctrlKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )

    expect(harness.mounted.emitted.confirm).toBeUndefined()
  })
})
