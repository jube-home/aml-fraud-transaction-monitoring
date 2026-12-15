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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import ApprovalDecisionCard from '../ApprovalDecisionCard.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

async function mount(props: Record<string, unknown> = {}) {
  harness = await mountWith(ApprovalDecisionCard, { prefix: 'p', suffix: '1', ...props }, [
    'decide',
  ])
}

function button(id: string): HTMLButtonElement {
  return harness!.byTestId(id) as HTMLButtonElement
}

describe('ApprovalDecisionCard approveDisabledReason', () => {
  it('leaves both decisions enabled by default', async () => {
    await mount()

    expect(button('p-approve-1').disabled).toBe(false)
    expect(button('p-reject-1').disabled).toBe(false)
    expect(harness!.byTestId('p-approve-blocked-1')).toBeNull()
  })

  it('disables Approve alone and shows the reason as text and tooltip', async () => {
    await mount({ approveDisabledReason: 'Maker cannot apply' })

    expect(button('p-approve-1').disabled).toBe(true)
    expect(button('p-approve-1').title).toBe('Maker cannot apply')
    expect(harness!.byTestId('p-approve-blocked-1')!.textContent).toContain('Maker cannot apply')
    expect(button('p-reject-1').disabled).toBe(false)
  })

  it('still sends Reject with the note while Approve is disabled', async () => {
    await mount({ approveDisabledReason: 'Maker cannot apply' })

    const note = harness!.byTestId('p-note-1') as HTMLInputElement

    note.value = 'No'
    note.dispatchEvent(new Event('input', { bubbles: true }))
    button('p-reject-1').click()
    await harness!.settle()
    button('p-approve-1').click()
    await harness!.settle()

    expect(harness!.mounted.emitted.decide).toEqual([['reject', 'No']])
  })
})
