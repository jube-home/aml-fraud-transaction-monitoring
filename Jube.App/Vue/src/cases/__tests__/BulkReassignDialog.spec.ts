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
import BulkReassignDialog from '../BulkReassignDialog.vue'

let harness: Harness | undefined

beforeEach(() => installDialogStubs())

afterEach(() => harness?.unmount())

const props = { open: true, count: 2, busy: false }

const analyst = () => harness!.byTestId('cases-bulk-reassign-analyst') as HTMLInputElement
const confirm = () => harness!.byTestId('cases-bulk-reassign-confirm') as HTMLButtonElement

async function type(value: string): Promise<void> {
  analyst().value = value
  analyst().dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

describe('BulkReassignDialog', () => {
  it('asks to reassign the selected number of cases', async () => {
    harness = await mountWith(BulkReassignDialog, props)

    expect(harness.byTestId('cases-bulk-reassign-dialog')?.textContent).toContain(
      'Reassign 2 cases?',
    )
  })

  it('cannot be confirmed until an analyst is named', async () => {
    harness = await mountWith(BulkReassignDialog, props)

    expect(confirm().disabled).toBe(true)

    await type('   ')
    expect(confirm().disabled).toBe(true)

    await type('mary')
    expect(confirm().disabled).toBe(false)
  })

  it('cannot be confirmed while busy even with an analyst', async () => {
    harness = await mountWith(BulkReassignDialog, { ...props, busy: true })

    await type('mary')

    expect(confirm().disabled).toBe(true)
  })

  it('emits the trimmed analyst name on confirm', async () => {
    harness = await mountWith(BulkReassignDialog, props, ['confirm'])

    await type('  mary  ')
    confirm().click()

    expect(harness.mounted.emitted.confirm).toEqual([['mary']])
  })

  it('emits cancel from the cancel button', async () => {
    harness = await mountWith(BulkReassignDialog, props, ['cancel'])

    harness.byTestId('cases-bulk-reassign-cancel')!.click()

    expect(harness.mounted.emitted.cancel).toHaveLength(1)
  })

  it('clears the analyst when it is opened again', async () => {
    harness = await mountWith(BulkReassignDialog, { ...props, open: false })

    harness.mounted.setProps({ open: true })
    await harness.settle()
    await type('mary')
    harness.mounted.setProps({ open: false })
    await harness.settle()
    harness.mounted.setProps({ open: true })
    await harness.settle()

    expect(analyst().value).toBe('')
  })
})
