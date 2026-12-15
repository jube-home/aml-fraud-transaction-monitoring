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
import { mountWith, stubApi, type Harness } from '../../checklist/__tests__/support'
import CaseNarrativeBand from '../CaseNarrativeBand.vue'
import { useToastStore } from '../../../stores/toasts'
import type { CaseNoteEntry } from '../types'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] })
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
  harness = undefined
  stub = undefined
  vi.useRealTimers()
})

function narrative(overrides: Partial<CaseNoteEntry> = {}): CaseNoteEntry {
  return {
    id: 1,
    caseId: 7,
    createdDate: '2026-11-18T10:00:00Z',
    createdUser: 'Administrator',
    note: 'On 18 November a payment was made.',
    action: null,
    priority: null,
    sourceId: 3,
    kindId: 2,
    version: 1,
    ...overrides,
  }
}

async function tick(milliseconds: number): Promise<void> {
  await vi.advanceTimersByTimeAsync(milliseconds)
  await harness!.settle()
}

describe('the narrative refresh polling', () => {
  it('tells the user to reload later when the polling ends without a new version', async () => {
    stub = stubApi([
      ['GET', /^\/api\/Me/, () => ({ status: 200, body: { userName: 'sam', permissions: [1] } })],
      [
        'GET',
        /^\/api\/CaseNote\/NarrativeRefresh$/,
        () => ({ status: 200, body: { available: true, queued: false, outcome: '' } }),
      ],
      [
        'POST',
        /^\/api\/CaseNote\/NarrativeRefresh$/,
        () => ({ status: 200, body: { available: true, queued: true, outcome: '' } }),
      ],
    ])
    harness = await mountWith(CaseNarrativeBand, { notes: [narrative()], caseId: 7 })

    ;(harness.byTestId('case-narrative-refresh') as HTMLButtonElement).click()
    await harness.settle()

    const toasts = useToastStore(harness.pinia)

    expect(toasts.items.map((toast) => toast.text)).toEqual([
      'A new narrative has been queued for this case.',
    ])

    for (let step = 0; step < 14; step += 1) await tick(4_000)

    expect(toasts.items.map((toast) => toast.text)).not.toContain(
      'The refresh is still in progress or did not produce a new narrative. Reload the page later to check.',
    )

    await tick(4_000)

    expect(toasts.items.map((toast) => toast.text)).toContain(
      'The refresh is still in progress or did not produce a new narrative. Reload the page later to check.',
    )
  })
})
