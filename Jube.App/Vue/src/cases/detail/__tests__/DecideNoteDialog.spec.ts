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
import { useToastStore } from '../../../stores/toasts'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../checklist/__tests__/support'
import DecideNoteDialog from '../DecideNoteDialog.vue'
import type { CaseDetail } from '../types'

const record = {
  id: 9041,
  caseKey: 'AccountId',
  caseKeyValue: 'A-1',
  locked: true,
  lockedUser: 'alex',
}

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function addNote(
  post: () => { status: number; body?: unknown },
  held: Record<string, unknown> = record,
): Promise<void> {
  stub = stubApi([['POST', /^\/api\/CaseNote$/, post]])
  harness = await mountWith(
    DecideNoteDialog,
    {
      open: true,
      detail: held as unknown as CaseDetail,
      actions: [{ id: 3, name: 'Contact customer' }],
      priorities: [{ id: 1, name: 'Normal' }],
    },
    ['close'],
  )

  const action = harness.byTestId('case-note-action') as HTMLSelectElement

  action.value = '3'
  action.dispatchEvent(new Event('change', { bubbles: true }))

  const priority = harness.byTestId('case-note-priority') as HTMLSelectElement

  priority.value = '1'
  priority.dispatchEvent(new Event('change', { bubbles: true }))

  const text = harness.byTestId('case-note-text-input') as HTMLTextAreaElement

  text.value = 'Called the customer'
  text.dispatchEvent(new Event('input', { bubbles: true }))
  await harness.settle()
  ;(harness.byTestId('case-note-add') as HTMLButtonElement).click()
  await harness.settle()
}

describe('DecideNoteDialog', () => {
  it('says a note is waiting for review when its action is decided by a process', async () => {
    await addNote(() => ({ status: 202, body: { code: 'DecisionPending', requestId: 5, kind: 8 } }))

    const toasts = useToastStore().items

    expect(toasts.some((toast) => toast.kind === 'info')).toBe(true)
    expect(toasts.some((toast) => toast.kind === 'success')).toBe(false)
    expect(stub?.calls.filter((c) => c.path.includes('CaseNoteFile'))).toEqual([])
  })

  it('reports the note as added when no process decides it', async () => {
    await addNote(() => ({ status: 200, body: { id: 12 } }))

    expect(useToastStore().items.some((toast) => toast.kind === 'success')).toBe(true)
  })

  it('adds a note on a case another user holds, without asking for the lock', async () => {
    await addNote(() => ({ status: 200, body: { id: 13 } }), { ...record, lockedUser: 'sam' })

    const post = stub?.calls.find((call) => call.method === 'POST' && call.path === '/api/CaseNote')

    expect(post).toBeDefined()
    expect(useToastStore().items.some((toast) => toast.kind === 'success')).toBe(true)
    expect(useToastStore().items.some((toast) => toast.kind === 'error')).toBe(false)
  })

  it('takes the first priority when the priorities arrive after the dialog is opened', async () => {
    stub = stubApi([['POST', /^\/api\/CaseNote$/, () => ({ status: 200, body: { id: 14 } })]])
    harness = await mountWith(
      DecideNoteDialog,
      {
        open: true,
        detail: record as unknown as CaseDetail,
        actions: [{ id: 3, name: 'Contact customer' }],
        priorities: [],
      },
      ['close'],
    )

    const action = harness.byTestId('case-note-action') as HTMLSelectElement

    action.value = '3'
    action.dispatchEvent(new Event('change', { bubbles: true }))

    const text = harness.byTestId('case-note-text-input') as HTMLTextAreaElement

    text.value = 'Called the customer'
    text.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    expect((harness.byTestId('case-note-add') as HTMLButtonElement).disabled).toBe(true)

    harness.mounted.setProps({ priorities: [{ id: 1, name: 'Normal' }] })
    await harness.settle()
    expect((harness.byTestId('case-note-add') as HTMLButtonElement).disabled).toBe(false)
  })
})
