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

import { describe, expect, it, vi } from 'vitest'
import { ref } from 'vue'
import { countOverlayType, createMarkers, frequencyBucket, frequencyClass } from '../tryItMarkers'
import type { BacktestResult, DryRunResult } from '../tryItApi'

vi.mock('../tryIt.css', () => ({}))

function fakeHandle(known: string[]) {
  const addMarker = vi.fn()
  const removeMarker = vi.fn()
  const add = vi.fn(() => 'o')
  const remove = vi.fn()

  const modeler = {
    get: (name: string) => {
      switch (name) {
        case 'canvas':
          return { addMarker, removeMarker }
        case 'elementRegistry':
          return {
            get: (id: string) => (known.includes(id) ? { id, businessObject: {} } : undefined),
          }
        default:
          return { add, remove }
      }
    },
  }

  return { handle: { modeler: ref(modeler) } as never, addMarker, removeMarker, add, remove }
}

function dry(patch: Partial<DryRunResult> = {}): DryRunResult {
  return {
    ran: true,
    findings: [],
    completed: true,
    outcome: 'Done',
    outcomeElementId: 'end',
    problem: null,
    steps: [
      {
        sequence: 1,
        elementId: 'start',
        name: 's',
        kind: 'startEvent',
        sentence: 'x',
        flowId: null,
      },
      { sequence: 2, elementId: 'end', name: 'e', kind: 'endEvent', sentence: 'y', flowId: null },
    ],
    flowsTaken: ['f1', 'f1'],
    variables: [],
    decisions: [],
    simulated: [],
    unreached: [],
    ...patch,
  }
}

describe('tryItMarkers', () => {
  it('buckets a branch by its share of the cases that reached its gateway', () => {
    expect(frequencyBucket(0, 10)).toBe(0)
    expect(frequencyBucket(1, 100)).toBe(1)
    expect(frequencyBucket(5, 10)).toBe(2)
    expect(frequencyBucket(7, 10)).toBe(3)
    expect(frequencyBucket(10, 10)).toBe(4)
    expect(frequencyBucket(3, 0)).toBe(0)
    expect(frequencyClass(3)).toBe('jube-try-freq-3')
  })

  it('marks the visited steps, each flow once, and the step the walk stopped at', () => {
    const fake = fakeHandle(['start', 'end', 'f1', 'bad'])

    createMarkers(fake.handle).dryRun(
      dry({ problem: { elementId: 'bad', code: 'x', message: 'm' } }),
    )

    expect(fake.addMarker.mock.calls).toEqual([
      ['start', 'jube-try-visited'],
      ['end', 'jube-try-visited'],
      ['f1', 'jube-try-flow'],
      ['bad', 'jube-try-problem'],
    ])
  })

  it('skips elements the diagram no longer has', () => {
    const fake = fakeHandle(['start'])

    createMarkers(fake.handle).dryRun(dry())

    expect(fake.addMarker.mock.calls).toEqual([['start', 'jube-try-visited']])
  })

  it('clears what it placed, and the count overlays, before a new run and when asked', () => {
    const fake = fakeHandle(['start', 'end', 'f1'])
    const markers = createMarkers(fake.handle)

    markers.dryRun(dry())
    markers.dryRun(dry())

    expect(fake.removeMarker).toHaveBeenCalledWith('start', 'jube-try-visited')
    expect(fake.remove).toHaveBeenCalledWith({ type: countOverlayType })

    fake.removeMarker.mockClear()
    markers.clear()

    expect(fake.removeMarker).toHaveBeenCalledTimes(3)

    fake.removeMarker.mockClear()
    markers.clear()

    expect(fake.removeMarker).not.toHaveBeenCalled()
  })

  it('shades each branch by frequency within its gateway, counts it, and marks stopped steps', () => {
    const fake = fakeHandle(['a', 'b', 'c', 'g'])

    const result: BacktestResult = {
      ran: true,
      findings: [],
      sampled: 10,
      completed: 9,
      stopped: 1,
      outcomes: [],
      branches: [
        { flowId: 'a', name: 'A', fromElementId: 'g', fromName: 'G', count: 9 },
        { flowId: 'b', name: 'B', fromElementId: 'g', fromName: 'G', count: 1 },
        { flowId: 'c', name: 'C', fromElementId: 'g', fromName: 'G', count: 0 },
      ],
      neverReached: [],
      stoppedCases: [{ caseId: 1, caseKeyValue: 'k', elementId: 'g', code: 'x', message: 'm' }],
    }

    createMarkers(fake.handle).backtest(result)

    expect(fake.addMarker.mock.calls).toEqual([
      ['a', 'jube-try-freq-4'],
      ['b', 'jube-try-freq-1'],
      ['c', 'jube-try-freq-0'],
      ['g', 'jube-try-problem'],
    ])
    expect(fake.add).toHaveBeenCalledTimes(3)
    expect(fake.add.mock.calls[0]).toEqual([
      'a',
      countOverlayType,
      expect.objectContaining({ position: { left: 0, top: 0 } }),
    ])
  })

  it('does nothing when the modeller is not built yet', () => {
    const markers = createMarkers({ modeler: ref(null) } as never)

    expect(() => {
      markers.dryRun(dry())
      markers.clear()
    }).not.toThrow()
  })
})
