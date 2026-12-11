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

import { kindStatus, kindWorkflow } from './bindingApi'

export interface RecordProcessHost {
  kind: number
}

const hosts: Record<string, RecordProcessHost> = {
  CaseWorkflow: { kind: kindWorkflow },
  CaseWorkflowStatus: { kind: kindStatus },
}

const processChildren = ['ProcessHook', 'ProcessBinding', 'ModelApprovalProcess']

const operateChildren: Record<string, string[]> = {
  EntityAnalysisModel: ['EntityAnalysisModelReprocessingRule', 'ModelApprovalProcess'],
}

export function operateProcessChildren(area: string | undefined): string[] | undefined {
  return area === undefined ? undefined : operateChildren[area]
}

const referenceChildren: Record<string, string[]> = {
  EntityAnalysisModel: [
    'EntityAnalysisModelResponseElevationRange',
    'EntityAnalysisModelReleaseHook',
    'EntityAnalysisModelTag',
  ],
}

export function referenceRecordChildren(area: string | undefined): string[] | undefined {
  return area === undefined ? undefined : referenceChildren[area]
}

export function hiddenProcessChildren(
  area: string | undefined,
  unavailable: boolean,
): string[] | undefined {
  return area !== undefined && unavailable ? processChildren : undefined
}

export function recordProcessHost(area: string | undefined): RecordProcessHost | undefined {
  return area === undefined ? undefined : hosts[area]
}
