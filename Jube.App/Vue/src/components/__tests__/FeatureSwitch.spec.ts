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
import FeatureSwitch from '../FeatureSwitch.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('FeatureSwitch', () => {
  it('shows an on switch with the on word', async () => {
    harness = await mountWith(FeatureSwitch, { name: 'cache', label: 'Cache', on: true })

    const input = harness.byTestId('field-cache') as HTMLInputElement

    expect(input.checked).toBe(true)
    expect(input.getAttribute('aria-label')).toBe('Cache')
    expect(harness.root.textContent).toContain('On')
  })

  it('shows an off switch with the off word', async () => {
    harness = await mountWith(FeatureSwitch, { name: 'cache', label: 'Cache', on: false })

    expect((harness.byTestId('field-cache') as HTMLInputElement).checked).toBe(false)
    expect(harness.root.textContent).toContain('Off')
  })

  it('can be disabled', async () => {
    harness = await mountWith(FeatureSwitch, {
      name: 'cache',
      label: 'Cache',
      on: false,
      disabled: true,
    })

    expect((harness.byTestId('field-cache') as HTMLInputElement).disabled).toBe(true)
  })

  it('emits its name and the new state when toggled on', async () => {
    harness = await mountWith(FeatureSwitch, { name: 'cache', label: 'Cache', on: false }, [
      'change',
    ])

    harness.byTestId('field-cache')!.click()

    expect(harness.mounted.emitted.change).toEqual([['cache', true]])
  })

  it('emits its name and false when toggled off', async () => {
    harness = await mountWith(FeatureSwitch, { name: 'cache', label: 'Cache', on: true }, [
      'change',
    ])

    harness.byTestId('field-cache')!.click()

    expect(harness.mounted.emitted.change).toEqual([['cache', false]])
  })
})
