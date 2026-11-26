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
  askCell,
  costText,
  healthCell,
  planCell,
  runColumns,
  runFacts,
  runStats,
  startedCell,
  stateCell,
  tokensText,
  turnHealthCell,
  type RunGridContext,
} from '../runGrid'

function run(patch: Partial<RunRow> = {}): RunRow {
  return {
    rootRunId: 31,
    tenantRegistryId: null,
    tenantName: null,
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
    ...patch,
  }
}

function context(patch: Partial<RunGridContext> = {}): RunGridContext {
  return {
    t: (key, named) => (named ? `${key}:${JSON.stringify(named)}` : key),
    landlord: false,
    when: (value) => (value === null ? '' : `when(${value})`),
    runHref: (id) => `/askjooby/runs/${id}`,
    processHref: (id) => `/process/${id}`,
    open: vi.fn(),
    openProcess: vi.fn(),
    ...patch,
  }
}

const byTestId = (root: Element, id: string) =>
  root.matches(`[data-testid="${id}"]`) ? root : root.querySelector(`[data-testid="${id}"]`)

describe('startedCell', () => {
  it('shows when the run started and who started it', () => {
    const cell = startedCell(run(), context())

    expect(cell.textContent).toContain('when(2026-11-01T10:00:00Z)')
    expect(cell.textContent).toContain('analyst')
  })

  it('shows the tenant only to a landlord and only when the row has one', () => {
    const row = run({ tenantName: 'Acme' })

    expect(
      byTestId(startedCell(row, context({ landlord: true })), 'runs-tenant-31')?.textContent,
    ).toBe('Acme')
    expect(byTestId(startedCell(row, context()), 'runs-tenant-31')).toBeNull()
    expect(byTestId(startedCell(run(), context({ landlord: true })), 'runs-tenant-31')).toBeNull()
  })
})

describe('askCell', () => {
  it('links the ask to its run and opens it in place on a plain click', () => {
    const open = vi.fn()
    const anchor = byTestId(askCell(run(), context({ open })), 'runs-open-31')!
    const click = new MouseEvent('click', { button: 0, bubbles: true, cancelable: true })

    anchor.dispatchEvent(click)

    expect(anchor.getAttribute('href')).toBe('/askjooby/runs/31')
    expect(anchor.textContent).toBe('Why is this case high risk')
    expect(open).toHaveBeenCalledWith(31)
    expect(click.defaultPrevented).toBe(true)
  })

  it('leaves a modified click to the browser', () => {
    const open = vi.fn()
    const anchor = byTestId(askCell(run(), context({ open })), 'runs-open-31')!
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
    expect(byTestId(askCell(run(), context()), 'runs-process-31')).toBeNull()
  })

  it('links back to the process a run came from and opens it on a click', () => {
    const openProcess = vi.fn()
    const anchor = byTestId(
      askCell(run({ processInstanceId: 9 }), context({ openProcess })),
      'runs-process-31',
    )!

    anchor.dispatchEvent(new MouseEvent('click', { button: 0, bubbles: true, cancelable: true }))

    expect(anchor.getAttribute('href')).toBe('/process/9')
    expect(anchor.textContent).toBe('askJoobyRuns.detail.fromProcess:{"id":9}')
    expect(openProcess).toHaveBeenCalledWith(9)
  })
})

describe('agentCell', () => {
  it('shows the agent and nothing about routing when there is no routing stage', () => {
    const cell = agentCell(run(), context())

    expect(cell.textContent).toBe('Triage')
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
    const badge = byTestId(stateCell(run({ stateId: 2 }), context()), 'runs-state-31')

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

describe('turnHealthCell', () => {
  it('shows the level chip only for an on track, proportionate run', () => {
    const chips = byTestId(turnHealthCell(run(), context()), 'runs-turn-health-31')!

    expect(chips.children).toHaveLength(1)
    expect(chips.textContent).toBe('turnHealth.levels.OnTrack')
    expect(chips.children[0]!.className).toContain('badge-success')
  })

  it('adds an effort chip when the effort is not proportionate', () => {
    const chips = byTestId(
      turnHealthCell(run({ healthEffort: 'Heavy' }), context()),
      'runs-turn-health-31',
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
})

describe('healthCell', () => {
  it('shows a badge per health flag with a test id carrying the flag', () => {
    const cell = healthCell(run({ health: ['RetryLoop', 'WrapUp'] }), context())

    expect(byTestId(cell, 'runs-health-31-RetryLoop')?.className).toContain('badge-error')
    expect(byTestId(cell, 'runs-health-31-WrapUp')?.className).toContain('badge-warning')
    expect(cell.children).toHaveLength(2)
  })

  it('is empty for a run with no flags', () => {
    expect(healthCell(run(), context()).children).toHaveLength(0)
  })
})

describe('runColumns', () => {
  it('lists the twelve columns in order ending with the pinned action', () => {
    const columns = runColumns(context())

    expect(columns.map((column) => column.field)).toEqual([
      'createdDate',
      'ask',
      'agent',
      'state',
      'durationMs',
      'inputTokens',
      'cost',
      'agents',
      'planSteps',
      'healthLevel',
      'health',
      '',
    ])
    expect(columns.at(-1)!.pinned).toBe(true)
    expect(columns.at(-1)!.actions?.({})).toEqual([{ id: 'open', label: 'crud.open' }])
  })

  it('formats the duration and the cost and tolerates values of the wrong type', () => {
    const columns = runColumns(context())

    expect(columns[4]!.format?.(65_000)).toBe('1 min 5 s')
    expect(columns[4]!.format?.('x')).toBe('')
    expect(columns[6]!.format?.(1.5)).toBe('1.5000')
  })

  it('draws the token and work columns from the row', () => {
    const columns = runColumns(context())

    expect(columns[5]!.draw?.(run()).textContent).toBe('1.2k / 40 / 2.5M')
    expect(columns[7]!.draw?.(run()).textContent).toBe('3 / 7')
  })
})

describe('runStats', () => {
  it('lists duration, the three token counts, cost and work', () => {
    expect(runStats(run(), context())).toEqual([
      { label: 'askJoobyRuns.col.duration', value: '1 min 5 s' },
      { label: 'askJoobyRuns.detail.input', value: '1.2k' },
      { label: 'askJoobyRuns.detail.output', value: '40' },
      { label: 'askJoobyRuns.detail.cached', value: '2.5M' },
      { label: 'askJoobyRuns.col.cost', value: '0.1235' },
      { label: 'askJoobyRuns.col.work', value: '3 / 7' },
    ])
  })

  it('shows dashes for an unknown duration and cost', () => {
    const stats = runStats(run({ durationMs: null, cost: null }), context())

    expect(stats[0]!.value).toBe('—')
    expect(stats[4]!.value).toBe('—')
  })
})

describe('runFacts', () => {
  it('lists the ask, the start and the user', () => {
    expect(runFacts(run(), context())).toEqual([
      { label: 'askJoobyRuns.col.ask', value: 'Why is this case high risk' },
      { label: 'askJoobyRuns.col.started', value: 'when(2026-11-01T10:00:00Z)' },
      { label: 'askJoobyRuns.filters.user', value: 'analyst' },
    ])
  })

  it('adds the settings stamp in monospace when there is one and a dash for an unknown user', () => {
    const facts = runFacts(run({ settingsStamp: 'abc123', createdUser: null }), context())

    expect(facts[2]!.value).toBe('—')
    expect(facts[3]).toEqual({ label: 'askJoobyRuns.detail.stamp', value: 'abc123', mono: true })
  })
})
