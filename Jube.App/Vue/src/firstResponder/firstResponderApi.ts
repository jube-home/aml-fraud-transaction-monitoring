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
import type { GridTone } from '../components/dataGridTypes'

export interface FirstResponderInstance {
  guid: string
  statusId: number
  cancelRequested: boolean
  windowFromDate: string
  windowToDate: string
  checksEvaluated: number
  alertCount: number
  noteCount: number
  sourcesFailed: number
  resultsDropped: number
  catalogueHash: string
  thresholdHash: string | null
  progress: number
  error: string | null
  createdUser: string
  createdDate: string
  startedDate: string | null
  completedDate: string | null
  contrastFromDate: string | null
  contrastToDate: string | null
  newAlertCount: number
}

export interface FirstResponderResult {
  id: number
  checkKey: string
  title: string
  meaning: string
  familyId: number
  severityId: number
  subject: string | null
  value: number
  threshold: number
  comparisonId: number
  thresholdSourceId: number
  unit: string | null
  sampleCount: number
  baselineMean: number | null
  baselineStandardDeviation: number | null
  createdDate: string
  contrastValue: number | null
  contrastMatched: boolean | null
}

export interface FirstResponderContrast {
  contrastFromDate?: string | null
  contrastToDate?: string | null
}

export interface FirstResponderWindow extends FirstResponderContrast {
  windowFromDate: string | null
  windowToDate: string | null
}

export type FirstResponderChoice = 'quarter' | 'hour' | 'custom'

export type FirstResponderContrastChoice = 'before' | 'day' | 'custom'

export type FirstResponderDeparture = 'new' | 'ongoing'

export type FirstResponderDepartureFilter = 'all' | FirstResponderDeparture

export type FirstResponderAddress =
  | { kind: 'list' }
  | { kind: 'start' }
  | { kind: 'instance'; guid: string }
  | { kind: 'result'; guid: string; id: number }

export const firstResponderKey = ['service', 'FirstResponderInstance'] as const
export const firstResponderInstanceKey = (guid: string) => [...firstResponderKey, guid] as const
export const firstResponderResultsKey = (guid: string) =>
  [...firstResponderKey, guid, 'results'] as const

export const firstResponderStatus = {
  pending: 1,
  running: 2,
  succeeded: 3,
  failed: 4,
  cancelled: 5,
} as const
export const firstResponderSeverity = { alert: 1, note: 2 } as const
export const firstResponderSeverities = [1, 2] as const
export const firstResponderFamilies = [
  1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17,
] as const
export const firstResponderChoices: FirstResponderChoice[] = ['quarter', 'hour', 'custom']
export const firstResponderContrastChoices: FirstResponderContrastChoice[] = [
  'before',
  'day',
  'custom',
]
export const firstResponderDepartures: FirstResponderDeparture[] = ['new', 'ongoing']
export const listInterval = 10_000
export const activeInterval = 3000

const base = '/api/FirstResponderInstance'

export const firstResponderApi = {
  list: () => useApi<FirstResponderInstance[]>(base),
  get: (guid: string) => useApi<FirstResponderInstance>(`${base}/ByGuid/${guid}`),
  results: (guid: string) => useApi<FirstResponderResult[]>(`${base}/ByGuid/${guid}/Results`),
  start: (window: FirstResponderWindow) =>
    useApi<FirstResponderInstance>(base, { method: 'POST', body: window }),
  cancel: (guid: string) =>
    useApi<FirstResponderInstance>(`${base}/ByGuid/${guid}/Cancel`, { method: 'POST' }),
  remove: (guid: string) => useApi<void>(`${base}/ByGuid/${guid}`, { method: 'DELETE' }),
}

export function isActive(statusId: number | undefined): boolean {
  return statusId === firstResponderStatus.pending || statusId === firstResponderStatus.running
}

export function anyActive(instances: FirstResponderInstance[] | undefined): boolean {
  return (instances ?? []).some((instance) => isActive(instance.statusId))
}

export function listRefetchInterval(instances: FirstResponderInstance[] | undefined): number {
  return anyActive(instances) ? activeInterval : listInterval
}

export function recordRefetchInterval(statusId: number | undefined): number | false {
  return isActive(statusId) ? activeInterval : false
}

export function statusLabelKey(statusId: number): string {
  return `firstResponder.states.${statusId}`
}

export function statusTone(statusId: number): GridTone {
  return statusId === firstResponderStatus.succeeded
    ? 'success'
    : statusId === firstResponderStatus.failed
      ? 'error'
      : statusId === firstResponderStatus.running
        ? 'info'
        : 'neutral'
}

export function severityLabelKey(severityId: number): string {
  return `firstResponder.severities.${severityId}`
}

export function severityTone(severityId: number): GridTone {
  return severityId === firstResponderSeverity.alert ? 'error' : 'info'
}

export function familyLabelKey(familyId: number): string {
  return `firstResponder.families.${familyId}`
}

export function comparisonLabelKey(comparisonId: number): string {
  return `firstResponder.comparisons.${comparisonId}`
}

export function verdictKey(comparisonId: number): string {
  return `firstResponder.verdicts.${comparisonId}`
}

export function thresholdSourceLabelKey(thresholdSourceId: number): string {
  return `firstResponder.sources.${thresholdSourceId}`
}

const unitKeys: Record<string, string> = {
  bytes: 'bytes',
  count: 'count',
  milliseconds: 'milliseconds',
  minutes: 'minutes',
  'per second': 'perSecond',
  percent: 'percent',
  seconds: 'seconds',
  'threads per core': 'threadsPerCore',
}

export function unitText(unit: string | null, t: (key: string) => string): string {
  if (!unit) {
    return '–'
  }

  const key = unitKeys[unit]

  return key ? t(`firstResponder.units.${key}`) : unit
}

export function comparisonSymbol(comparisonId: number): string {
  return { 1: '>', 2: '<', 3: '≥', 4: '≤' }[comparisonId] ?? '?'
}

export function orderResults(results: FirstResponderResult[]): FirstResponderResult[] {
  return [...results].sort((a, b) => a.severityId - b.severityId)
}

export function departure(
  result: Pick<FirstResponderResult, 'contrastValue' | 'contrastMatched'>,
): FirstResponderDeparture {
  return hasContrast(result) && result.contrastMatched === true ? 'ongoing' : 'new'
}

export function hasContrast(result: Pick<FirstResponderResult, 'contrastValue'>): boolean {
  return result.contrastValue !== null && result.contrastValue !== undefined
}

export function departureLabelKey(kind: FirstResponderDeparture): string {
  return `firstResponder.departures.${kind}`
}

export function departureMeaningKey(kind: FirstResponderDeparture): string {
  return `firstResponder.departureMeanings.${kind}`
}

export function departureTone(kind: FirstResponderDeparture): GridTone {
  return kind === 'new' ? 'warning' : 'neutral'
}

export function change(
  result: Pick<FirstResponderResult, 'value' | 'contrastValue'>,
): number | null {
  return hasContrast(result) ? result.value - (result.contrastValue as number) : null
}

export function signed(value: number, measure: (value: number) => string): string {
  return value > 0 ? `+${measure(value)}` : measure(value)
}

export function filterResults(
  results: FirstResponderResult[],
  severityId: number,
  familyId: number,
  kind: FirstResponderDepartureFilter = 'all',
): FirstResponderResult[] {
  return orderResults(results).filter(
    (result) =>
      (severityId === 0 || result.severityId === severityId) &&
      (familyId === 0 || result.familyId === familyId) &&
      (kind === 'all' || departure(result) === kind),
  )
}

export function familiesOf(results: FirstResponderResult[]): number[] {
  return [...new Set(results.map((result) => result.familyId))].sort((a, b) => a - b)
}

export function customReady(from: string, to: string): boolean {
  const start = Date.parse(from)
  const end = Date.parse(to)

  return Number.isFinite(start) && Number.isFinite(end) && start < end
}

export function windowReady(choice: FirstResponderChoice, from: string, to: string): boolean {
  return choice !== 'custom' || customReady(from, to)
}

export function windowRequest(
  choice: FirstResponderChoice,
  now: Date,
  from: string,
  to: string,
): FirstResponderWindow {
  if (choice === 'hour') {
    return {
      windowFromDate: new Date(now.getTime() - 3_600_000).toISOString(),
      windowToDate: null,
    }
  }

  if (choice === 'custom') {
    return {
      windowFromDate: new Date(from).toISOString(),
      windowToDate: new Date(to).toISOString(),
    }
  }

  return { windowFromDate: null, windowToDate: null }
}

const day = 86_400_000

export function contrastReady(
  choice: FirstResponderContrastChoice,
  from: string,
  to: string,
): boolean {
  return choice !== 'custom' || customReady(from, to)
}

export function windowBounds(
  choice: FirstResponderChoice,
  now: Date,
  from: string,
  to: string,
): { from: Date; to: Date } {
  if (choice === 'custom') return { from: new Date(from), to: new Date(to) }

  return { from: new Date(now.getTime() - (choice === 'hour' ? 3_600_000 : 900_000)), to: now }
}

export function contrastRequest(
  choice: FirstResponderContrastChoice,
  window: { from: Date; to: Date },
  from: string,
  to: string,
): FirstResponderContrast {
  if (choice === 'day') {
    return {
      contrastFromDate: new Date(window.from.getTime() - day).toISOString(),
      contrastToDate: new Date(window.to.getTime() - day).toISOString(),
    }
  }

  if (choice === 'custom') {
    return {
      contrastFromDate: new Date(from).toISOString(),
      contrastToDate: new Date(to).toISOString(),
    }
  }

  return {}
}

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
const identifier = /^[1-9]\d{0,17}$/

export function encodeFirstResponderAddress(address: FirstResponderAddress): string {
  if (address.kind === 'start') return 'start'
  if (address.kind === 'instance') return `instance:${address.guid}`
  if (address.kind === 'result') return `instance:${address.guid}/result:${address.id}`

  return ''
}

export function decodeFirstResponderAddress(text: string | undefined): FirstResponderAddress {
  if (!text) return { kind: 'list' }
  if (text === 'start') return { kind: 'start' }

  const [head, tail] = text.split('/')
  const [kind, value] = (head ?? '').split(':')

  if (kind !== 'instance' || value === undefined || !guid.test(value)) return { kind: 'list' }
  if (tail === undefined) return { kind: 'instance', guid: value }

  const [part, id] = tail.split(':')

  return part === 'result' && id !== undefined && identifier.test(id)
    ? { kind: 'result', guid: value, id: Number(id) }
    : { kind: 'instance', guid: value }
}
