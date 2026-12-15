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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import CaseRiskSummaryCard from '../CaseRiskSummaryCard.vue'
import { learningGapKey, type CaseRiskSummary } from '../caseRiskApi'

const summaryOf = vi.hoisted(() => ({ value: undefined as unknown }))

vi.mock('../../api/useApi', () => ({ useApi: () => Promise.resolve(summaryOf.value) }))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

function summary(learningGapId: number): CaseRiskSummary {
  return {
    caseWorkflowGuid: 'w',
    learningGapId,
    settings: [
      { settingId: 1, value: '0.7', environmentDefault: true },
      { settingId: 3, value: '40', environmentDefault: false },
    ],
  }
}

describe('CaseRiskSummaryCard', () => {
  it('warns when no status records a not confirmed outcome', async () => {
    summaryOf.value = summary(3)
    harness = await mountWith(CaseRiskSummaryCard, { workflow: 'w' })
    await harness.settle()

    expect(harness.byTestId('case-risk-gap')?.textContent).toContain('not confirmed outcome')
  })

  it('does not warn when both outcomes are recorded', async () => {
    summaryOf.value = summary(0)
    harness = await mountWith(CaseRiskSummaryCard, { workflow: 'w' })
    await harness.settle()

    expect(harness.byTestId('case-risk-gap')).toBeNull()
  })

  it('shows the value in force and where it comes from', async () => {
    summaryOf.value = summary(0)
    harness = await mountWith(CaseRiskSummaryCard, { workflow: 'w' })
    await harness.settle()

    expect(harness.byTestId('case-risk-setting-1')?.textContent).toContain('environment default')
    expect(harness.byTestId('case-risk-setting-3')?.textContent).toContain('40')
    expect(harness.byTestId('case-risk-setting-3')?.textContent).toContain('set on this workflow')
  })

  it('shows only the warning on the Quality tab', async () => {
    summaryOf.value = summary(2)
    harness = await mountWith(CaseRiskSummaryCard, { workflow: 'w', warningOnly: true })
    await harness.settle()

    expect(harness.byTestId('case-risk-gap')).not.toBeNull()
    expect(harness.byTestId('case-risk-settings')).toBeNull()
  })

  it('has no warning key for a complete workflow', () => {
    expect(learningGapKey(0)).toBeUndefined()
    expect(learningGapKey(1)).toBe('caseRisk.outcome.noOutcome')
  })
})
