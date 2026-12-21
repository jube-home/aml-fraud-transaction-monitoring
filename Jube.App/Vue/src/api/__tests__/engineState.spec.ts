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
import { noteProcessEngine, processEngineRefuses } from '../engineState'

afterEach(() => {
  noteProcessEngine(true)
})

describe('engineState', () => {
  it('refuses nothing while the process engine is on or not yet known', () => {
    expect(processEngineRefuses('/api/ProcessTask')).toBe(false)

    noteProcessEngine(true)

    expect(processEngineRefuses('/api/ProcessTask')).toBe(false)
  })

  it('refuses only the process routes once the engine is known to be off', () => {
    noteProcessEngine(false)

    expect(processEngineRefuses('/api/ProcessTask')).toBe(true)
    expect(processEngineRefuses('/api/ProcessInstance/7')).toBe(true)
    expect(processEngineRefuses('/api/Case')).toBe(false)
    expect(processEngineRefuses('/api/Me')).toBe(false)
  })
})
