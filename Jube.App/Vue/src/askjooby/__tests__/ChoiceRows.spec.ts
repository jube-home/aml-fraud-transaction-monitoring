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
import { mountWith } from '../../cases/checklist/__tests__/support'
import ChoiceRows from '../ChoiceRows.vue'

let harness: Awaited<ReturnType<typeof mountWith>> | undefined

afterEach(() => harness?.unmount())

const rows = async (exclusive: boolean, onToggle = vi.fn()) => {
  harness = await mountWith(ChoiceRows, {
    options: ['Yes', 'No'],
    selected: ['Yes'],
    hint: '',
    optional: false,
    exclusive,
    onToggle,
  })

  return harness.root
}

describe('ChoiceRows', () => {
  it('offers radio buttons when only one option can hold', async () => {
    const toggled = vi.fn()
    const element = await rows(true, toggled)

    expect(element.querySelectorAll('input[type=radio]')).toHaveLength(2)
    expect(element.querySelectorAll('input[type=checkbox]')).toHaveLength(0)

    element.querySelectorAll('input')[1]!.click()

    expect(toggled).toHaveBeenCalledWith('No')
  })

  it('keeps checkboxes when several options can hold', async () => {
    expect((await rows(false)).querySelectorAll('input[type=checkbox]')).toHaveLength(2)
  })
})
