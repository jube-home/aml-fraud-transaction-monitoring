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

import { describe, expect, it } from 'vitest'
import { outcomeCondition, safeVariable, verdictCondition } from '../conditions'
import { outcomeVariable, resultVariable, safeVariable as toolSafeVariable } from '../toolSteps'
import fixture from './processVariablePrefixFixture.json'

describe('process variable prefix', () => {
  it.each(fixture.cases)('sanitises $id the way the server does', ({ id, sanitised }) => {
    expect(safeVariable(id)).toBe(sanitised)
    expect(toolSafeVariable(id)).toBe(sanitised)
  })

  it('builds every variable from the one sanitised prefix', () => {
    for (const { id, sanitised } of fixture.cases) {
      expect(outcomeVariable(id)).toBe(`${sanitised}_outcome`)
      expect(resultVariable(id)).toBe(`${sanitised}_result`)
      expect(outcomeCondition(id, 'ok')).toContain(`${sanitised}_outcome`)
      expect(verdictCondition(id, 'ok')).toContain(`${sanitised}_verdict`)
    }
  })
})
