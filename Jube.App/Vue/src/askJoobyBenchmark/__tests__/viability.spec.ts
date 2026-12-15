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
import { formatViability, viabilityComponentKey, type Viability } from '../modelBenchmarkApi'

const plain = (value: number): string => String(value)

function viability(patch: Partial<Viability> = {}): Viability {
  return {
    score: 74,
    low: 68,
    high: 80,
    noBaseline: false,
    tooFewAsks: false,
    gateFailures: [],
    components: [{ name: 'ToolRecall', weight: 50, value: 80 }],
    version: 1,
    baselineWeak: false,
    partial: false,
    ...patch,
  }
}

describe('formatViability', () => {
  it('shows the score with its band', () => {
    expect(formatViability(viability(), plain)).toBe('74 (68-80)')
  })

  it('shows a dash when there is no score', () => {
    expect(formatViability(viability({ score: null }), plain)).toBe('–')
    expect(formatViability(null, plain)).toBe('–')
  })

  it('shows only the score when the gate holds it at zero', () => {
    expect(
      formatViability(
        viability({ score: 0, low: 0, high: 0, gateFailures: ['ContextWindow'] }),
        plain,
      ),
    ).toBe('0')
  })
})

describe('viabilityComponentKey', () => {
  it('maps each component to its own key', () => {
    expect(viabilityComponentKey('ToolCorrectness')).toBe(
      'askJoobyBenchmark.viability.components.ToolCorrectness',
    )
  })
})
