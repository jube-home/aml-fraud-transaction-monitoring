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
import { useConfirmStore } from '../../stores/confirm'
import ConfirmHost from '../ConfirmHost.vue'

let harness: Harness | undefined

beforeEach(() => installDialogStubs())

afterEach(() => harness?.unmount())

const request = {
  title: 'Discard changes',
  body: 'You have unsaved work',
  confirmLabel: 'Discard',
  cancelLabel: 'Stay',
}

describe('ConfirmHost', () => {
  it('stays closed while nobody is asking', async () => {
    harness = await mountWith(ConfirmHost, {})

    expect(harness.byTestId('confirm-host-dialog')?.hasAttribute('open')).toBe(false)
  })

  it('opens with the requested wording when something asks', async () => {
    harness = await mountWith(ConfirmHost, {})

    void useConfirmStore(harness.pinia).ask(request)
    await harness.settle()

    const dialog = harness.byTestId('confirm-host-dialog')!

    expect(dialog.hasAttribute('open')).toBe(true)
    expect(dialog.textContent).toContain('Discard changes')
    expect(dialog.textContent).toContain('You have unsaved work')
    expect(harness.byTestId('confirm-host-confirm')?.textContent).toContain('Discard')
    expect(harness.byTestId('confirm-host-cancel')?.textContent).toContain('Stay')
  })

  it('answers yes and closes when confirm is clicked', async () => {
    harness = await mountWith(ConfirmHost, {})

    const answer = useConfirmStore(harness.pinia).ask(request)
    await harness.settle()
    harness.byTestId('confirm-host-confirm')!.click()
    await harness.settle()

    await expect(answer).resolves.toBe(true)
    expect(harness.byTestId('confirm-host-dialog')?.hasAttribute('open')).toBe(false)
  })

  it('answers no and closes when cancel is clicked', async () => {
    harness = await mountWith(ConfirmHost, {})

    const answer = useConfirmStore(harness.pinia).ask(request)
    await harness.settle()
    harness.byTestId('confirm-host-cancel')!.click()
    await harness.settle()

    await expect(answer).resolves.toBe(false)
    expect(harness.byTestId('confirm-host-dialog')?.hasAttribute('open')).toBe(false)
  })
})
