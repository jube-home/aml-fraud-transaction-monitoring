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
import type { Replay } from '../replayApi'
import {
  replayColumns,
  selectCell,
  stateCell,
  auditStateCell,
  type ReplayListContext,
} from '../replayListGrid'

function replay(overrides: Partial<Replay> = {}): Replay {
  return {
    guid: 'g1',
    statusId: 3,
    agentDefinitionHash: 'abcdef0123456789',
    modelName: null,
    fromDate: '2026-01-01',
    toDate: '2026-02-01',
    asOfMinutes: 0,
    casesSelected: 10,
    scored: 9,
    unusable: 1,
    agreed: 7,
    missedRisk: 0,
    overEscalation: 2,
    inconclusive: 0,
    agreementRate: 0.7,
    error: null,
    createdDate: '2026-02-02T10:00:00',
    createdUser: 'analyst',
    prompt: '',
    builtInPrompt: true,
    maximumCases: 100,
    caseWorkflowGuid: null,
    startedDate: null,
    completedDate: null,
    audited: 0,
    awaitingAudit: 0,
    recommendations: [],
    ...overrides,
  }
}

function context(selected: string[] = []): ReplayListContext & { toggled: [string, boolean][] } {
  const toggled: [string, boolean][] = []

  return {
    t: (key, named) => (named ? `${key}:${JSON.stringify(named)}` : key),
    dateTime: (value) => value,
    selected: () => selected,
    toggle: (guid, checked) => toggled.push([guid, checked]),
    toggled,
  }
}

describe('the replays list columns', () => {
  it('lets only a completed replay be selected and reports a change to the page', () => {
    const subject = context()
    const completed = selectCell(replay(), subject) as HTMLInputElement
    const running = selectCell(replay({ guid: 'g2', statusId: 2 }), subject) as HTMLInputElement

    expect(completed.disabled).toBe(false)
    expect(running.disabled).toBe(true)
    expect(running.dataset.testid).toBe('replay-select-g2')

    completed.checked = true
    completed.dispatchEvent(new Event('change'))

    expect(subject.toggled).toEqual([['g1', true]])
  })

  it('draws a row already chosen as selected again when the list reloads', () => {
    const box = selectCell(replay(), context(['g1'])) as HTMLInputElement

    expect(box.checked).toBe(true)
  })

  it('marks the state and the audit wait with the test ids the page is driven by', () => {
    const subject = context()

    expect(stateCell(replay({ statusId: 4 }), subject).className).toContain('badge-error')
    expect(stateCell(replay(), subject).dataset.testid).toBe('replay-state-g1')
    expect(auditStateCell(replay({ awaitingAudit: 7 }), subject).dataset.testid).toBe(
      'replay-awaiting-g1',
    )
    expect(auditStateCell(replay({ audited: 3 }), subject).className).toContain('badge-success')
    expect(auditStateCell(replay(), subject).textContent).toBe('')
  })

  it('opens a replay from its button and offers one column for each figure of the list', () => {
    const open = vi.fn()
    const columns = replayColumns(context(), open)
    const cell = columns.at(-1)!.draw!(replay()) as HTMLButtonElement

    cell.click()

    expect(open).toHaveBeenCalledWith('g1')
    expect(columns.map((c) => c.field)).toEqual([
      'guid',
      'createdDate',
      'statusId',
      'builtInPrompt',
      'modelName',
      'casesSelected',
      'scored',
      'agreed',
      'missedRisk',
      'overEscalation',
      'agreementRate',
      'awaitingAudit',
      '',
    ])
  })
})
