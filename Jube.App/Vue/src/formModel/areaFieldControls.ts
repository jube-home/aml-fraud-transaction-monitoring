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

import ExtractionSourceControl from '../cases/ExtractionSourceControl.vue'
import { archiveKeyAreaKinds } from '../archiveKeys/archiveKeysApi'
import ArchiveKeyFieldControl from '../archiveKeys/ArchiveKeyFieldControl.vue'
import GraphEdgePreviewControl from '../graph/GraphEdgePreviewControl.vue'
import GraphIconControl from '../graph/GraphIconControl.vue'
import HookMappingControl from '../process/HookMappingControl.vue'
import type { FieldControls } from './fieldControlsKey'
import FormTemplateFieldControl from './FormTemplateFieldControl.vue'

const controls: Record<string, FieldControls> = {
  CaseWorkflowFormValidator: {
    fieldName: FormTemplateFieldControl,
    argument1: FormTemplateFieldControl,
    argument2: FormTemplateFieldControl,
  },
  CaseWorkflowXPath: { sourceGuid: ExtractionSourceControl },
  ProcessHook: { variableMapping: HookMappingControl },
  GraphRegistryEdge: {
    iconName: GraphIconControl,
    fromNodeIcon: GraphIconControl,
    toNodeIcon: GraphIconControl,
    toSameAsFrom: GraphEdgePreviewControl,
  },
  ...Object.fromEntries(
    Object.keys(archiveKeyAreaKinds).map((area) => [area, { reportTable: ArchiveKeyFieldControl }]),
  ),
}

export function areaFieldControls(area: string): FieldControls | undefined {
  return controls[area]
}
