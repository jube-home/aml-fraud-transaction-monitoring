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

export interface InventoryRow {
  kindId: number
  modelGuid: string
  name: string
  recorded: boolean
  ownerUser: string | null
  riskTierId: number | null
  nextReviewDate: string | null
  reviewStatusId: number
  parentModelGuid?: string | null
  parentModelId?: number | null
  driftStatusId?: number | null
  lastApprovedDate?: string | null
  lastApprovedUser?: string | null
}

export interface DriftObservation {
  sourceId: number
  scoreName: string
  observedDate: string
  modelGuid: string | null
  psi: number
  statusId: number
  fixedPsi: number | null
  fixedStatusId: number | null
}

export interface SignalRow {
  sourceId: number
  name: string
  month: string
  modelKindId: number | null
  modelGuid: string | null
  threshold: number | null
  transactions: number
  observed: number
  fired: number
  held: number
  declined: number
  untagged: number
  tagCounts: number[]
}

export interface SignalAnalysis {
  days: number
  from: string
  tags: string[]
  rows: SignalRow[]
}

export interface GovernanceRecord {
  kindId: number
  modelGuid: string
  version: number
  ownerUser: string
  intendedPurpose: string
  riskTierId: number
  humanOversight: string
  nextReviewDate: string | null
  createdUser: string
  createdDate: string
}

export interface GovernanceHistory {
  current: GovernanceRecord | null
  history: GovernanceRecord[]
}

export const governanceKey = ['service', 'ModelGovernance', 'inventory'] as const
export const maximumText = 2000

const base = '/api/ModelGovernance'

export const governanceApi = {
  inventory: () => useApi<InventoryRow[]>(base),
  owners: () => useApi<string[]>(`${base}/Owners`),
  get: (kindId: number, modelGuid: string) =>
    useApi<GovernanceHistory>(
      `${base}/ByKindIdModelGuid/${kindId}/${encodeURIComponent(modelGuid)}`,
    ),
  observations: (modelGuid: string) =>
    useApi<DriftObservation[]>(
      `${base}/Monitoring/ByEntityAnalysisModelGuid/${encodeURIComponent(modelGuid)}`,
    ),
  signals: (modelGuid: string, days: number) =>
    useApi<SignalAnalysis>(
      `${base}/Signals/ByEntityAnalysisModelGuid/${encodeURIComponent(modelGuid)}/${days}`,
    ),
  set: (record: Omit<GovernanceRecord, 'version' | 'createdUser' | 'createdDate'>) =>
    useApi<GovernanceRecord>(`${base}/Set`, { method: 'POST', body: record }),
}

export function statementReady(
  owner: string,
  purpose: string,
  oversight: string,
  tier: number,
): boolean {
  return (
    owner.trim().length > 0 &&
    purpose.trim().length > 0 &&
    purpose.trim().length <= maximumText &&
    oversight.trim().length > 0 &&
    oversight.trim().length <= maximumText &&
    tier >= 1 &&
    tier <= 3
  )
}

export function statementChanged(
  current: GovernanceRecord | null,
  owner: string,
  purpose: string,
  oversight: string,
  tier: number,
  review: string,
): boolean {
  if (!current) return true

  return (
    owner.trim() !== current.ownerUser ||
    purpose.trim() !== current.intendedPurpose ||
    oversight.trim() !== current.humanOversight ||
    tier !== current.riskTierId ||
    review !== (current.nextReviewDate?.slice(0, 10) ?? '')
  )
}

const offeredMonths: Record<number, number> = { 1: 24, 2: 12, 3: 6 }

export function reviewMonths(tier: number): number {
  return offeredMonths[tier] ?? 12
}

export function offeredReviewDate(tier: number, today: Date): string {
  const target = new Date(
    Date.UTC(today.getUTCFullYear(), today.getUTCMonth() + reviewMonths(tier), 1),
  )
  const last = new Date(Date.UTC(target.getUTCFullYear(), target.getUTCMonth() + 1, 0)).getUTCDate()

  target.setUTCDate(Math.min(today.getUTCDate(), last))

  return target.toISOString().slice(0, 10)
}

export const signalChartPath = `${base}/Signals/Chart`

export function governancePath(modelId: number): string {
  return `EntityAnalysisModel:${modelId},~governance`
}
