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
  stubApi,
  type Harness,
} from '../../checklist/__tests__/support'
import DecideProcessStartDialog from '../DecideProcessStartDialog.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('DecideProcessStartDialog', () => {
  it('sends a new request id each time it is opened so a second start of the same process is not taken for the first', async () => {
    stub = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Start$/,
        () => ({ status: 200, body: { instanceId: 9, alreadyStarted: false } }),
      ],
    ])
    harness = await mountWith(
      DecideProcessStartDialog,
      {
        open: false,
        caseId: 9041,
        initialKey: 'request-information',
        startable: [
          { definitionKey: 'request-information', definitionName: 'Request information' },
        ],
      },
      ['close'],
    )

    for (let round = 0; round < 2; round++) {
      harness.mounted.setProps({ open: true })
      await harness.settle()
      ;(harness.byTestId('case-process-start-button') as HTMLButtonElement).click()
      await harness.settle()
      harness.mounted.setProps({ open: false })
      await harness.settle()
    }

    const starts = stub.calls.filter((c) => c.path.endsWith('/Start'))

    expect(starts).toHaveLength(2)

    const ids = starts.map((c) => (c.body as { requestId: string }).requestId)

    expect(ids[0]).toBeTruthy()
    expect(ids[1]).not.toBe(ids[0])
  })

  it('has the choice as its first field, names the case under the title and does not refetch on timers', async () => {
    const timers = vi.spyOn(globalThis, 'setTimeout')

    stub = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Start$/,
        () => ({ status: 200, body: { instanceId: 9, alreadyStarted: false } }),
      ],
    ])
    harness = await mountWith(
      DecideProcessStartDialog,
      {
        open: true,
        caseId: 9041,
        initialKey: 'request-information',
        startable: [
          { definitionKey: 'request-information', definitionName: 'Request information' },
        ],
      },
      ['close', 'choose'],
    )

    expect(harness.byTestId('case-process-start-dialog')!.querySelector('select, input')).toBe(
      harness.byTestId('case-process-choice'),
    )
    expect(harness.byTestId('case-process-start-dialog-subtitle')!.textContent).toContain('9041')
    expect(harness.byTestId('case-process-start-button')!.closest('footer')).not.toBeNull()

    ;(harness.byTestId('case-process-start-button') as HTMLButtonElement).click()
    await harness.settle()

    expect(stub.calls.filter((c) => c.path.endsWith('/Start'))).toHaveLength(1)
    expect(timers.mock.calls.map((call) => call[1])).not.toContain(2500)
    timers.mockRestore()
  })

  it('reports the process chosen, starts nothing until Start and shows a refusal on the problem line', async () => {
    stub = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Start$/,
        () => ({ status: 409, body: { message: 'Not from this status.' } }),
      ],
    ])
    harness = await mountWith(
      DecideProcessStartDialog,
      {
        open: true,
        caseId: 9041,
        initialKey: '',
        startable: [
          { definitionKey: 'request-information', definitionName: 'Request information' },
        ],
      },
      ['close', 'choose'],
    )

    const choice = harness.byTestId('case-process-choice') as HTMLSelectElement
    const start = harness.byTestId('case-process-start-button') as HTMLButtonElement

    expect(start.disabled).toBe(true)

    choice.value = 'request-information'
    choice.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()

    expect(harness.mounted.emitted.choose).toEqual([['request-information']])
    expect(stub.calls.filter((c) => c.path.endsWith('/Start'))).toHaveLength(0)

    harness.mounted.setProps({ initialKey: 'request-information' })
    await harness.settle()
    start.click()
    await harness.settle()

    expect(harness.byTestId('case-process-start-dialog')!.textContent).toContain(
      'Not from this status.',
    )
    expect(harness.mounted.emitted.close).toBeUndefined()
  })
})
