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
import { mountWith, type Harness } from '../../../cases/checklist/__tests__/support'
import DurationField from '../DurationField.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const base = { label: 'Due in', testid: 'due' }
const amount = () => harness!.byTestId('due-amount') as HTMLInputElement
const unit = () => harness!.byTestId('due-unit') as HTMLSelectElement

function type(value: string): void {
  amount().value = value
  amount().dispatchEvent(new Event('input', { bubbles: true }))
  amount().dispatchEvent(new Event('change', { bubbles: true }))
}

describe('DurationField', () => {
  it('shows an iso duration as an amount and a unit', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT90M' })

    expect(amount().value).toBe('90')
    expect(unit().value).toBe('minutes')
  })

  it('reads hours and days', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'P3D' })

    expect(amount().value).toBe('3')
    expect(unit().value).toBe('days')
  })

  it('starts empty in hours when there is no duration', async () => {
    harness = await mountWith(DurationField, { ...base, iso: '' })

    expect(amount().value).toBe('')
    expect(unit().value).toBe('hours')
  })

  it('is labelled by its caption', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT2H' })

    expect(harness.root.querySelector('legend')!.textContent).toBe('Due in')
    expect(amount().getAttribute('aria-label')).toBe('Due in')
  })

  it('reports the iso duration when the amount is changed', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT2H' }, ['change'])

    type('5')

    expect(harness.mounted.emitted.change).toEqual([['PT5H']])
  })

  it('reports the iso duration when the unit is changed', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT2H' }, ['change'])

    unit().value = 'days'
    unit().dispatchEvent(new Event('change', { bubbles: true }))

    expect(harness.mounted.emitted.change).toEqual([['P2D']])
  })

  it('reports null when the amount is cleared', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT2H' }, ['change'])

    type('')

    expect(harness.mounted.emitted.change).toEqual([[null]])
  })

  it('reports nothing and says so when the amount is beyond the ceiling or not a whole number', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT2H', max: 48 }, ['change'])

    type('49')
    await harness.settle()

    expect(harness.mounted.emitted.change).toBeUndefined()
    expect(harness.root.querySelector('[role="alert"]')!.textContent).toContain('48')
    expect(amount().getAttribute('aria-invalid')).toBe('true')

    type('1.5')
    await harness.settle()

    expect(harness.mounted.emitted.change).toBeUndefined()
  })

  it('offers only the units it is given', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT2H', units: ['hours', 'days'] })

    expect([...unit().options].map((option) => option.value)).toEqual(['hours', 'days'])
  })

  it('says a duration it cannot show as an amount and a unit is kept as it is', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'P1W' })

    expect(harness.byTestId('due-other')!.textContent).toContain('P1W')
  })

  it('follows the duration when it is changed from outside', async () => {
    harness = await mountWith(DurationField, { ...base, iso: 'PT2H' })

    harness.mounted.setProps({ iso: 'P4D' })
    await harness.settle()

    expect(amount().value).toBe('4')
    expect(unit().value).toBe('days')
  })
})
