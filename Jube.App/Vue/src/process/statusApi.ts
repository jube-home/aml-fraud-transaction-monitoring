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

export const monitoringPermission = 86
export const requeuePermission = 84
export const deadStatus = 4

export interface EngineStatus {
  reachable: boolean
  authenticated: boolean
  version: string | null
  roundTripMilliseconds: number
  problem: string | null
}

export interface Load {
  activeInstances: number
  completedLastDay: number
  openIncidents: number
}

export interface Backlog {
  topic: string
  waiting: number
  locked: number
  oldestWaiting: string | null
  oldestWaitingSeconds: number | null
}

export interface OutboxSummary {
  pending: number
  processing: number
  done: number
  dead: number
  oldestPendingSeconds: number | null
}

export interface DecisionLogSummary {
  outstanding: number
  exhausted: number
}

export interface EmissionSummary {
  recorded: number
  failed: number
  skipped: number
}

export interface Emission {
  id: number
  eventKind: number
  businessKey: string | null
  status: number
  outboxId: number | null
  reasonCode: string | null
  eventJson: string
  createdDate: string
}

export interface StepSummary {
  completed: number
  modelledErrors: number
  failed: number
  running: number
  unacknowledged: number
}

export interface DefinitionSummary {
  definitionKey: string
  definitionName?: string | null
  approvedVersion: number | null
  instancesStarted: number
  lastStarted: string | null
}

export interface Metrics {
  since: string
  instancesStarted: number
  stepsCompleted: number
  stepsModelledError: number
  stepsFailed: number
  eventsDone: number
  eventsDeferred: number
  eventsRetried: number
  eventsDead: number
}

export interface ProcessStatus {
  engine: EngineStatus
  load: Load | null
  backlog: Backlog[]
  outbox: OutboxSummary
  steps: StepSummary
  emissions: EmissionSummary
  decisionLog: DecisionLogSummary
  enabledHooks: number
  definitions: DefinitionSummary[]
  metrics: Metrics
}

export interface OutboxRow {
  id: number
  eventKind: number
  businessKey: string
  status: number
  attempts: number
  reasonCode: string | null
  createdDate: string
  nextAttemptDate: string
  hooksMatched: number | null
  hooksFired: number | null
}

const base = '/api/ProcessMonitoring'

export const statusKey = ['service', 'ProcessMonitoring'] as const
export const statusQueryKey = [...statusKey, 'status'] as const
export const deadKey = [...statusKey, 'dead'] as const
export const emissionsKey = [...statusKey, 'emissions'] as const

export const statusApi = {
  status: () => useApi<ProcessStatus>(`${base}/Status`),
  dead: () => useApi<OutboxRow[]>(`${base}/Outbox/ByStatusId/${deadStatus}`),
  emissionProblems: () =>
    useApi<Emission[]>(`${base}/Emissions/Search`, { method: 'POST', body: { problems: true } }),
  requeue: (id: number) => useApi<void>(`${base}/Outbox/${id}/Requeue`, { method: 'POST' }),
}

export interface Duration {
  unit: 'seconds' | 'minutes' | 'hours' | 'days'
  value: number
}

export function duration(seconds: number): Duration {
  if (seconds < 120) return { unit: 'seconds', value: Math.max(Math.round(seconds), 0) }
  if (seconds < 7200) return { unit: 'minutes', value: Math.round(seconds / 60) }
  if (seconds < 172800) return { unit: 'hours', value: Math.round(seconds / 3600) }

  return { unit: 'days', value: Math.round(seconds / 86400) }
}

export function engineHealthy(engine: EngineStatus): boolean {
  return engine.reachable && engine.authenticated
}

export function keepingUp(backlog: Backlog[], thresholdSeconds: number): boolean {
  return backlog.every(
    (b) => b.oldestWaitingSeconds === null || b.oldestWaitingSeconds < thresholdSeconds,
  )
}
