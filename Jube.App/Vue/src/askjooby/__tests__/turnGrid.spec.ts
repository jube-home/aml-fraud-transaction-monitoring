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
import type { RunRow } from '../askJoobyRunMonitorApi'
import {
  agentCell,
  answerCell,
  askCell,
  badgeChips,
  continuityMarks,
  costText,
  durationCell,
  gradeChips,
  planCell,
  reliabilityText,
  stateCell,
  timeSplit,
  tokensText,
  turnColumns,
  turnFacts,
  turnHealthCell,
  turnStats,
  verdictClass,
  workCell,
  type TurnGridContext,
} from '../turnGrid'

function run(patch: Partial<RunRow> = {}): RunRow {
  return {
    rootRunId: 31,
    createdUser: 'analyst',
    createdDate: '2026-11-01T10:00:00Z',
    lastActivityDate: null,
    ask: 'Why is this case high risk',
    agent: 'Triage',
    routingStage: null,
    stateId: 2,
    stopReasonId: null,
    stopReason: null,
    durationMs: 65_000,
    inputTokens: 1200,
    outputTokens: 40,
    cachedInputTokens: 2_500_000,
    cost: 0.12345,
    agents: 3,
    toolCalls: 7,
    modelCalls: 5,
    planSteps: 4,
    planStepsDelegated: 3,
    offPlan: 0,
    health: [],
    settingsStamp: null,
    stopRequestedDate: null,
    healthLevel: 'OnTrack',
    healthEffort: 'Proportionate',
    peakHealthLevel: 'OnTrack',
    peakHealthEffort: 'Proportionate',
    processInstanceId: null,
    conversationId: 7,
    modelMs: 0,
    toolMs: 0,
    firstChunkMs: null,
    slowestTool: null,
    slowestToolMs: null,
    failedToolCalls: 0,
    repeatedToolCalls: 0,
    guardRejections: 0,
    verdict: null,
    flagged: false,
    resumeFromRunId: null,
    compacted: false,
    settingsChanged: false,
    ...patch,
  }
}

const t: TurnGridContext['t'] = (key, named) => (named ? `${key}:${JSON.stringify(named)}` : key)

function context(patch: Partial<TurnGridContext> = {}): TurnGridContext {
  return {
    t,
    when: (value) => (value === null ? '' : `when(${value})`),
    turnHref: (id) => `/conversations?path=conversation:7/run:${id}`,
    processHref: (id) => `/process/${id}`,
    open: vi.fn(),
    openProcess: vi.fn(),
    ...patch,
  }
}

const byTestId = (root: Element, id: string) =>
  root.matches(`[data-testid="${id}"]`) ? root : root.querySelector(`[data-testid="${id}"]`)

describe('askCell', () => {
  it('links the ask to its run and opens it in place on a plain click', () => {
    const open = vi.fn()
    const anchor = byTestId(askCell(run(), context({ open })), 'turns-open-31')!
    const click = new MouseEvent('click', { button: 0, bubbles: true, cancelable: true })

    anchor.dispatchEvent(click)

    expect(anchor.getAttribute('href')).toBe('/conversations?path=conversation:7/run:31')
    expect(anchor.textContent).toBe('Why is this case high risk')
    expect(open).toHaveBeenCalledWith(31)
    expect(click.defaultPrevented).toBe(true)
  })

  it('leaves a modified click to the browser', () => {
    const open = vi.fn()
    const anchor = byTestId(askCell(run(), context({ open })), 'turns-open-31')!
    const click = new MouseEvent('click', {
      button: 0,
      ctrlKey: true,
      bubbles: true,
      cancelable: true,
    })

    anchor.addEventListener('click', (event) => event.preventDefault())
    anchor.dispatchEvent(click)

    expect(open).not.toHaveBeenCalled()
  })

  it('has no process link for a run that did not come from a process', () => {
    expect(byTestId(askCell(run(), context()), 'turns-process-31')).toBeNull()
  })

  it('links back to the process a run came from and opens it on a click', () => {
    const openProcess = vi.fn()
    const anchor = byTestId(
      askCell(run({ processInstanceId: 9 }), context({ openProcess })),
      'turns-process-31',
    )!

    anchor.dispatchEvent(new MouseEvent('click', { button: 0, bubbles: true, cancelable: true }))

    expect(anchor.getAttribute('href')).toBe('/process/9')
    expect(anchor.textContent).toBe('askJoobyRuns.detail.fromProcess:{"id":9}')
    expect(openProcess).toHaveBeenCalledWith(9)
  })

  it('has no continuity line for a run that stands on its own', () => {
    expect(byTestId(askCell(run(), context()), 'turns-continuity-31')).toBeNull()
  })

  it('marks a run that continued another, followed a summary or ran under changed settings', () => {
    const line = byTestId(
      askCell(run({ resumeFromRunId: 30, compacted: true, settingsChanged: true }), context()),
      'turns-continuity-31',
    )!

    expect([...line.children].map((mark) => mark.textContent)).toEqual([
      'askJoobyConversations.runs.continued:{"id":30}',
      'askJoobyConversations.runs.summarised',
      'askJoobyConversations.runs.settingsChanged',
    ])
  })
})

describe('continuityMarks', () => {
  it('is empty for an ordinary run and names only the marks that apply', () => {
    expect(continuityMarks(run(), t)).toEqual([])
    expect(continuityMarks(run({ settingsChanged: true }), t)).toEqual([
      'askJoobyConversations.runs.settingsChanged',
    ])
  })
})

describe('agentCell', () => {
  it('shows the agent and nothing about routing when there is no routing stage', () => {
    expect(agentCell(run(), context()).textContent).toBe('Triage')
  })

  it('shows the routing stage under the agent', () => {
    const cell = agentCell(run({ routingStage: 'Fallback' }), context())

    expect(cell.textContent).toBe('TriageaskJoobyRuns.stages.Fallback')
  })

  it('shows nothing for a run with no agent yet', () => {
    expect(agentCell(run({ agent: null }), context()).textContent).toBe('')
  })
})

describe('stateCell', () => {
  it('shows the state as a badge coloured for the state', () => {
    const badge = byTestId(stateCell(run({ stateId: 2 }), context()), 'turns-state-31')

    expect(badge?.textContent).toBe('askJoobyRuns.states.Completed')
    expect(badge?.className).toContain('badge-success')
  })

  it('adds the stop reason for a run that did not complete', () => {
    const cell = stateCell(run({ stateId: 4, stopReason: 'UserRequested' }), context())

    expect(cell.textContent).toContain('askJoobyRuns.stopReasons.UserRequested')
  })

  it('leaves out the stop reason for a completed run', () => {
    const cell = stateCell(run({ stateId: 2, stopReason: 'UserRequested' }), context())

    expect(cell.textContent).not.toContain('stopReasons')
  })
})

describe('timeSplit and durationCell', () => {
  it('says nothing about the split when no model or tool time was recorded', () => {
    expect(timeSplit(run(), t)).toBe('')
    expect(durationCell(run(), context()).children).toHaveLength(1)
    expect(durationCell(run(), context()).textContent).toBe('1 min 5 s')
  })

  it('splits the time between the model and the tools under the duration', () => {
    const row = run({ modelMs: 40_000, toolMs: 900 })

    expect(timeSplit(row, t)).toBe(
      'askJoobyConversations.runs.timeSplit:{"model":"40.0 s","tools":"900 ms"}',
    )
    expect(durationCell(row, context()).children).toHaveLength(2)
  })

  it('is blank for a run with no duration yet', () => {
    expect(durationCell(run({ durationMs: null }), context()).textContent).toBe('')
  })
})

describe('tokensText and costText', () => {
  it('shortens input, output and cached tokens into thousands and millions', () => {
    expect(tokensText(run())).toBe('1.2k / 40 / 2.5M')
  })

  it('shows cost to four decimals and nothing when the cost is unknown', () => {
    expect(costText(0.12345)).toBe('0.1235')
    expect(costText(0)).toBe('0.0000')
    expect(costText(null)).toBe('')
    expect(costText('3')).toBe('')
  })
})

describe('reliabilityText and workCell', () => {
  it('is empty when every call worked once', () => {
    expect(reliabilityText(run(), t)).toBe('')
    expect(byTestId(workCell(run(), context()), 'turns-reliability-31')).toBeNull()
    expect(workCell(run(), context()).textContent).toBe('3 / 7')
  })

  it('counts the failed, repeated and guard refused calls that there were', () => {
    const row = run({ failedToolCalls: 2, guardRejections: 1 })

    expect(reliabilityText(row, t)).toBe(
      'askJoobyConversations.runs.failedCalls:{"count":2} · askJoobyConversations.runs.guardRejections:{"count":1}',
    )
    expect(reliabilityText(run({ repeatedToolCalls: 3 }), t)).toBe(
      'askJoobyConversations.runs.repeatedCalls:{"count":3}',
    )

    const line = byTestId(workCell(row, context()), 'turns-reliability-31')!

    expect(line.className).toContain('text-error')
    expect(line.textContent).toContain('failedCalls')
  })
})

describe('planCell', () => {
  it('shows the delegated steps over the plan steps', () => {
    expect(planCell(run(), context()).textContent).toBe('3/4')
  })

  it('names the off plan count when there is one', () => {
    const cell = planCell(run({ offPlan: 2 }), context())

    expect(cell.textContent).toContain('askJoobyRuns.offPlan:{"count":2}')
  })

  it('is blank when the run has no plan', () => {
    expect(planCell(run({ planSteps: 0, planStepsDelegated: 0 }), context()).textContent).toBe('')
  })
})

describe('gradeChips and turnHealthCell', () => {
  it('shows the level chip only for an on track, proportionate run', () => {
    const chips = byTestId(turnHealthCell(run(), context()), 'turns-health-31')!

    expect(chips.children).toHaveLength(1)
    expect(chips.textContent).toBe('turnHealth.levels.OnTrack')
    expect(chips.children[0]!.className).toContain('badge-success')
  })

  it('adds an effort chip when the effort is not proportionate', () => {
    const chips = byTestId(
      turnHealthCell(run({ healthEffort: 'Heavy' }), context()),
      'turns-health-31',
    )!

    expect(chips.children).toHaveLength(2)
    expect(chips.children[1]!.textContent).toBe('turnHealth.efforts.Heavy')
  })

  it('mentions the peak level when it differs from the current one', () => {
    const cell = turnHealthCell(
      run({ healthLevel: 'OnTrack', peakHealthLevel: 'OffTrack' }),
      context(),
    )

    expect(cell.textContent).toContain('turnHealth.peakLevel')
    expect(cell.textContent).toContain('turnHealth.levels.OffTrack')
  })

  it('does not mention the peak level when it is the same', () => {
    expect(turnHealthCell(run(), context()).textContent).not.toContain('peakLevel')
  })

  it('carries the test id it is given and colours each chip for its grade', () => {
    const chips = gradeChips('OffTrack', 'Extreme', t, 'anything-9')

    expect(chips.dataset.testid).toBe('anything-9')
    expect(chips.children[0]!.className).toContain('badge-error')
    expect(chips.children[1]!.className).toContain('badge-error badge-outline')
  })
})

describe('badgeChips', () => {
  it('shows a badge per health flag with a test id carrying the flag', () => {
    const cell = badgeChips(['RetryLoop', 'WrapUp'], t, 'turns-badge-31')

    expect(byTestId(cell, 'turns-badge-31-RetryLoop')?.className).toContain('badge-error')
    expect(byTestId(cell, 'turns-badge-31-WrapUp')?.className).toContain('badge-warning')
    expect(byTestId(cell, 'turns-badge-31-WrapUp')?.textContent).toBe('askJoobyRuns.health.WrapUp')
    expect(cell.children).toHaveLength(2)
  })

  it('is empty for a run with no flags', () => {
    expect(badgeChips([], t, 'turns-badge-31').children).toHaveLength(0)
  })
})

describe('answerCell', () => {
  it('is empty when the answer was neither checked nor flagged', () => {
    expect(byTestId(answerCell(run(), context()), 'turns-answer-31')!.children).toHaveLength(0)
  })

  it('shows the verdict of the check coloured for how well the answer addressed the request', () => {
    const cell = answerCell(run({ verdict: 'Partial' }), context())

    expect(cell.textContent).toBe('askJoobyConversations.runs.verdicts.Partial')
    expect(cell.children[0]!.className).toContain('badge-warning')
    expect(verdictClass('Yes')).toBe('badge-success')
    expect(verdictClass('No')).toBe('badge-error')
  })

  it('adds the not what was asked mark in words, not only colour', () => {
    const cell = answerCell(run({ verdict: 'Yes', flagged: true }), context())

    expect(cell.children).toHaveLength(2)
    expect(cell.children[1]!.textContent).toBe('askJoobyConversations.marks.flagged')
  })
})

describe('turnColumns', () => {
  it('lists the thirteen columns in order ending with the pinned action', () => {
    const columns = turnColumns(context())

    expect(columns.map((column) => column.field)).toEqual([
      'createdDate',
      'ask',
      'agent',
      'stateId',
      'healthLevel',
      'health',
      'verdict',
      'durationMs',
      'inputTokens',
      'cost',
      'agents',
      'planSteps',
      '',
    ])
    expect(columns.at(-1)!.pinned).toBe(true)
    expect(columns.at(-1)!.actions?.({})).toEqual([{ id: 'open', label: 'crud.open' }])
  })

  it('formats the start and the cost and tolerates values of the wrong type', () => {
    const columns = turnColumns(context())

    expect(columns[0]!.format?.('2026-11-01T10:00:00Z')).toBe('when(2026-11-01T10:00:00Z)')
    expect(columns[0]!.format?.(5)).toBe('')
    expect(columns[9]!.format?.(1.5)).toBe('1.5000')
  })

  it('draws every rich column from the row', () => {
    const columns = turnColumns(context())
    const row = run({ health: ['Drift'], verdict: 'No' })

    expect(columns[1]!.draw?.(row).textContent).toContain('Why is this case high risk')
    expect(columns[2]!.draw?.(row).textContent).toBe('Triage')
    expect(columns[3]!.draw?.(row).textContent).toBe('askJoobyRuns.states.Completed')
    expect(columns[4]!.draw?.(row).textContent).toBe('turnHealth.levels.OnTrack')
    expect(byTestId(columns[5]!.draw!(row), 'turns-badge-31-Drift')).not.toBeNull()
    expect(columns[6]!.draw?.(row).textContent).toBe('askJoobyConversations.runs.verdicts.No')
    expect(columns[7]!.draw?.(row).textContent).toBe('1 min 5 s')
    expect(columns[8]!.draw?.(row).textContent).toBe('1.2k / 40 / 2.5M')
    expect(columns[10]!.draw?.(row).textContent).toBe('3 / 7')
    expect(columns[11]!.draw?.(row).textContent).toBe('3/4')
  })
})

describe('turnStats', () => {
  it('lists where the time went, the tokens, the cost and the work', () => {
    expect(
      turnStats(run({ modelMs: 40_000, toolMs: 20_000, firstChunkMs: 600 }), context()),
    ).toEqual([
      { label: 'askJoobyRuns.col.duration', value: '1 min 5 s' },
      { label: 'askJoobyConversations.runs.modelTime', value: '40.0 s' },
      { label: 'askJoobyConversations.runs.toolTime', value: '20.0 s' },
      { label: 'askJoobyRuns.detail.firstChunk', value: '600 ms' },
      { label: 'askJoobyRuns.col.tokens', value: '1.2k / 40 / 2.5M' },
      { label: 'askJoobyRuns.col.cost', value: '0.1235' },
      { label: 'askJoobyRuns.col.work', value: '3 / 7' },
    ])
  })

  it('shows dashes for an unknown duration, first output and cost', () => {
    const stats = turnStats(run({ durationMs: null, cost: null }), context())

    expect(stats[0]!.value).toBe('—')
    expect(stats[3]!.value).toBe('—')
    expect(stats[5]!.value).toBe('—')
  })

  it('names the slowest tool under the tool time', () => {
    const stats = turnStats(run({ slowestTool: 'RunSqlQuery', slowestToolMs: 2500 }), context())

    expect(stats[2]!.hint).toBe(
      'askJoobyConversations.runs.slowest:{"tool":"RunSqlQuery","time":"2.5 s"}',
    )
  })

  it('turns the work figure to the error tone with the wasted calls spelt out', () => {
    const stats = turnStats(run({ repeatedToolCalls: 2 }), context())

    expect(stats[6]).toEqual({
      label: 'askJoobyRuns.col.work',
      value: '3 / 7',
      hint: 'askJoobyConversations.runs.repeatedCalls:{"count":2}',
      tone: 'error',
    })
  })
})

describe('turnFacts', () => {
  it('lists the ask and the start', () => {
    expect(turnFacts(run(), context())).toEqual([
      { label: 'askJoobyRuns.col.ask', value: 'Why is this case high risk' },
      { label: 'askJoobyRuns.col.started', value: 'when(2026-11-01T10:00:00Z)' },
    ])
  })

  it('adds the continuity marks, the settings stamp and the prompt additions fingerprint when there are any', () => {
    const facts = turnFacts(
      run({ compacted: true, settingsStamp: 'abc123', promptAdditionsHash: 'ff00' }),
      context(),
    )

    expect(facts.slice(2)).toEqual([
      {
        label: 'askJoobyConversations.runs.continuity',
        value: 'askJoobyConversations.runs.summarised',
      },
      { label: 'askJoobyRuns.detail.stamp', value: 'abc123', mono: true },
      { label: 'askJoobyRuns.detail.promptAdditions', value: 'ff00', mono: true },
    ])
  })
})
