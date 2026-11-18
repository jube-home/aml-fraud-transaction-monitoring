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

export const hookPermission = 85
export const modeStart = 1
export const modeCorrelate = 2

export interface Hook {
  id: number
  name: string
  eventKind: number
  scopeId: number | null
  mode: number
  definitionKey: string
  definitionName?: string | null
  messageName: string | null
  variableMapping: Record<string, string>
  reEntrant: boolean
  enabled: boolean
  dedupePerBusinessKey: boolean
  maxStartsPerMinute: number
  maxConcurrentInstances: number
  managedByBinding: boolean
  completionPolicy: number
}

export interface EventKind {
  kind: number
  name: string
  variables: string[]
}

export interface MappingRow {
  target: string
  source: string
}

const base = '/api/ProcessHook'

export const hookKey = ['service', 'ProcessHook'] as const
export const hookListKey = [...hookKey, 'list'] as const
export const eventsKey = [...hookKey, 'events'] as const

export const hookApi = {
  list: () => useApi<Hook[]>(base),
  events: () => useApi<EventKind[]>(`${base}/Events`),
  save: (hook: Hook) => useApi<Hook>(base, {method: 'POST', body: hook}),
  remove: (id: number) => useApi<void>(`${base}/${id}`, {method: 'DELETE'}),
}

export function blankHook(): Hook {
  return {
    id: 0,
    name: '',
    eventKind: 1,
    scopeId: null,
    mode: modeStart,
    definitionKey: '',
    messageName: null,
    variableMapping: {},
    reEntrant: false,
    enabled: true,
    dedupePerBusinessKey: true,
    maxStartsPerMinute: 60,
    maxConcurrentInstances: 100,
    managedByBinding: false,
    completionPolicy: 0,
  }
}

export function toRows(mapping: Record<string, string>): MappingRow[] {
  return Object.entries(mapping).map(([target, source]) => ({target, source}))
}

export function toMapping(rows: MappingRow[]): Record<string, string> {
  const mapping: Record<string, string> = {}

  for (const row of rows) {
    if (row.target.trim() && row.source) mapping[row.target.trim()] = row.source
  }

  return mapping
}

export function hookIssues(hook: Hook): string[] {
  const issues: string[] = []

  if (!hook.name.trim()) issues.push('name')
  if (!hook.definitionKey.trim()) issues.push('definitionKey')
  if (hook.mode === modeCorrelate && !(hook.messageName ?? '').trim()) issues.push('messageName')
  if (!Number.isInteger(hook.maxStartsPerMinute) || hook.maxStartsPerMinute < 1 || hook.maxStartsPerMinute > 10_000)
    issues.push('maxStartsPerMinute')
  if (!Number.isInteger(hook.maxConcurrentInstances) || hook.maxConcurrentInstances < 1 || hook.maxConcurrentInstances > 100_000)
    issues.push('maxConcurrentInstances')

  return issues
}
