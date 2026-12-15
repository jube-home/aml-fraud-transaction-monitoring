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
import { conversationHealth } from '../conversationHealth'
import { runRow } from './runFixtures'

describe('conversationHealth', () => {
  it('is on track, proportionate and empty for a conversation with no runs', () => {
    expect(conversationHealth([])).toEqual({
      turns: 0,
      level: 'OnTrack',
      effort: 'Proportionate',
      states: [],
      live: 0,
      inputTokens: 0,
      outputTokens: 0,
      cachedInputTokens: 0,
      cachedPercent: 0,
      cost: null,
      durationMs: 0,
      modelMs: 0,
      toolMs: 0,
      failedToolCalls: 0,
      repeatedToolCalls: 0,
      guardRejections: 0,
      toolCalls: 0,
      badges: [],
      unaddressed: 0,
      flagged: 0,
    })
  })

  it('takes the worst level and the heaviest effort from the peaks, not from where each run ended', () => {
    const health = conversationHealth([
      runRow({ healthLevel: 'OnTrack', peakHealthLevel: 'OffTrack' }),
      runRow({ rootRunId: 12, peakHealthLevel: 'Watching', peakHealthEffort: 'Heavy' }),
      runRow({ rootRunId: 13, healthEffort: 'Extreme' }),
    ])

    expect(health.level).toBe('OffTrack')
    expect(health.effort).toBe('Heavy')
  })

  it('counts the runs by state in the order of the states and the live ones apart', () => {
    const health = conversationHealth([
      runRow({ stateId: 3 }),
      runRow({ rootRunId: 12, stateId: 1 }),
      runRow({ rootRunId: 13, stateId: 2 }),
      runRow({ rootRunId: 14, stateId: 2 }),
    ])

    expect(health.turns).toBe(4)
    expect(health.live).toBe(1)
    expect(health.states).toEqual([
      { state: 'Live', count: 1 },
      { state: 'Completed', count: 2 },
      { state: 'WrappedUp', count: 1 },
    ])
  })

  it('adds up tokens, time and tool calls and works out the share of input read from cache', () => {
    const health = conversationHealth([
      runRow({ modelMs: 8000, toolMs: 3000, failedToolCalls: 1, guardRejections: 2 }),
      runRow({
        rootRunId: 12,
        durationMs: null,
        inputTokens: 500,
        outputTokens: 50,
        cachedInputTokens: 600,
        modelMs: 1000,
        repeatedToolCalls: 3,
      }),
    ])

    expect(health.inputTokens).toBe(4000)
    expect(health.outputTokens).toBe(300)
    expect(health.cachedInputTokens).toBe(2000)
    expect(health.cachedPercent).toBe(50)
    expect(health.durationMs).toBe(12_500)
    expect(health.modelMs).toBe(9000)
    expect(health.toolMs).toBe(3000)
    expect(health.toolCalls).toBe(8)
    expect(health.failedToolCalls).toBe(1)
    expect(health.repeatedToolCalls).toBe(3)
    expect(health.guardRejections).toBe(2)
  })

  it('has no cost when no run was costed and adds only the costed runs otherwise', () => {
    expect(conversationHealth([runRow({ cost: null })]).cost).toBeNull()
    expect(
      conversationHealth([runRow({ cost: 0.25 }), runRow({ rootRunId: 12, cost: null })]).cost,
    ).toBe(0.25)
    expect(conversationHealth([runRow({ cost: 0 })]).cost).toBe(0)
  })

  it('counts the runs that earned each badge, in the order of the badges', () => {
    const health = conversationHealth([
      runRow({ health: ['WrapUp', 'RetryLoop'] }),
      runRow({ rootRunId: 12, health: ['RetryLoop'] }),
      runRow({ rootRunId: 13 }),
    ])

    expect(health.badges).toEqual([
      { flag: 'RetryLoop', count: 2 },
      { flag: 'WrapUp', count: 1 },
    ])
  })

  it('counts the answers that fell short of the request and the ones a person flagged', () => {
    const health = conversationHealth([
      runRow({ verdict: 'Yes' }),
      runRow({ rootRunId: 12, verdict: 'Partial', flagged: true }),
      runRow({ rootRunId: 13, verdict: 'No' }),
      runRow({ rootRunId: 14, flagged: true }),
    ])

    expect(health.unaddressed).toBe(2)
    expect(health.flagged).toBe(2)
  })
})
