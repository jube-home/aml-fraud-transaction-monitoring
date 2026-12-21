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
import SuppressConfirmStep from '../SuppressConfirmStep.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const props = {
  overrideKey: 'Account',
  overrideValue: 'ACC-1',
  targets: [
    { entityAnalysisModelGuid: 'm-1', ruleName: null, overrideKind: 0 },
    { entityAnalysisModelGuid: 'm-1', ruleName: 'Velocity', overrideKind: 1 },
    { entityAnalysisModelGuid: 'm-unknown', ruleName: null, overrideKind: 0 },
  ],
  names: { 'm-1': 'Fraud' },
  keys: [],
  reason: 'Known customer',
  expiry: '2026-12-01T10:00',
  drafting: false,
  expiryInvalid: false,
}

describe('SuppressConfirmStep', () => {
  it('lists each model and rule being overridden with its kind, naming a model by guid when its name is unknown', async () => {
    harness = await mountWith(SuppressConfirmStep, props)

    const lines = [...harness.byTestId('suppress-confirm-targets')!.querySelectorAll('li')].map(
      (line) =>
        [...line.querySelectorAll('span')]
          .map((span) => span.textContent!.replace(/[\u2068\u2069]/g, ''))
          .join(' '),
    )

    expect(lines).toEqual(['Suppress Fraud', 'Force Fraud / Velocity', 'Suppress m-unknown'])
  })

  it('says what key and value it applies to and that it reaches every case with the value', async () => {
    harness = await mountWith(SuppressConfirmStep, props)

    expect(harness.byTestId('suppress-confirm')!.textContent).toContain('ACC-1')
    expect(harness.byTestId('suppress-confirm-reach')!.textContent).toContain(
      'every case that carries this value',
    )
  })

  it('shows the expiry and reason it was given', async () => {
    harness = await mountWith(SuppressConfirmStep, props)

    expect((harness.byTestId('suppress-expiry') as HTMLInputElement).value).toBe('2026-12-01T10:00')
    expect((harness.byTestId('suppress-reason') as HTMLTextAreaElement).value).toBe(
      'Known customer',
    )
  })

  it('reports an edited reason and an edited expiry', async () => {
    harness = await mountWith(SuppressConfirmStep, props, ['update:reason', 'update:expiry'])

    const reason = harness.byTestId('suppress-reason') as HTMLTextAreaElement
    const expiry = harness.byTestId('suppress-expiry') as HTMLInputElement

    reason.value = 'New reason'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    expiry.value = '2027-01-01T00:00'
    expiry.dispatchEvent(new Event('input', { bubbles: true }))

    expect(harness.mounted.emitted['update:reason']).toEqual([['New reason']])
    expect(harness.mounted.emitted['update:expiry']).toEqual([['2027-01-01T00:00']])
  })

  it('says the expiry must be in the future only when it is not', async () => {
    harness = await mountWith(SuppressConfirmStep, props)

    expect(harness.root.querySelector('[role="alert"]')).toBeNull()

    harness.unmount()
    harness = await mountWith(SuppressConfirmStep, { ...props, expiryInvalid: true })

    expect(harness.root.querySelector('[role="alert"]')!.textContent).toContain(
      'The expiry must be in the future.',
    )
  })

  it('says the reason is being drafted while it is, and otherwise that it is editable and required', async () => {
    harness = await mountWith(SuppressConfirmStep, { ...props, drafting: true })

    expect(harness.root.textContent).toContain('Drafting the reason from the facts')

    harness.unmount()
    harness = await mountWith(SuppressConfirmStep, props)

    expect(harness.root.textContent).toContain('Built from the facts and editable. Required.')
  })
})
