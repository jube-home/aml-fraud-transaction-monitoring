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
import { installDialogStubs, mountWith, type Harness } from '../checklist/__tests__/support'
import BulkCloseDialog from '../BulkCloseDialog.vue'

let harness: Harness | undefined

beforeEach(() => installDialogStubs())

afterEach(() => harness?.unmount())

const props = { open: true, count: 3, busy: false }

const reason = () => harness!.byTestId('cases-bulk-close-reason') as HTMLSelectElement
const note = () => harness!.byTestId('cases-bulk-close-note') as HTMLTextAreaElement

function choose(select: HTMLSelectElement, value: string): void {
  select.value = value
  select.dispatchEvent(new Event('change', { bubbles: true }))
}

function type(area: HTMLTextAreaElement, value: string): void {
  area.value = value
  area.dispatchEvent(new Event('input', { bubbles: true }))
}

describe('BulkCloseDialog', () => {
  it('asks to close the selected number of cases', async () => {
    harness = await mountWith(BulkCloseDialog, props)

    expect(harness.byTestId('cases-bulk-close-dialog')?.textContent).toContain('Close 3 cases?')
  })

  it('offers no reason and the eight closing reasons', async () => {
    harness = await mountWith(BulkCloseDialog, props)

    expect(reason().options).toHaveLength(9)
    expect(reason().value).toBe('0')
    expect(reason().options[3]!.textContent?.trim()).toBe('Duplicate of another case')
  })

  it('limits the note to a thousand characters', async () => {
    harness = await mountWith(BulkCloseDialog, props)

    expect(note().maxLength).toBe(1000)
  })

  it('emits the chosen reason and the trimmed note on confirm', async () => {
    harness = await mountWith(BulkCloseDialog, props, ['confirm'])

    choose(reason(), '3')
    type(note(), '  same customer  ')
    await harness.settle()
    harness.byTestId('cases-bulk-close-confirm')!.click()

    expect(harness.mounted.emitted.confirm).toEqual([[3, 'same customer']])
  })

  it('emits a null note when the note is blank', async () => {
    harness = await mountWith(BulkCloseDialog, props, ['confirm'])

    type(note(), '   ')
    harness.byTestId('cases-bulk-close-confirm')!.click()

    expect(harness.mounted.emitted.confirm).toEqual([[0, null]])
  })

  it('emits cancel from the cancel button', async () => {
    harness = await mountWith(BulkCloseDialog, props, ['cancel'])

    harness.byTestId('cases-bulk-close-cancel')!.click()

    expect(harness.mounted.emitted.cancel).toHaveLength(1)
  })

  it('cannot be confirmed while busy', async () => {
    harness = await mountWith(BulkCloseDialog, { ...props, busy: true })

    expect((harness.byTestId('cases-bulk-close-confirm') as HTMLButtonElement).disabled).toBe(true)
  })

  it('forgets the reason and note when it is opened again', async () => {
    harness = await mountWith(BulkCloseDialog, { ...props, open: false })

    harness.mounted.setProps({ open: true })
    await harness.settle()
    choose(reason(), '5')
    type(note(), 'draft')
    harness.mounted.setProps({ open: false })
    await harness.settle()
    harness.mounted.setProps({ open: true })
    await harness.settle()

    expect(reason().value).toBe('0')
    expect(note().value).toBe('')
  })
})
