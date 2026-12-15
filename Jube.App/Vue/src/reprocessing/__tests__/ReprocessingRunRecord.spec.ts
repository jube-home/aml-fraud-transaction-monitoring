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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import ReprocessingRunRecord from '../ReprocessingRunRecord.vue'
import type { ReprocessingRun } from '../types'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const run = (patch: Partial<ReprocessingRun>) =>
  ({
    id: 1,
    statusId: 4,
    matchedCount: 3,
    errorCount: 0,
    rewrittenCount: 2,
    unchangedCount: 1,
    noGatewayMatchCount: 0,
    partialHistoryCount: 0,
    windowFromDate: null,
    windowToDate: null,
    snapshotDate: null,
    ruleScriptTypeId: null,
    ruleScript: null,
    reprocessingSample: null,
    failureReason: null,
    ...patch,
  }) as ReprocessingRun

describe('ReprocessingRunRecord', () => {
  it('shows the rule as run and why the run failed', async () => {
    harness = await mountWith(ReprocessingRunRecord, {
      run: run({
        statusId: 5,
        ruleScript: 'Return True',
        ruleScriptTypeId: 2,
        failureReason: 'The reprocessing rule does not compile.',
      }),
    })

    expect(harness.root.textContent).toContain('Return True')
    expect(harness.root.textContent).toContain('Coder')
    expect(harness.byTestId('reprocessing-failure')!.textContent).toContain('does not compile')
  })

  it('says what was not recorded', async () => {
    harness = await mountWith(ReprocessingRunRecord, { run: run({}) })

    expect(harness.root.textContent).toContain('Not recorded')
    expect(harness.byTestId('reprocessing-failure')).toBeNull()
  })
})
