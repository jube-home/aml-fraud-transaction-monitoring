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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import ErasurePage from '../ErasurePage.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

function fill(testid: string, value: string): void {
  const input = harness!.byTestId(testid) as HTMLInputElement

  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
}

const button = (testid: string) => harness!.byTestId(testid) as HTMLButtonElement

async function open(): Promise<void> {
  stub = stubApi([
    [
      'GET',
      /^\/api\/Me$/,
      () => ({ status: 200, body: { userName: 'alex', permissions: [78, 79], landlord: false } }),
    ],
    ['GET', /\/api\/Erasure$/, () => ({ status: 200, body: [] })],
    ['POST', /\/api\/Erasure\/Preview/, () => ({ status: 200, body: { archiveRows: 2 } })],
  ])
  harness = await mountWith(ErasurePage, {})
}

describe('ErasurePage search card', () => {
  it('holds both buttons until a subject is given and previews with the primary one', async () => {
    await open()

    expect(button('erasure-preview').disabled).toBe(true)
    expect(button('erasure-export').disabled).toBe(true)

    fill('erasure-key-name', 'AccountId')
    fill('erasure-key-value', 'A-1')
    await harness!.settle()

    const actions = harness!.byTestId('erasure-subject')!.querySelectorAll('button')

    expect([...actions].map((b) => b.dataset.testid)).toEqual(['erasure-export', 'erasure-preview'])
    expect(button('erasure-preview').disabled).toBe(false)
    expect(button('erasure-request').disabled).toBe(true)

    fill('erasure-reason', 'DSR-1')
    await harness!.settle()

    expect(button('erasure-request').disabled).toBe(false)
    expect(harness!.byTestId('erasure-subject')!.contains(button('erasure-request'))).toBe(false)
  })
})
