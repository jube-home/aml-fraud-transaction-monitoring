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

export interface FirstResponderThreshold {
  key: string
  familyId: number
  severityId: number
  title: string
  meaning: string
  unit: string
  comparisonId: number
  default: number | null
  overrideValue: number | null
  effectiveValue: number | null
  sourceId: number
  active: boolean
  isSet: boolean
  valueEditable: boolean
  orphaned: boolean
  min: number
  max: number
  version: number
  updatedUser: string | null
  updatedDate: string | null
}

export interface FirstResponderThresholdList {
  overrideCount: number
  mutedCount: number
  thresholds: FirstResponderThreshold[]
}

export interface FirstResponderThresholdVersion {
  version: number
  actionId: number
  overrideValue: number | null
  active: boolean
  revertedFromVersion: number | null
  changeNote: string | null
  createdUser: string | null
  createdDate: string | null
}

export type FirstResponderThresholdAddress = { kind: 'list' } | { kind: 'threshold'; key: string }

export type ThresholdIssue = 'empty' | 'notNumber' | 'low' | 'high'

export const thresholdSource = { default: 1, override: 2 } as const

export const thresholdActionKeys: Record<number, string> = {
  1: 'firstResponder.thresholds.actions.1',
  2: 'firstResponder.thresholds.actions.2',
  3: 'firstResponder.thresholds.actions.3',
}

const base = '/api/FirstResponderThreshold'

export const thresholdsKey = () => ['service', 'FirstResponderThreshold'] as const

export const thresholdVersionsKey = (key: string) =>
  ['service', 'FirstResponderThreshold', key, 'versions'] as const

function route(key: string): string {
  return `${base}/${encodeURIComponent(key)}`
}

export const firstResponderThresholdsApi = {
  list: () => useApi<FirstResponderThresholdList>(base),
  versions: (key: string) => useApi<FirstResponderThresholdVersion[]>(`${route(key)}/Versions`),
  set: (
    key: string,
    overrideValue: number | null,
    active: boolean,
    changeNote: string,
    expectedVersion: number,
  ) =>
    useApi<FirstResponderThreshold>(route(key), {
      method: 'PUT',
      body: { overrideValue, active, changeNote, expectedVersion },
    }),
  reset: (key: string, changeNote: string, expectedVersion: number) =>
    useApi<FirstResponderThreshold>(`${route(key)}/Reset`, {
      method: 'POST',
      body: { changeNote, expectedVersion },
    }),
  revert: (key: string, version: number, changeNote: string, expectedVersion: number) =>
    useApi<FirstResponderThreshold>(`${route(key)}/Revert`, {
      method: 'POST',
      body: { version, changeNote, expectedVersion },
    }),
}

export function encodeThresholdAddress(address: FirstResponderThresholdAddress): string {
  return address.kind === 'threshold' ? `threshold:${encodeURIComponent(address.key)}` : ''
}

export function decodeThresholdAddress(text: string | undefined): FirstResponderThresholdAddress {
  const separator = (text ?? '').indexOf(':')

  if (separator < 0 || text?.slice(0, separator) !== 'threshold') return { kind: 'list' }

  const raw = text.slice(separator + 1)

  if (raw === '') return { kind: 'list' }

  try {
    return { kind: 'threshold', key: decodeURIComponent(raw) }
  } catch {
    return { kind: 'list' }
  }
}

export function isOverridden(threshold: FirstResponderThreshold): boolean {
  return threshold.isSet
}

export function sourceTone(threshold: Pick<FirstResponderThreshold, 'sourceId'>): GridTone {
  return threshold.sourceId === thresholdSource.override ? 'warning' : 'neutral'
}

export function activeTone(active: boolean): GridTone {
  return active ? 'success' : 'warning'
}

export function groupByFamily(
  thresholds: FirstResponderThreshold[],
): { familyId: number; items: FirstResponderThreshold[] }[] {
  const families = [...new Set(thresholds.map((threshold) => threshold.familyId))]

  return families.map((familyId) => ({
    familyId,
    items: thresholds.filter((threshold) => threshold.familyId === familyId),
  }))
}

export function matchesFilter(
  threshold: FirstResponderThreshold,
  filter: string,
  family = '',
): boolean {
  const text = filter.trim().toLowerCase()

  return (
    text === '' ||
    `${threshold.key} ${threshold.title} ${threshold.meaning} ${family}`
      .toLowerCase()
      .includes(text)
  )
}

export function storedOf(threshold: FirstResponderThreshold): string {
  return threshold.overrideValue === null ? '' : String(threshold.overrideValue)
}

export function draftIssue(
  threshold: FirstResponderThreshold,
  draft: string,
  active: boolean,
): ThresholdIssue | null {
  if (!threshold.valueEditable) return null

  const text = draft.trim()

  if (text === '') return active && !threshold.isSet ? 'empty' : null

  const number = Number(text)

  if (!Number.isFinite(number)) return 'notNumber'

  if (number < threshold.min) return 'low'

  if (number > threshold.max) return 'high'

  return null
}

export function draftValue(threshold: FirstResponderThreshold, draft: string): number | null {
  const text = draft.trim()

  return threshold.valueEditable && text !== '' ? Number(text) : null
}

export function savesAsReset(
  threshold: FirstResponderThreshold,
  draft: string,
  active: boolean,
): boolean {
  return threshold.isSet && active && draftValue(threshold, draft) === null
}

export function versionValueKey(version: FirstResponderThresholdVersion): string | null {
  if (version.overrideValue !== null) return null

  return version.active ? 'firstResponder.thresholds.defaultValue' : 'firstResponder.thresholds.off'
}

export function formatWhen(value: string | null, format: (date: Date) => string): string {
  if (value === null) return ''

  const date = new Date(value)

  return Number.isNaN(date.getTime()) ? value : format(date)
}
