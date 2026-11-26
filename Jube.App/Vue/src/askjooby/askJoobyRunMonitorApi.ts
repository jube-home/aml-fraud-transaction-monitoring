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
import type { EffortGrade, HealthLevel, TurnHealth } from './turnHealth'

export const readRunsPermission = 89
export const controlRunsPermission = 90
export const runsPermissions = [readRunsPermission, controlRunsPermission]

export const runStates = [
  'Live',
  'Completed',
  'WrappedUp',
  'Stopped',
  'Failed',
  'Abandoned',
] as const

export type RunState = (typeof runStates)[number]

export const runStateIds: Record<RunState, number> = {
  Live: 1,
  Completed: 2,
  WrappedUp: 3,
  Stopped: 4,
  Failed: 5,
  Abandoned: 6,
}

export const runStateNames: Record<number, RunState> = {
  1: 'Live',
  2: 'Completed',
  3: 'WrappedUp',
  4: 'Stopped',
  5: 'Failed',
  6: 'Abandoned',
}

export const nodeStateKeys: Record<number, string> = {
  1: 'askJoobyRuns.outcomes.running',
  2: 'askJoobyRuns.outcomes.completed',
  3: 'askJoobyRuns.outcomes.failed',
  4: 'askJoobyRuns.outcomes.cancelled',
}

export const callStatusKeys: Record<number, string> = {
  1: 'askJoobyRuns.outcomes.completed',
  2: 'askJoobyRuns.outcomes.failed',
  3: 'askJoobyRuns.outcomes.running',
}

export const pathItemStatusKeys: Record<number, string> = {
  1: 'askJoobyRuns.outcomes.completed',
  2: 'askJoobyRuns.outcomes.failed',
  3: 'askJoobyRuns.outcomes.running',
  4: 'askJoobyRuns.outcomes.cancelled',
  5: 'askJoobyRuns.outcomes.refused',
  6: 'askJoobyRuns.path.refusals.DuplicateSpawn',
  7: 'askJoobyRuns.path.refusals.SpawnCap',
  8: 'askJoobyRuns.path.refusals.OffPlanSpawn',
}

export const pathStepStatusNames: Record<number, string> = {
  1: 'Delegated',
  2: 'NoEvidence',
  3: 'Pending',
  4: 'InProgress',
  5: 'Done',
  6: 'Blocked',
  7: 'Skipped',
  8: 'Returned',
}

export const pathItemKind = {
  plan: 1,
  toolCall: 2,
  delegation: 3,
  refusal: 4,
  spawnRefusal: 5,
} as const

export const pathItemKindNames: Record<number, string> = {
  1: 'Plan',
  2: 'ToolCall',
  3: 'Delegation',
  4: 'Refusal',
  5: 'SpawnRefusal',
}

export const runEventKind = {
  planWritten: 1,
  planUpdated: 2,
  anchored: 3,
  softSteer: 4,
  driftDetected: 5,
  driftSteer: 6,
  wrapUp: 7,
  userStop: 8,
  userSteer: 9,
  replan: 10,
  refusal: 11,
  resume: 12,
  userFlag: 13,
  compactionFailed: 14,
  compacted: 15,
  onTaskVerdict: 16,
} as const

export const runEventKindNames: Record<number, string> = {
  1: 'PlanWritten',
  2: 'PlanUpdated',
  3: 'Anchored',
  4: 'SoftSteer',
  5: 'DriftDetected',
  6: 'DriftSteer',
  7: 'WrapUp',
  8: 'UserStop',
  9: 'UserSteer',
  10: 'Replan',
  11: 'Refusal',
  12: 'Resume',
  13: 'UserFlag',
  14: 'CompactionFailed',
  15: 'Compacted',
  16: 'OnTaskVerdict',
}

export const healthFlags = [
  'RetryLoop',
  'FanOut',
  'Bounce',
  'OffPlan',
  'Drift',
  'WrapUp',
  'GuardBlock',
  'EffortNoOutput',
  'Steered',
  'UserStopped',
  'AnomalousFinish',
  'RoutingFallback',
  'OffAsk',
  'NotWhatIAsked',
] as const

export type HealthFlag = (typeof healthFlags)[number]

export const healthFlagIds: Record<HealthFlag, number> = {
  RetryLoop: 1,
  FanOut: 2,
  Bounce: 4,
  OffPlan: 8,
  Drift: 16,
  WrapUp: 32,
  GuardBlock: 64,
  EffortNoOutput: 128,
  Steered: 256,
  UserStopped: 512,
  AnomalousFinish: 1024,
  RoutingFallback: 2048,
  OffAsk: 4096,
  NotWhatIAsked: 8192,
}

export const filterableHealthFlags: HealthFlag[] = [
  'RetryLoop',
  'FanOut',
  'Bounce',
  'OffPlan',
  'Drift',
  'WrapUp',
  'GuardBlock',
  'EffortNoOutput',
  'AnomalousFinish',
  'RoutingFallback',
  'OffAsk',
  'NotWhatIAsked',
]

export const stopReasons = [
  'SoftSteer',
  'IterationCap',
  'WallClock',
  'Idle',
  'Budget',
  'SpawnCap',
  'ToolCap',
  'Depth',
  'LoopDetected',
  'HandBackCap',
  'GuardBlock',
  'Error',
  'Cancelled',
  'UserStopped',
  'Drift',
  'Abandoned',
] as const

export type StopReason = (typeof stopReasons)[number]

export const stopReasonIds: Record<StopReason, number> = {
  SoftSteer: 2,
  IterationCap: 3,
  WallClock: 4,
  Idle: 5,
  Budget: 6,
  SpawnCap: 7,
  ToolCap: 8,
  Depth: 9,
  LoopDetected: 10,
  HandBackCap: 11,
  GuardBlock: 12,
  Error: 13,
  Cancelled: 14,
  UserStopped: 15,
  Drift: 16,
  Abandoned: 17,
}

export type Alignment = 'None' | 'OnPlan' | 'OffPlan' | 'Repeat'

export interface RunRow {
  rootRunId: number
  tenantRegistryId: number | null
  tenantName: string | null
  createdUser: string | null
  createdDate: string | null
  lastActivityDate: string | null
  ask: string
  agent: string | null
  routingStage: string | null
  stateId: number
  stopReasonId: number | null
  stopReason: string | null
  durationMs: number | null
  inputTokens: number
  outputTokens: number
  cachedInputTokens: number
  cost: number | null
  agents: number
  toolCalls: number
  modelCalls: number
  planSteps: number
  planStepsDelegated: number
  offPlan: number
  health: HealthFlag[]
  settingsStamp: string | null
  promptAdditionsHash?: string | null
  stopRequestedDate: string | null
  healthLevel: HealthLevel
  healthEffort: EffortGrade
  peakHealthLevel: HealthLevel
  peakHealthEffort: EffortGrade
  processInstanceId: number | null
}

export interface RunList {
  canControl: boolean
  landlord: boolean
  liveCount: number
  hasMore: boolean
  nextAfterId: number | null
  rows: RunRow[]
}

export interface RunNode {
  runId: number
  parentRunId: number | null
  agent: string | null
  depth: number
  stateId: number
  durationMs: number | null
  createdDate: string | null
  inputTokens: number
  outputTokens: number
  cachedInputTokens: number
  toolCalls: number
  modelCalls: number
  task: string | null
  result: string | null
  truncated: boolean
  alignment: Alignment
  planStepNumber: number | null
}

export interface RunToolCall {
  id: number
  runId: number
  tool: string | null
  statusId: number
  durationMs: number | null
  createdDate: string | null
  arguments: string | null
  result: string | null
  truncated: boolean
}

export interface RunModelCall {
  id: number
  runId: number
  inputTokens: number | null
  outputTokens: number | null
  cachedInputTokens: number | null
  finishReason: string
  durationMs: number | null
  firstChunkMs: number | null
  createdDate: string | null
}

export interface RunFinding {
  flag: HealthFlag
  runId: number | null
  subject: string
  count: number
}

export interface RunGuardRejection {
  ruleName: string | null
  pipeline: string | null
  createdDate: string | null
}

export interface PathStep {
  number: number
  step: string
  specialist: string | null
  stable: string | null
  check: string | null
  statusId: number
  delegations: number
}

export interface PathRevision {
  number: number
  createdDate: string | null
  accepted: boolean
  steps: PathStep[]
  reason: string | null
  replan: boolean
}

export interface PathItem {
  sequence: number
  kindId: number
  name: string | null
  runId: number | null
  toolCallId: number | null
  statusId: number
  durationMs: number | null
  startedDate: string | null
  alignment: Alignment
  planStepNumber: number | null
  descendants: number
}

export interface PathMarker {
  sequence: number
  reason: 'UnplannedSpecialist' | 'DuplicateDelegation'
  subject: string | null
  outcome: string | null
}

export interface RunPath {
  hasPlan: boolean
  stepStatusFromEvents: boolean
  revisions: PathRevision[]
  steps: PathStep[]
  items: PathItem[]
  marker: PathMarker | null
}

export interface RunEvent {
  id: number
  kindId: number
  detail: string | null
  createdUser: string | null
  createdDate: string | null
}

export interface ControlResult {
  rootRunId: number
  outcome: 'Accepted' | 'Forced' | 'AlreadyFinished'
  stateId: number
  stopReason: string | null
}

export interface RunDetail {
  summary: RunRow
  canControl: boolean
  payloadLimit: number
  nodes: RunNode[]
  toolCalls: RunToolCall[]
  modelCalls: RunModelCall[]
  findings: RunFinding[]
  guardRejections: RunGuardRejection[]
  path: RunPath
  events: RunEvent[]
  turnHealth: TurnHealth
}

export interface RunFilter {
  state: number | ''
  stopReason: number | ''
  agent: string
  user: string
  health: number | ''
  minDurationSeconds: string
  minTokens: string
  tenant: string
  from: string
  to: string
}

export const emptyFilter: RunFilter = {
  state: '',
  stopReason: '',
  agent: '',
  user: '',
  health: '',
  minDurationSeconds: '',
  minTokens: '',
  tenant: '',
  from: '',
  to: '',
}

const base = '/api/AskJoobyRunMonitor'

export const runsKey = (filter: RunFilter, after: number | null) =>
  ['service', 'AskJoobyRunMonitor', 'list', filter, after] as const

export const runKey = (rootRunId: number) =>
  ['service', 'AskJoobyRunMonitor', 'run', rootRunId] as const

export function filterQuery(
  filter: RunFilter,
  afterId: number | null,
): Record<string, string | number> {
  const query: Record<string, string | number> = {}

  if (filter.state !== '') query.stateId = filter.state

  if (filter.stopReason !== '') query.stopReasonId = filter.stopReason

  if (filter.health !== '') query.healthFlagId = filter.health

  for (const key of ['agent', 'user'] as const) {
    if (filter[key].trim() !== '') query[key] = filter[key].trim()
  }

  for (const key of ['minDurationSeconds', 'minTokens'] as const) {
    const parsed = Number.parseInt(filter[key], 10)

    if (Number.isInteger(parsed) && parsed > 0) query[key] = parsed
  }

  const tenant = Number.parseInt(filter.tenant, 10)

  if (Number.isInteger(tenant) && tenant > 0) query.tenantRegistryId = tenant

  if (filter.from !== '') query.from = new Date(filter.from).toISOString()

  if (filter.to !== '') query.to = new Date(filter.to).toISOString()

  if (afterId !== null) query.afterId = afterId

  return query
}

export const runMonitorApi = {
  list: (filter: RunFilter, afterId: number | null) =>
    useApi<RunList>(base, { method: 'POST', body: filterQuery(filter, afterId) }),
  get: (rootRunId: number) => useApi<RunDetail>(`${base}/${rootRunId}`),
  toolCall: (rootRunId: number, toolCallId: number) =>
    useApi<RunToolCall>(`${base}/${rootRunId}/ToolCalls/${toolCallId}`),
  stop: (rootRunId: number) =>
    useApi<ControlResult>(`${base}/${rootRunId}/Stop`, { method: 'POST' }),
  steer: (rootRunId: number, text: string) =>
    useApi<ControlResult>(`${base}/${rootRunId}/Steer`, { method: 'POST', body: { text } }),
}

export const livePollMilliseconds = 3000

export function pollInterval(list: RunList | undefined, filter: RunFilter): number | false {
  const wantsLive =
    filter.state === runStateIds.Live ||
    (list?.rows.some((row) => row.stateId === runStateIds.Live) ?? false)

  return wantsLive ? livePollMilliseconds : false
}

export function stateClass(stateId: number): string {
  return (
    {
      1: 'badge-info',
      2: 'badge-success',
      3: 'badge-warning',
      4: 'badge-neutral',
      5: 'badge-error',
      6: 'badge-ghost',
    }[stateId] ?? 'badge-ghost'
  )
}

export function healthClass(flag: HealthFlag): string {
  return flag === 'RoutingFallback' ||
    flag === 'WrapUp' ||
    flag === 'AnomalousFinish' ||
    flag === 'OffAsk'
    ? 'badge-warning'
    : 'badge-error'
}

export function alignmentClass(alignment: Alignment): string {
  return {
    None: 'badge-ghost',
    OnPlan: 'badge-success',
    OffPlan: 'badge-error',
    Repeat: 'badge-warning',
  }[alignment]
}

export function duration(milliseconds: number | null): string {
  if (milliseconds === null) return ''

  if (milliseconds < 1000) return `${milliseconds} ms`

  const seconds = milliseconds / 1000

  if (seconds < 60) return `${seconds.toFixed(1)} s`

  const minutes = Math.floor(seconds / 60)

  return `${minutes} min ${Math.round(seconds - minutes * 60)} s`
}

export function tokens(value: number): string {
  return value >= 1_000_000
    ? `${(value / 1_000_000).toFixed(1)}M`
    : value >= 1000
      ? `${(value / 1000).toFixed(1)}k`
      : String(value)
}

export function planProgress(row: RunRow): string {
  return row.planSteps === 0 ? '' : `${row.planStepsDelegated}/${row.planSteps}`
}

export function ageSeconds(value: string | null, now: number): number | null {
  if (value === null) return null

  const parsed = Date.parse(value.endsWith('Z') ? value : `${value}Z`)

  return Number.isNaN(parsed) ? null : Math.max(0, Math.round((now - parsed) / 1000))
}

export interface TreeNode {
  node: RunNode
  children: TreeNode[]
}

export function buildTree(nodes: RunNode[]): TreeNode[] {
  const byId = new Map<number, TreeNode>(nodes.map((node) => [node.runId, { node, children: [] }]))
  const roots: TreeNode[] = []

  for (const entry of byId.values()) {
    const parent = entry.node.parentRunId === null ? undefined : byId.get(entry.node.parentRunId)

    if (parent) parent.children.push(entry)
    else roots.push(entry)
  }

  return roots
}

export function flattenTree(roots: TreeNode[]): RunNode[] {
  return roots.flatMap((entry) => [entry.node, ...flattenTree(entry.children)])
}

export interface PathLayout {
  width: number
  height: number
  steps: { number: number; x: number; y: number; width: number; height: number; step: PathStep }[]
  items: { item: PathItem; x: number; y: number; lane: 'plan' | 'flow' | 'off' }[]
  flowY: number | null
  offY: number | null
  markerX: number | null
}

const flowSpacing = 116

export function layoutPath(path: RunPath, minimumWidth = 900): PathLayout {
  const flowCount = path.items.filter((item) => laneOf(item) === 'flow').length
  const offCount = path.items.filter((item) => laneOf(item) === 'off').length
  const width = Math.max(minimumWidth, 24 + Math.max(flowCount, offCount) * flowSpacing)
  const stepCount = Math.max(path.steps.length, 1)
  const gap = 8
  const boxWidth = (width - gap * (stepCount - 1)) / stepCount
  const steps = path.steps.map((step, index) => ({
    number: step.number,
    x: index * (boxWidth + gap),
    y: 8,
    width: boxWidth,
    height: 48,
    step,
  }))
  const stepX = new Map(steps.map((entry) => [entry.number, entry.x + entry.width / 2]))
  const rows = new Map<number, number>()
  const planTop = 8 + 48 + 20
  const rowHeight = 22
  let flowIndex = 0
  let offIndex = 0

  const staged = path.items.map((item) => {
    const lane = laneOf(item)

    if (lane === 'off') return { item, lane, x: 12 + offIndex++ * flowSpacing, row: 0 }

    if (lane === 'flow') return { item, lane, x: 12 + flowIndex++ * flowSpacing, row: 0 }

    const x = stepX.get(item.planStepNumber ?? -1) ?? 12
    const row = rows.get(x) ?? 0

    rows.set(x, row + 1)

    return { item, lane, x, row }
  })

  const planRows = Math.max(0, ...[...rows.values()])
  const flowY = planTop + planRows * rowHeight + 36
  const offY = offCount > 0 ? flowY + 52 : null

  const items = staged.map((entry) => ({
    item: entry.item,
    lane: entry.lane,
    x: entry.x,
    y:
      entry.lane === 'off'
        ? offY!
        : entry.lane === 'flow'
          ? flowY
          : planTop + entry.row * rowHeight,
  }))

  const marker =
    path.marker === null
      ? undefined
      : items.find((entry) => entry.item.sequence === path.marker!.sequence)

  return {
    width,
    height: (offY ?? flowY) + 28,
    steps,
    items,
    flowY: flowCount > 0 ? flowY : null,
    offY,
    markerX: marker === undefined ? null : marker.x,
  }
}

function laneOf(item: PathItem): 'plan' | 'flow' | 'off' {
  if (item.alignment === 'OffPlan' || item.alignment === 'Repeat') return 'off'

  return item.kindId === pathItemKind.delegation && item.planStepNumber !== null ? 'plan' : 'flow'
}
