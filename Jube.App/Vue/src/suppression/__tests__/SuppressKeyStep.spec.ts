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
import type { CandidateKey } from '../types'
import SuppressKeyStep from '../SuppressKeyStep.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const keys: CandidateKey[] = [
  { name: 'Account', isCaseKey: true, enabled: true, reason: null },
  { name: 'Device', isCaseKey: false, enabled: true, reason: null },
  { name: 'Ip', isCaseKey: false, enabled: false, reason: 'x' },
]

const props = { keys, loading: false, failed: false, modelValue: 'Device' }

describe('SuppressKeyStep', () => {
  it('offers each key as a radio, the chosen one checked', async () => {
    harness = await mountWith(SuppressKeyStep, props)

    expect((harness.byTestId('suppress-key-Account') as HTMLInputElement).checked).toBe(false)
    expect((harness.byTestId('suppress-key-Device') as HTMLInputElement).checked).toBe(true)
  })

  it('labels the case key and gives each kind of key its hint', async () => {
    harness = await mountWith(SuppressKeyStep, props)

    const text = harness.byTestId('suppress-keys')!.textContent!

    expect(text).toContain('Case key')
    expect(text).toContain('The case key and value of this case.')
    expect(text).toContain('A value taken from the transactions in this case key.')
  })

  it('disables a key that is not enabled for override and says why', async () => {
    harness = await mountWith(SuppressKeyStep, props)

    expect((harness.byTestId('suppress-key-Ip') as HTMLInputElement).disabled).toBe(true)
    expect(harness.byTestId('suppress-key-disabled-Ip')!.textContent).toContain(
      'is not flagged Enable Override',
    )
  })

  it('reports the key the user picks', async () => {
    harness = await mountWith(SuppressKeyStep, props, ['update:modelValue'])

    harness.byTestId('suppress-key-Account')!.click()

    expect(harness.mounted.emitted['update:modelValue']).toEqual([['Account']])
  })

  it('says no key can be suppressed when there are none', async () => {
    harness = await mountWith(SuppressKeyStep, { ...props, keys: [] })

    expect(harness.byTestId('suppress-keys')!.textContent).toContain(
      'No key can be suppressed on this case.',
    )
  })

  it('shows a loading status while the keys load and an alert when they cannot', async () => {
    harness = await mountWith(SuppressKeyStep, { ...props, loading: true })

    expect(harness.root.querySelector('[role="status"]')).not.toBeNull()
    expect(harness.byTestId('suppress-key-Account')).toBeNull()

    harness.unmount()
    harness = await mountWith(SuppressKeyStep, { ...props, failed: true })

    expect(harness.root.querySelector('[role="alert"]')!.textContent).toContain(
      'The keys could not be loaded.',
    )
  })
})
