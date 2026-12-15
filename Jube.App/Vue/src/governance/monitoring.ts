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

import type { DriftObservation, InventoryRow, SignalAnalysis, SignalRow } from './governanceApi'

export const allTransactionsSource = 0
export const activationRuleSource = 5
export const scoreSources: readonly number[] = [1, 2, 3]

export const periods = [30, 90, 365] as const

export const defaultPeriod = 90

export function periodOf(value: unknown): number {
  const parsed = Number(value)

  return (periods as readonly number[]).includes(parsed) ? parsed : defaultPeriod
}

export interface SignalGridRow {
  [field: string]: unknown

  key: string
  sourceId: number
  name: string
  modelKindId: number | null
  modelGuid: string | null
  threshold: number | null
  transactions: number
  observed: number
  fired: number
  rate: number | null
  held: number
  declined: number
  untagged: number
  tagCounts: number[]
  driftStatusId: number | null
  reviewStatusId: number | null
}

export function signalKey(sourceId: number, name: string): string {
  return `${sourceId}:${name}`
}

export function tagField(index: number): string {
  return `tag${index}`
}

export function share(part: number, whole: number): number | null {
  return whole > 0 ? part / whole : null
}

export function shareDigits(portion: number): number {
  return portion < 0.1 ? 1 : 0
}

export function latestDrift(
  observations: readonly DriftObservation[],
): Map<string, DriftObservation> {
  const latest = new Map<string, DriftObservation>()

  for (const observation of observations) {
    const key = signalKey(observation.sourceId, observation.scoreName)
    const found = latest.get(key)

    if (!found || observation.observedDate.localeCompare(found.observedDate) > 0)
      latest.set(key, observation)
  }

  return latest
}

export function driftStatus(observation: DriftObservation | undefined): number | null {
  if (!observation) return null

  return Math.max(observation.statusId, observation.fixedStatusId ?? observation.statusId)
}

export function signalRows(
  analysis: SignalAnalysis | undefined,
  sources: readonly number[],
  observations: readonly DriftObservation[],
  inventory: readonly InventoryRow[],
): SignalGridRow[] {
  if (!analysis) return []

  const drift = latestDrift(observations)
  const review = new Map(inventory.map((row) => [row.modelGuid, row.reviewStatusId]))

  return analysis.rows
    .filter((row) => row.month === '' && sources.includes(row.sourceId))
    .map((row) => {
      const key = signalKey(row.sourceId, row.name)
      const shaped: SignalGridRow = {
        key,
        sourceId: row.sourceId,
        name: row.name,
        modelKindId: row.modelKindId,
        modelGuid: row.modelGuid,
        threshold: row.threshold,
        transactions: row.transactions,
        observed: row.observed,
        fired: row.fired,
        rate: share(row.fired, row.observed),
        held: row.held,
        declined: row.declined,
        untagged: row.untagged,
        tagCounts: row.tagCounts,
        driftStatusId: driftStatus(drift.get(key)),
        reviewStatusId: row.modelGuid ? (review.get(row.modelGuid) ?? null) : null,
      }

      row.tagCounts.forEach((count, index) => {
        shaped[tagField(index)] = count
      })

      return shaped
    })
    .sort((left, right) => right.fired - left.fired || left.name.localeCompare(right.name))
}

export function monthsOf(
  analysis: SignalAnalysis | undefined,
  sourceId: number,
  name: string,
): SignalRow[] {
  return (analysis?.rows ?? []).filter(
    (row) => row.sourceId === sourceId && row.name === name && row.month !== '',
  )
}

export function totalsOf(analysis: SignalAnalysis | undefined): SignalRow | undefined {
  return analysis?.rows.find((row) => row.sourceId === allTransactionsSource && row.month === '')
}
