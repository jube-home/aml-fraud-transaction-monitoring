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

export interface Recommendation {
  recommendationId: number
  cases: number
  value: number | null
  threshold: number | null
}

export interface Replay {
  guid: string
  statusId: number
  agentDefinitionHash: string
  modelName: string | null
  fromDate: string
  toDate: string
  asOfMinutes: number
  casesSelected: number
  scored: number
  unusable: number
  agreed: number
  missedRisk: number
  overEscalation: number
  inconclusive: number
  agreementRate: number | null
  error: string | null
  createdDate: string
  createdUser: string
  prompt: string
  builtInPrompt: boolean
  maximumCases: number
  caseWorkflowGuid: string | null
  startedDate: string | null
  completedDate: string | null
  audited: number
  awaitingAudit: number
  recommendations: Recommendation[]
}

export interface ReplayResult {
  id: number
  caseId: number
  caseWorkflowName: string | null
  caseKey: string | null
  caseKeyValue: string | null
  humanOutcomeId: number
  recommendedOutcomeId: number | null
  verdictId: number
  asOfDate: string
  rationale: string | null
  evidence: string[]
  dispositionId: number | null
  dispositionUser: string | null
  dispositionDate: string | null
  notes: number
  caseCreatedDate: string | null
  closedDate: string | null
  closedUser: string | null
}

export interface ReplayResults {
  replay: Replay | null
  results: ReplayResult[]
  withheld: number
}

export interface ReplayNote {
  id: number
  note: string
  createdUser: string
  createdDate: string
}

export interface Difference {
  caseId: number
  caseKey: string | null
  caseKeyValue: string | null
  humanOutcomeId: number
  firstOutcomeId: number
  secondOutcomeId: number
  firstResultId: number
  secondResultId: number
}

export interface Comparison {
  first: Replay | null
  second: Replay | null
  commonCases: number
  sameRecommendation: number
  firstAgreed: number
  secondAgreed: number
  differences: Difference[]
}

export type ReplayAddress =
  | { kind: 'list' }
  | { kind: 'start' }
  | { kind: 'replay'; guid: string }
  | { kind: 'result'; guid: string; id: number }
  | { kind: 'compare'; first: string; second: string }

export const replayKey = ['service', 'CaseAgentReplay'] as const
export const replayResultsKey = (guid: string) => [...replayKey, guid, 'results'] as const
export const replayNotesKey = (id: number) => [...replayKey, 'notes', id] as const
export const replayCompareKey = (first: string, second: string) =>
  [...replayKey, 'compare', first, second] as const

export const replayState = { pending: 1, running: 2, completed: 3, failed: 4 } as const
export const replayVerdict = {
  agreed: 1,
  missedRisk: 2,
  overEscalated: 3,
  inconclusive: 4,
  unusable: 5,
} as const
export const replayVerdicts = [2, 3, 4, 5, 1] as const
export const replayDispositions = [1, 2, 3] as const
export const maximumNote = 2000

const base = '/api/CaseAgentReplay'

export const replayApi = {
  list: () => useApi<Replay[]>(base),
  start: (fromDate: string, toDate: string, maximumCases: number, asOfMinutes: number) =>
    useApi<string>(`${base}/Start`, {
      method: 'POST',
      body: { fromDate, toDate, maximumCases, asOfMinutes },
    }),
  compare: (first: string, second: string) =>
    useApi<Comparison>(`${base}/Compare/${first}/${second}`),
  results: (guid: string) => useApi<ReplayResults>(`${base}/${guid}/Results`),
  notes: (resultId: number) => useApi<ReplayNote[]>(`${base}/Result/${resultId}/Notes`),
  setDisposition: (resultId: number, dispositionId: number) =>
    useApi<ReplayResult>(`${base}/Result/Disposition`, {
      method: 'POST',
      body: { resultId, dispositionId },
    }),
  addNote: (resultId: number, note: string) =>
    useApi<ReplayNote>(`${base}/Result/Note`, { method: 'POST', body: { resultId, note } }),
}

export function percent(rate: number | null): string {
  return rate === null ? '–' : `${(rate * 100).toFixed(1)}%`
}

export function windowValid(from: string, to: string): boolean {
  return from.length > 0 && to.length > 0 && from <= to
}

export function comparable(selected: string[]): boolean {
  return selected.length === 2 && selected[0] !== selected[1]
}

export function stateTone(statusId: number): GridTone {
  return statusId === replayState.completed
    ? 'success'
    : statusId === replayState.failed
      ? 'error'
      : statusId === replayState.running
        ? 'info'
        : 'neutral'
}

export function verdictTone(verdictId: number): GridTone {
  return verdictId === replayVerdict.agreed
    ? 'success'
    : verdictId === replayVerdict.missedRisk
      ? 'error'
      : verdictId === replayVerdict.overEscalated
        ? 'warning'
        : 'neutral'
}

export function recommendationTone(recommendationId: number): GridTone {
  if (recommendationId === 3) return 'error'
  if (recommendationId === 7) return 'success'

  return recommendationId >= 8 ? 'info' : 'warning'
}

export function outcomeKey(outcomeId: number | null): string {
  return outcomeId === null ? 'none' : outcomeId === 1 || outcomeId === 2 ? String(outcomeId) : '0'
}

export function toneClass(prefix: 'badge' | 'alert', tone: GridTone): string {
  if (tone === 'neutral') return prefix === 'badge' ? 'badge-ghost' : ''

  return {
    info: `${prefix}-info`,
    success: `${prefix}-success`,
    warning: `${prefix}-warning`,
    error: `${prefix}-error`,
  }[tone]
}

export function recommendationFigures(recommendation: Recommendation): {
  cases: number
  value: string
  threshold: string
} {
  const counted = recommendation.recommendationId === 1

  const shown = (figure: number | null): string =>
    figure === null ? '–' : counted ? String(figure) : percent(figure)

  return {
    cases: recommendation.cases,
    value: shown(recommendation.value),
    threshold: shown(recommendation.threshold),
  }
}

export function awaitingAudit(result: ReplayResult): boolean {
  return result.verdictId !== replayVerdict.agreed && result.dispositionId === null
}

export function auditOrder(results: ReplayResult[]): ReplayResult[] {
  const rank = (result: ReplayResult): number =>
    replayVerdicts.indexOf(result.verdictId as (typeof replayVerdicts)[number])

  return [...results].sort(
    (a, b) =>
      rank(a) - rank(b) ||
      Number(awaitingAudit(b)) - Number(awaitingAudit(a)) ||
      a.caseId - b.caseId,
  )
}

export function nextToAudit(results: ReplayResult[], currentId: number): number | undefined {
  const waiting = auditOrder(results).filter(
    (result) => awaitingAudit(result) && result.id !== currentId,
  )
  const ordered = auditOrder(results)
  const position = ordered.findIndex((result) => result.id === currentId)
  const after = ordered.slice(position + 1).find((result) => awaitingAudit(result))

  return (after ?? waiting[0])?.id
}

export function filterResults(
  results: ReplayResult[],
  verdictId: number,
  waitingOnly: boolean,
): ReplayResult[] {
  return auditOrder(results).filter(
    (result) =>
      (verdictId === 0 || result.verdictId === verdictId) &&
      (!waitingOnly || awaitingAudit(result)),
  )
}

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
const identifier = /^[1-9]\d{0,17}$/

export function encodeReplayAddress(address: ReplayAddress): string {
  if (address.kind === 'start') return 'start'
  if (address.kind === 'replay') return `replay:${address.guid}`
  if (address.kind === 'result') return `replay:${address.guid}/result:${address.id}`
  if (address.kind === 'compare') return `compare:${address.first}+${address.second}`

  return ''
}

export function decodeReplayAddress(text: string | undefined): ReplayAddress {
  if (!text) return { kind: 'list' }
  if (text === 'start') return { kind: 'start' }

  const [head, tail] = text.split('/')
  const [kind, value] = (head ?? '').split(':')

  if (kind === 'compare' && value !== undefined && tail === undefined) {
    const [first, second] = value.split('+')

    return first !== undefined &&
      second !== undefined &&
      guid.test(first) &&
      guid.test(second) &&
      first !== second
      ? { kind: 'compare', first, second }
      : { kind: 'list' }
  }

  if (kind !== 'replay' || value === undefined || !guid.test(value)) return { kind: 'list' }
  if (tail === undefined) return { kind: 'replay', guid: value }

  const [part, id] = tail.split(':')

  return part === 'result' && id !== undefined && identifier.test(id)
    ? { kind: 'result', guid: value, id: Number(id) }
    : { kind: 'replay', guid: value }
}
