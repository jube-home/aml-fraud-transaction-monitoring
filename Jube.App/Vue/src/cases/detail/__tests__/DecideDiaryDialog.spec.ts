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
  stubApi,
  type Harness,
  type StubRoute,
} from '../../checklist/__tests__/support'
import type { CaseRow } from '../../types'
import DecideDiaryDialog from '../DecideDiaryDialog.vue'

const row = {
  caseId: 9041,
  closedStatusId: 0,
  diary: false,
  diaryTypeId: 0,
  diaryDate: null,
}

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(patch: Record<string, unknown> = {}, routes: StubRoute[] = []) {
  stub = stubApi([
    ...routes,
    ['GET', /^\/api\/Case\/9041$/, () => ({ status: 200, body: { id: 9041 } })],
  ])
  harness = await mountWith(
    DecideDiaryDialog,
    { open: true, row: { ...row, ...patch } as unknown as CaseRow },
    ['close'],
  )
}

async function click(id: string) {
  ;(harness!.byTestId(id) as HTMLElement).click()
  await harness!.settle()
}

async function fill(id: string, value: string) {
  const input = harness!.byTestId(id) as HTMLInputElement

  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

const choices = () =>
  [...harness!.root.querySelectorAll('[data-testid^="diary-choice-"]')].map((node) =>
    node.getAttribute('data-testid')!.replace('diary-choice-', ''),
  )

const sent = (method: string) => stub!.calls.filter((call) => call.method === method)

describe('DecideDiaryDialog', () => {
  it('offers the choices the case state allows', async () => {
    await mount()
    expect(choices()).toEqual(['set', 'suspend'])
    harness!.unmount()

    await mount({ diary: true, diaryTypeId: 1, diaryDate: '2026-12-01T09:00:00Z' })
    expect(choices()).toEqual(['set', 'suspend', 'clear'])
    harness!.unmount()

    await mount({ closedStatusId: 1 })
    expect(choices()).toEqual(['resume'])
    harness!.unmount()

    await mount({ closedStatusId: 3 })
    expect(choices()).toEqual([])
    expect(harness!.byTestId('diary-not-open')).not.toBeNull()
  })

  it('needs a date before a diary can be confirmed, then sets it and closes', async () => {
    await mount()
    await click('diary-next')

    expect((harness!.byTestId('diary-next') as HTMLButtonElement).disabled).toBe(true)

    await fill('cases-diary-due', '2026-12-01T09:30')
    await click('diary-next')
    await click('diary-apply')

    expect(sent('POST')[0]!.path).toBe('/api/CaseDiary/Set')
    expect(sent('POST')[0]!.body).toMatchObject({ caseId: 9041, diaryTypeId: 1 })
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })

  it('skips the date step to clear', async () => {
    await mount({ diary: true, diaryTypeId: 1, diaryDate: '2026-12-01T09:00:00Z' })
    await click('diary-choice-clear')
    await click('diary-next')

    expect(harness!.byTestId('diary-step-confirm')).not.toBeNull()

    await click('diary-apply')

    expect(sent('POST')[0]!.path).toBe('/api/CaseDiary/Clear')
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })

  it('suspends and resumes through the case', async () => {
    await mount()
    await click('diary-choice-suspend')
    await click('diary-next')
    await fill('cases-diary-due', '2026-12-01T09:30')
    await click('diary-next')
    await click('diary-apply')

    expect(sent('PUT')[0]!.body).toMatchObject({ closedStatusId: 1, diary: true })
    harness!.unmount()
    stub!.restore()

    await mount({ closedStatusId: 2 })
    await click('diary-next')

    expect(harness!.byTestId('diary-step-confirm')).not.toBeNull()

    await click('diary-apply')

    expect(sent('PUT')[0]!.body).toMatchObject({ closedStatusId: 0 })
  })

  it('stays open when the server refuses', async () => {
    await mount({ diary: true, diaryTypeId: 1, diaryDate: '2026-12-01T09:00:00Z' }, [
      ['POST', /CaseDiary\/Clear/, () => ({ status: 500 })],
    ])
    await click('diary-choice-clear')
    await click('diary-next')
    await click('diary-apply')

    expect(harness!.mounted.emitted.close).toBeUndefined()
  })
})
