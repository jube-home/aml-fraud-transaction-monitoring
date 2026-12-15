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

import { useApi } from '../api/useApi'

export const mapPermission = 82

export const mapKind = {
  model: 1,
  workflow: 2,
  status: 3,
  form: 4,
  macro: 5,
  action: 6,
  hook: 7,
  process: 8,
  releaseHook: 9,
} as const

export const mapKindNames: Record<number, string> = {
  1: 'model',
  2: 'workflow',
  3: 'status',
  4: 'form',
  5: 'macro',
  6: 'action',
  7: 'hook',
  8: 'process',
  9: 'releaseHook',
}

export interface MapNode {
  id: string
  kindId: number
  name: string
  detail: string | null
  enabled: boolean
  running: number
  runs24Hours: number
}

export interface MapEdge {
  from: string
  to: string
  label: string | null
}

export interface MapHost {
  hostKindId: number
  hostName: string
  workflowName: string | null
  starts: string
  processKey: string
  enabled: boolean
  running: number
  runs24Hours: number
}

export interface ProcessMap {
  nodes: MapNode[]
  edges: MapEdge[]
  hosts: MapHost[]
}

export interface CaseState {
  caseId: number
  running: number
  waitingOnMe: boolean
}

export const mapKey = ['service', 'ProcessMap'] as const

export const mapApi = {
  caseWorkflow: (guid: string) => useApi<ProcessMap>(`/api/ProcessMap/ByCaseWorkflowGuid/${guid}`),
  get: (modelGuid?: string) =>
    useApi<ProcessMap>(modelGuid ? `/api/ProcessMap/ByModelGuid/${modelGuid}` : '/api/ProcessMap'),
  svgPath: () => '/api/ProcessMap/Svg',
  modelSvgPath: (modelGuid: string) => `/api/ProcessMap/ByModelGuid/${modelGuid}/Svg`,
  caseWorkflowSvgPath: (guid: string) => `/api/ProcessMap/ByCaseWorkflowGuid/${guid}/Svg`,
  caseStates: (caseIds: number[]) =>
    useApi<CaseState[]>('/api/ProcessMap/CaseStates', { method: 'POST', body: caseIds }),
}

export interface ProcessMapLink {
  href: string
  open: () => void
}

export interface MapRow extends MapHost {
  attached: boolean
}

const coveredKinds: number[] = [
  mapKind.status,
  mapKind.form,
  mapKind.macro,
  mapKind.action,
  mapKind.hook,
]

export function mapRowsOf(map: ProcessMap, coverage: boolean): MapRow[] {
  const rows: MapRow[] = map.hosts.map((host) => ({ ...host, attached: true }))

  if (!coverage) return rows

  const byId = new Map(map.nodes.map((node) => [node.id, node]))
  const attached = new Set(
    map.edges
      .filter((edge) => byId.get(edge.to)?.kindId === mapKind.process)
      .map((edge) => edge.from),
  )
  const unattached = map.edges.flatMap((edge) => {
    const workflow = byId.get(edge.from)
    const item = byId.get(edge.to)

    if (workflow?.kindId !== mapKind.workflow || !item || !coveredKinds.includes(item.kindId))
      return []
    if (attached.has(item.id)) return []

    return [
      {
        hostKindId: item.kindId,
        hostName: item.name,
        workflowName: workflow.name,
        starts: '',
        processKey: '',
        enabled: false,
        running: 0,
        runs24Hours: 0,
        attached: false,
      },
    ]
  })

  return [...rows, ...unattached]
}
