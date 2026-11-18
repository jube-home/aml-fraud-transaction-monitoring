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

import {useApi} from '../api/useApi'

export const bindingPermission = 85
export const kindForm = 1
export const kindMacro = 2
export const kindStatus = 3
export const kindWorkflow = 4
export const kindAction = 5
export const kindModel = 6

export interface Binding {
  id: number
  entityKind: number
  entityGuid: string
  entityName: string
  definitionKey: string
  definitionName?: string | null
  mode: number
  decision: number
  completionPolicy: number
  expireAfterHours: number | null
  requiredApprovers: number
  allowOutside: boolean
  variableMapping: Record<string, string>
  reEntrant: boolean
  enabled: boolean
}

const base = '/api/ProcessBinding'

export const bindingKey = ['service', 'ProcessBinding'] as const

export const bindingApi = {
  get: (kind: number, guid: string, decision: number) =>
    useApi<Binding | null>(`${base}/${kind}/${guid}`, {query: {decision}}),
  save: (binding: Binding) => useApi<Binding>(base, {method: 'POST', body: binding}),
  remove: (kind: number, guid: string, decision: number) =>
    useApi<void>(`${base}/${kind}/${guid}`, {method: 'DELETE', query: {decision}}),
}

export const decisionsOf: Record<number, number[]> = {
  [kindForm]: [0, 6],
  [kindMacro]: [0, 7],
  [kindStatus]: [0, 2],
  [kindWorkflow]: [1, 3, 4, 5],
  [kindAction]: [0, 8],
  [kindModel]: [9],
}

export function blankBinding(kind: number, guid: string, decision: number): Binding {
  return {
    id: 0,
    entityKind: kind,
    entityGuid: guid,
    entityName: '',
    definitionKey: '',
    mode: decision === 0 ? 1 : 2,
    decision,
    completionPolicy: 0,
    expireAfterHours: null,
    requiredApprovers: 1,
    allowOutside: true,
    variableMapping: {},
    reEntrant: false,
    enabled: true,
  }
}
