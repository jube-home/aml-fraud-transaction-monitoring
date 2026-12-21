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

export const toolPermission = 81
export const triggerAddPermission = 85

export interface ToolParameter {
  name: string
  description: string
  jsonType: string
  required: boolean
  values: string[]
  multiline?: boolean
  placeholder?: string | null
}

export interface ProcessTool {
  name: string
  group: string
  title: string
  description: string
  kindId: number
  requiredPermissions: number[]
  parameters: ToolParameter[]
  output: string
}

export const toolKind = { read: 1, write: 2 } as const

export const triggerKindNames: Record<number, string> = { 1: 'hook', 2: 'binding' }

export interface ProcessTrigger {
  kindId: number
  id: number
  name: string
  summary: string
  eventKindId: number
  modeId: number
  messageName: string | null
  scopeId: number | null
  enabled: boolean
}

export interface TriggerRequest {
  definitionKey: string
  eventKindId: number
  scopeId: number | null
  modeId: number
  messageName: string | null
}

export const toolsKey = ['service', 'ProcessTool'] as const
export const triggersKey = ['service', 'ProcessTrigger'] as const

export const toolApi = {
  list: () => useApi<ProcessTool[]>('/api/ProcessTool'),
}

export const triggerApi = {
  list: (definitionKey: string) =>
    useApi<ProcessTrigger[]>(
      `/api/ProcessTrigger/ByDefinitionKey/${encodeURIComponent(definitionKey)}`,
    ),
  add: (request: TriggerRequest) =>
    useApi<unknown>('/api/ProcessTrigger', { method: 'POST', body: request }),
}
