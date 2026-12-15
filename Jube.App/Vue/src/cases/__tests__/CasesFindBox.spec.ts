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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../checklist/__tests__/support'
import CasesFindBox from '../CasesFindBox.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const completion = (name: string) => ({
  name,
  value: name,
  meta: '',
  score: 0,
  dataType: 1,
  group: 'Payload',
})

async function mount(): Promise<{ update: ReturnType<typeof vi.fn> }> {
  const update = vi.fn()

  api = stubApi([
    [
      'GET',
      /\/api\/Completions\/ByCaseWorkflowGuidIncludingDeleted\?/,
      () => ({
        status: 200,
        body: [
          ...['AccountId', 'BillingCountry', 'Channel'].map((name) =>
            completion(`Payload.${name}`),
          ),
          completion('Dictionary.VolumeThresholdByAccountId'),
          completion('Case.Status'),
        ],
      }),
    ],
  ])

  harness = await mountWith(CasesFindBox, { workflow: 'w1', 'onUpdate:modelValue': update })
  await harness.settle()

  return { update }
}

async function type(text: string): Promise<HTMLInputElement> {
  const field = harness!.byTestId('case-find') as HTMLInputElement

  field.value = text
  field.setSelectionRange(text.length, text.length)
  field.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()

  return field
}

describe('CasesFindBox', () => {
  it('offers the field names that match the word being typed and nothing for a plain value', async () => {
    await mount()

    await type('co')

    expect(harness!.byTestId('case-find-option-BillingCountry')).not.toBeNull()
    expect(harness!.byTestId('case-find-option-Channel')).toBeNull()

    await type('ACC-441')

    expect(harness!.root.querySelectorAll('[role="option"]')).toHaveLength(0)
  })

  it('offers only the payload fields, by their own name without the group in front of it', async () => {
    await mount()

    await type('vol')
    expect(harness!.byTestId('case-find-options')?.textContent ?? '').not.toContain(
      'VolumeThreshold',
    )

    await type('stat')
    expect(harness!.root.querySelectorAll('[role="option"]')).toHaveLength(0)

    await type('acc')

    expect(harness!.byTestId('case-find-option-AccountId')?.textContent).toContain('AccountId:')
    expect(harness!.byTestId('case-find-option-Payload.AccountId')).toBeNull()
  })

  it('completes the first suggestion with Tab and puts the colon after it', async () => {
    const { update } = await mount()
    const field = await type('bill')

    field.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }),
    )
    await harness!.settle()

    expect(update).toHaveBeenLastCalledWith('BillingCountry:')
  })

  it('moves through the suggestions with the arrow keys and Enter accepts the highlighted one only', async () => {
    const { update } = await mount()
    const field = await type('c')

    field.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }),
    )
    await harness!.settle()

    expect(update).not.toHaveBeenCalledWith('Channel:')

    field.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true, cancelable: true }),
    )
    field.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true, cancelable: true }),
    )
    field.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }),
    )
    await harness!.settle()

    expect(update).toHaveBeenLastCalledWith('AccountId:')
  })

  it('closes the list with Escape and keeps what was typed', async () => {
    await mount()
    const field = await type('c')
    const escape = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true })

    expect(harness!.byTestId('case-find-options')).not.toBeNull()

    field.dispatchEvent(escape)
    await harness!.settle()

    expect(harness!.byTestId('case-find-option-Channel')).toBeNull()
    expect(escape.defaultPrevented).toBe(true)
  })
})

describe('the find a case search card', () => {
  it('sends a search from the submit button inside the card', async () => {
    const search = vi.fn()

    api = stubApi([['GET', /\/api\/Completions/, () => ({ status: 200, body: [] })]])
    harness = await mountWith(CasesFindBox, { workflow: 'w1', modelValue: '', onSearch: search })
    await harness.settle()
    ;(harness.byTestId('case-find-submit') as HTMLElement).click()

    expect(harness.byTestId('case-find-form')?.contains(harness.byTestId('case-find'))).toBe(true)
    expect(search).toHaveBeenCalledTimes(1)
  })
})
