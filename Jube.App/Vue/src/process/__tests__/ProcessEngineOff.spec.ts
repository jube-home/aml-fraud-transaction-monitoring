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
import ProcessEngineOff from '../ProcessEngineOff.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
})

describe('ProcessEngineOff', () => {
  it('says the process engine is off as a note, not an alert', async () => {
    harness = await mountWith(ProcessEngineOff, {})

    const note = harness.byTestId('process-engine-off')!

    expect(note.getAttribute('role')).toBe('note')
    expect(note.textContent).toContain('The process engine is off')
  })
})
