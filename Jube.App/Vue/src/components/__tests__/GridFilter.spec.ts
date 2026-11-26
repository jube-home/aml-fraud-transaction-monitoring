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
import GridFilter from '../GridFilter.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('GridFilter', () => {
  it('shows the current value in a labelled search box', async () => {
    harness = await mountWith(GridFilter, { modelValue: 'acme' })

    const input = harness.byTestId('grid-filter') as HTMLInputElement

    expect(input.value).toBe('acme')
    expect(input.type).toBe('search')
    expect(harness.root.querySelector('label')?.textContent).toContain('Filter')
  })

  it('uses the label and test id it is given', async () => {
    harness = await mountWith(GridFilter, {
      modelValue: '',
      label: 'Find a rule',
      testid: 'rule-filter',
    })

    expect(harness.byTestId('rule-filter')).not.toBeNull()
    expect(harness.byTestId('grid-filter')).toBeNull()
    expect(harness.root.querySelector('label')?.textContent).toContain('Find a rule')
  })

  it('ties the label to the input', async () => {
    harness = await mountWith(GridFilter, { modelValue: '' })

    const label = harness.root.querySelector('label')!
    const input = harness.byTestId('grid-filter')!

    expect(label.htmlFor).toBe(input.id)
    expect(input.id).not.toBe('')
  })

  it('emits the typed text as the new value', async () => {
    harness = await mountWith(GridFilter, { modelValue: '' }, ['update:modelValue'])

    const input = harness.byTestId('grid-filter') as HTMLInputElement

    input.value = 'bank'
    input.dispatchEvent(new Event('input', { bubbles: true }))

    expect(harness.mounted.emitted['update:modelValue']).toEqual([['bank']])
  })
})
