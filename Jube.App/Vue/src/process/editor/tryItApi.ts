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

import { useApi } from '../../api/useApi'
import type { GuardFinding } from '../processApi'

export const tryItPermission = 81
export const maximumSample = 500
export const defaultSample = 100

export interface Pair {
  name: string
  value: string
}

export interface TryItSaved {
  versionId: number | null
  findings: GuardFinding[]
}

export interface TryItTarget {
  versionId: number | null
  dirty: boolean
  blocked: string | null
  save: () => Promise<TryItSaved | null>
}

export interface DryRunRequest {
  variables: Pair[]
  choices: Pair[]
  results: Pair[]
  failingSteps: string[]
}

export interface DryRunStep {
  sequence: number
  elementId: string
  name: string
  kind: string
  sentence: string
  flowId: string | null
}

export interface DryRunOption {
  key: string
  label: string
}

export const dryRunDecisionKind = { task: 1, wait: 2 } as const

export interface DryRunDecision {
  elementId: string
  name: string
  kindId: number
  options: DryRunOption[]
  used: string
}

export interface DryRunSimulated {
  elementId: string
  name: string
  kindId: number
  target: string
  accessId: number
  arguments: Pair[]
  result: string
}

export interface DryRunProblem {
  elementId: string | null
  code: string
  message: string
}

export interface Unreached {
  elementId: string
  name: string
}

export interface DryRunResult {
  ran: boolean
  findings: GuardFinding[]
  completed: boolean
  outcome: string | null
  outcomeElementId: string | null
  problem: DryRunProblem | null
  steps: DryRunStep[]
  flowsTaken: string[]
  variables: Pair[]
  decisions: DryRunDecision[]
  simulated: DryRunSimulated[]
  unreached: Unreached[]
}

export interface BacktestWeight {
  elementId: string
  key: string
  weight: number
}

export interface BacktestRequest {
  caseWorkflowGuid: string | null
  caseWorkflowStatusGuid: string | null
  sampleSize: number
  from: string | null
  to: string | null
  variables: Pair[]
  weights: BacktestWeight[]
}

export interface BacktestCount {
  elementId: string
  name: string
  count: number
}

export interface BacktestBranch {
  flowId: string
  name: string
  fromElementId: string
  fromName: string
  count: number
}

export interface BacktestStopped {
  caseId: number
  caseKeyValue: string
  elementId: string | null
  code: string
  message: string
}

export interface BacktestResult {
  ran: boolean
  findings: GuardFinding[]
  sampled: number
  completed: number
  stopped: number
  outcomes: BacktestCount[]
  branches: BacktestBranch[]
  neverReached: Unreached[]
  stoppedCases: BacktestStopped[]
}

export interface BacktestStatus {
  guid: string
  name: string
}

export interface BacktestWorkflow {
  guid: string
  name: string
  statuses: BacktestStatus[]
}

export const scopesKey = ['service', 'ProcessBacktest', 'scopes'] as const

export const tryItApi = {
  dryRunVersion: (versionId: number, request: DryRunRequest) =>
    useApi<DryRunResult>(`/api/ProcessDryRun/Version/${versionId}`, {
      method: 'POST',
      body: request,
    }),
  backtestVersion: (versionId: number, request: BacktestRequest) =>
    useApi<BacktestResult>(`/api/ProcessBacktest/Version/${versionId}`, {
      method: 'POST',
      body: request,
    }),
  scopes: () => useApi<BacktestWorkflow[]>('/api/ProcessBacktest/Scopes'),
}

export function toPairs(record: Record<string, string>): Pair[] {
  return Object.entries(record).map(([name, value]) => ({ name, value }))
}

export function cleanPairs(rows: Pair[]): Pair[] {
  return rows
    .map((row) => ({ name: row.name.trim(), value: row.value }))
    .filter((row) => row.name !== '')
}
