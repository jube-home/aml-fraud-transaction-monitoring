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
import { kindStatus, kindWorkflow } from '../bindingApi'
import {
  hiddenProcessChildren,
  operateProcessChildren,
  recordProcessHost,
  referenceRecordChildren,
} from '../recordProcessHost'

describe('recordProcessHost', () => {
  it('hides the process cards of every record when processes are unavailable and none otherwise', () => {
    for (const area of ['CaseWorkflow', 'CaseWorkflowStatus', 'EntityAnalysisModel']) {
      expect(hiddenProcessChildren(area, true)).toEqual([
        'ProcessHook',
        'ProcessBinding',
        'ModelApprovalProcess',
      ])
      expect(hiddenProcessChildren(area, false)).toBeUndefined()
    }
  })

  it('offers processes in place on a status and a case workflow only', () => {
    expect(recordProcessHost('CaseWorkflowStatus')?.kind).toBe(kindStatus)
    expect(recordProcessHost('CaseWorkflow')?.kind).toBe(kindWorkflow)
    expect(recordProcessHost('CaseWorkflowForm')).toBeUndefined()
  })

  it('puts the approval processes of a model beside its operating tiles', () => {
    expect(operateProcessChildren('EntityAnalysisModel')).toEqual([
      'EntityAnalysisModelReprocessingRule',
      'ModelApprovalProcess',
    ])
    expect(referenceRecordChildren('EntityAnalysisModel')).toEqual([
      'EntityAnalysisModelResponseElevationRange',
      'EntityAnalysisModelReleaseHook',
      'EntityAnalysisModelTag',
    ])
    expect(referenceRecordChildren('CaseWorkflow')).toBeUndefined()
  })
})
