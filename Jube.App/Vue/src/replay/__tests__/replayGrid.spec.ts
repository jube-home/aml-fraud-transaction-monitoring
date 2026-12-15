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
import { auditCell, caseCell, resultColumns } from '../replayGrid'
import type { ReplayResult } from '../replayApi'

const t = (key: string, named?: Record<string, unknown>) =>
  named === undefined ? key : `${key}${JSON.stringify(named)}`

function result(patch: Partial<ReplayResult> = {}): ReplayResult {
  return {
    id: 11,
    caseId: 9041,
    caseWorkflowName: 'Triage',
    caseKey: 'Account',
    caseKeyValue: 'ACC-1',
    humanOutcomeId: 1,
    recommendedOutcomeId: 2,
    verdictId: 1,
    asOfDate: '2026-03-01T00:00:00Z',
    rationale: 'Because',
    evidence: [],
    dispositionId: null,
    dispositionUser: null,
    dispositionDate: null,
    notes: 0,
    caseCreatedDate: null,
    closedDate: null,
    closedUser: null,
    ...patch,
  }
}

describe('caseCell', () => {
  it('shows the case key value as a button that opens the result, with the workflow name beneath', () => {
    const open = vi.fn()
    const cell = caseCell(result(), { t, open })
    const button = cell.querySelector<HTMLButtonElement>('[data-testid="replay-result-open-11"]')!

    expect(button.textContent).toBe('ACC-1')
    expect(button.type).toBe('button')
    expect(cell.textContent).toContain('Triage')

    button.click()

    expect(open).toHaveBeenCalledExactlyOnceWith(11)
  })

  it('falls back to the case id when the case has no key value', () => {
    const cell = caseCell(result({ caseKeyValue: null, caseWorkflowName: null }), {
      t,
      open: vi.fn(),
    })

    expect(cell.querySelector('button')!.textContent).toBe('9041')
  })
})

describe('auditCell', () => {
  const context = { t, open: vi.fn() }

  it('shows the disposition as an info badge and the note count', () => {
    const cell = auditCell(result({ dispositionId: 2, notes: 3 }), context)

    expect(cell.dataset.testid).toBe('replay-result-audit-11')
    expect(cell.querySelector('.badge-info')!.textContent).toBe('replay.dispositions.2')
    expect(cell.textContent).toContain('replay.audit.notes{"count":3}')
  })

  it('warns that nothing was recorded when a non-agreeing verdict has no disposition', () => {
    expect(
      auditCell(result({ verdictId: 2 }), context).querySelector('.badge-warning')!.textContent,
    ).toBe('replay.audit.none')
  })

  it('shows nothing for an agreed verdict with no disposition and no notes', () => {
    expect(auditCell(result(), context).children).toHaveLength(0)
  })
})

describe('resultColumns', () => {
  const columns = resultColumns({ t, open: vi.fn() })
  const column = (field: string) => columns.find((candidate) => candidate.field === field)!

  it('lists the case, verdict, human, agent, reason and audit columns and a pinned action column', () => {
    expect(columns.map((entry) => entry.field)).toEqual([
      'caseKeyValue',
      'verdictId',
      'humanOutcomeId',
      'recommendedOutcomeId',
      'rationale',
      'dispositionId',
      '',
    ])
    expect(columns.at(-1)!.actions!({})).toEqual([{ id: 'open', label: 'crud.open' }])
  })

  it('badges the verdict with a tone', () => {
    expect(column('verdictId').badge!(1)).toMatchObject({
      label: 'replay.verdicts.1',
      tone: 'success',
    })
  })

  it('formats the human and agent outcomes, and says none when the agent made no recommendation', () => {
    expect(column('humanOutcomeId').format!(2)).toBe('replay.outcomes.2')
    expect(column('humanOutcomeId').format!(9)).toBe('replay.outcomes.0')
    expect(column('recommendedOutcomeId').format!(null)).toBe('replay.outcomes.none')
    expect(column('recommendedOutcomeId').format!(undefined)).toBe('replay.outcomes.none')
  })

  it('draws the rationale, and blank when there is none', () => {
    expect(column('rationale').draw!(result()).textContent).toBe('Because')
    expect(column('rationale').draw!(result({ rationale: null })).textContent).toBe('')
  })
})
