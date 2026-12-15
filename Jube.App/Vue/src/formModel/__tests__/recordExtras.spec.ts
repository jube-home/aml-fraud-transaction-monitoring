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
import ChecklistItemTest from '../../cases/workflowTest/ChecklistItemTest.vue'
import FormValidatorTest from '../../cases/workflowTest/FormValidatorTest.vue'
import ExhaustiveResults from '../../exhaustive/ExhaustiveResults.vue'
import { resultsFromStatus } from '../../exhaustive/model'
import ReprocessingRuns from '../../reprocessing/ReprocessingRuns.vue'
import { extraFor, recordExtras } from '../recordExtras'

const t = (key: string, params?: Record<string, unknown>) =>
  `${key}${params === undefined ? '' : JSON.stringify(params)}`

describe('recordExtras', () => {
  it('has no extra for an area that does not declare one', () => {
    expect(extraFor('Rule')).toBeUndefined()
  })

  it('gives the exhaustive search instance the results component and its instance id as a number', () => {
    const extra = extraFor('ExhaustiveSearchInstance')!

    expect(extra.component).toBe(ExhaustiveResults)
    expect(extra.propsOf({ id: '42' })).toEqual({ instanceId: 42 })
  })

  it('gives a form validator the test panel with its id and the name of the field it checks', () => {
    const extra = extraFor('CaseWorkflowFormValidator')!

    expect(extra.component).toBe(FormValidatorTest)
    expect(extra.propsOf({ id: '12', fieldName: 'last' })).toEqual({
      validatorId: 12,
      fieldName: 'last',
      formGuid: '',
      caseWorkflowId: 0,
    })
  })

  it('gives a checklist item the test panel with its id', () => {
    const extra = extraFor('CaseWorkflowChecklistItem')!

    expect(extra.component).toBe(ChecklistItemTest)
    expect(extra.propsOf({ id: '3' })).toEqual({ itemId: 3, caseWorkflowId: 0 })
  })

  it('gives a reprocessing rule the runs card with its id, name and what a run would read', () => {
    const extra = extraFor('EntityAnalysisModelReprocessingRule')!

    expect(extra.component).toBe(ReprocessingRuns)
    expect(
      extra.propsOf({
        id: '7',
        name: 'High value',
        active: true,
        reprocessingSample: 25,
        reprocessingValue: 3,
        reprocessingInterval: 'm',
      }),
    ).toEqual({
      ruleId: 7,
      name: 'High value',
      active: true,
      sample: 25,
      value: 3,
      interval: 'm',
    })
  })

  it('folds only once the instance has reached the status at which results exist', () => {
    const folds = recordExtras.ExhaustiveSearchInstance!.folds!

    expect(folds({ statusId: resultsFromStatus - 1 })).toBe(false)
    expect(folds({ statusId: resultsFromStatus })).toBe(true)
    expect(folds({ statusId: String(resultsFromStatus + 1) })).toBe(true)
  })

  it('summarises the data source and which of the filter, bootstrap and anomaly switches are on', () => {
    const summary = recordExtras.ExhaustiveSearchInstance!.summary!

    expect(summary({ dataSourceId: 1, filter: true, bootstrap: false, anomaly: true }, t)).toBe(
      'exhaustive.fold.summary{"source":"exhaustive.fold.demonstration","filter":"exhaustive.fold.on","bootstrap":"exhaustive.fold.off","anomaly":"exhaustive.fold.on"}',
    )
    expect(summary({ dataSourceId: 2 }, t)).toContain('"source":"exhaustive.fold.uploaded"')
    expect(summary({ dataSourceId: 3 }, t)).toContain('"source":"exhaustive.fold.archive"')
    expect(summary({}, t)).toContain('"source":"exhaustive.fold.archive"')
  })
})
