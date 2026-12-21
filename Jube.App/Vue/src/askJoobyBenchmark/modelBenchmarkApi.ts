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

export interface ModelProfile {
  id: number
  guid: string
  name: string | null
  description: string | null
  endpoint: string | null
  model: string | null
  apiKeySet: boolean
  thirdParty: boolean
  thinkingDialectId: number
  enableThinking: boolean
  planningCallThinking: boolean
  thinkingEffort: number
  temperature: number | null
  maxOutputTokens: number | null
  contextWindowTokens: number | null
  memoryTierId: number
  parameterBillions: number | null
  inputPricePerMillion: number | null
  outputPricePerMillion: number | null
  baseline: boolean
  active: boolean
  version: number
}

export type ModelProfileInput = Omit<ModelProfile, 'id' | 'guid' | 'apiKeySet' | 'version'> & {
  guid?: string
}

export interface BenchmarkInstance {
  guid: string
  profileGuid: string
  profileName: string | null
  kindId: number
  statusId: number
  cancelRequested: boolean
  progress: number
  stopCauseId: number | null
  stopCause: string | null
  errorCodeId: number | null
  error: string | null
  model: string | null
  endpointHost: string | null
  thinkingDialectId: number
  enableThinking: boolean
  planningCallThinking: boolean
  thinkingEffort: number
  repeats: number
  areaIds: number[]
  maxAsks: number
  maxTokens: number
  asksTotal: number
  asksDone: number
  asksPassed: number
  asksErrored: number
  probesTotal: number
  probesPassed: number
  probesWarned: number
  probesFailed: number
  inputTokens: number
  outputTokens: number
  corpusHash: string | null
  ragBuild: string | null
  settingsStamp: string | null
  createdUser: string | null
  egressConfirmedUser: string | null
  egressConfirmedDate: string | null
  createdDate: string | null
  startedDate: string | null
  completedDate: string | null
  heartbeatDate: string | null
}

export interface LoadResult {
  concurrency: number
  requests: number
  errored: number
  firstTokenP50Ms: number
  firstTokenP95Ms: number
  durationP50Ms: number
  durationP95Ms: number
  outputTokensPerSecond: number
  inputTokens: number
  outputTokens: number
}

export interface ProbeResult {
  probeId: number
  title: string | null
  meaning: string | null
  outcomeId: number
  blocking: boolean
  observedId: number | null
  observed: string | null
  observedValue: number | null
  httpStatus: number | null
  hint: string | null
  sample: string | null
  inputTokens: number
  outputTokens: number
  durationMs: number
}

export interface AskResult {
  askId: string | null
  ask: string | null
  capabilityId: string | null
  areaId: number
  repeat: number
  passed: boolean
  errorKindId: number
  errorKind: string | null
  stopReason: string | null
  expectedTools: string[]
  expectedToolsCalled: number
  toolCalls: number
  failedToolCalls: number
  unexpectedWriteCalls: number
  ragSearches: number
  delegations: number
  modelCalls: number
  maxToolCalls: number
  maxModelCalls: number
  inputTokens: number
  outputTokens: number
  durationMs: number
  routedAgentType: string | null
  expectedRoute: string | null
  routeMatched: boolean | null
  failures: string[]
  answerExcerpt: string | null
  conversationId: number | null
}

export interface SummaryRow {
  areaId: number | null
  asks: number
  passed: number
  passRate: number
  toolRecall: number | null
  wastedCallsPerAsk: number
  unexpectedWriteCalls: number
  meanTokensPerAsk: number
  durationP50Ms: number | null
  durationP90Ms: number | null
  flakeRate: number | null
  inputTokens: number
  outputTokens: number
}

export interface ErrorCount {
  errorKindId: number
  errorKind: string | null
  count: number
}

export interface RoleVerdict {
  mainChat: boolean
  validator: boolean
  utility: boolean
  jsonSteps: boolean
}

export interface ViabilityComponent {
  name: string
  weight: number
  value: number
}

export interface Viability {
  score: number | null
  low: number | null
  high: number | null
  noBaseline: boolean
  tooFewAsks: boolean
  gateFailures: string[]
  components: ViabilityComponent[]
  version: number
  baselineWeak: boolean
  partial: boolean
}

export function viabilityComponentKey(name: string): string {
  switch (name) {
    case 'ToolRecall':
      return 'askJoobyBenchmark.viability.components.ToolRecall'
    case 'ToolCorrectness':
      return 'askJoobyBenchmark.viability.components.ToolCorrectness'
    case 'Reliability':
      return 'askJoobyBenchmark.viability.components.Reliability'
    case 'Efficiency':
      return 'askJoobyBenchmark.viability.components.Efficiency'
    default:
      return 'askJoobyBenchmark.viability.components.Latency'
  }
}

export function formatViability(
  viability: Viability | null | undefined,
  number: (value: number) => string,
): string {
  if (!viability || viability.score === null) return '–'

  if (viability.low === null || viability.high === null || viability.gateFailures.length > 0)
    return number(viability.score)

  return `${number(viability.score)} (${number(viability.low)}-${number(viability.high)})`
}

export interface BenchmarkSummary {
  overall: SummaryRow | null
  areas: SummaryRow[]
  erroredByKind: ErrorCount[]
  load?: LoadResult[] | null
  verdict: RoleVerdict | null
  cost: number | null
  viability: Viability | null
}

export interface ProbeOutcome {
  probeId: number
  outcomeId: number
}

export interface ComparisonRow {
  instanceGuid: string
  profileName: string | null
  model: string | null
  memoryTierId: number
  parameterBillions: number | null
  baseline: boolean
  corpusHash: string | null
  ragBuild: string | null
  differsFromBaseline: boolean
  asks: number
  passed: number
  passRate: number
  toolRecall: number | null
  wastedCallsPerAsk: number
  unexpectedWriteCalls: number
  meanTokensPerAsk: number
  durationP50Ms: number | null
  durationP90Ms: number | null
  flakeRate: number | null
  erroredAsks: number
  costPer100Asks: number | null
  probesPassed: number | null
  probesWarned: number | null
  probesFailed: number | null
  blockingFailures: number | null
  verdict: RoleVerdict | null
  probes: ProbeOutcome[]
  areas: SummaryRow[]
  viability: Viability | null
}

export interface RecommendationCell {
  roleId: number
  memoryTierId: number
  profileName: string | null
  noteId: number
  durationP50Ms: number | null
}

export interface Comparison {
  rows: ComparisonRow[]
  recommendation: RecommendationCell[]
  passRateBar: number
}

export interface StartRequest {
  profileGuid: string
  kindId: number
  repeats: number
  areaIds: number[]
  confirmExternalEgress: boolean
  loadMaxConcurrency?: number
  loadPromptTokens?: number
}

export const kinds = { compatibility: 1, benchmark: 2, load: 3 } as const

export const loadDefaults = { maxConcurrency: 16, promptTokens: 20000 }

export const status = { pending: 1, running: 2, succeeded: 3, failed: 4, cancelled: 5 } as const

export const outcome = { passed: 1, warning: 2, failed: 3, skipped: 4, errored: 5 } as const

export const roles = [1, 2, 3] as const

export const recommendationTiers = [2, 3, 4, 5, 6] as const

export const memoryTiers = [1, 2, 3, 4, 5, 6] as const

export const dialects = [1, 2, 3, 4, 5, 6] as const

export const areas = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15] as const

export const maxCompare = 20
export const viabilityChartPath = '/api/Chart/AskJoobyBenchmark/CompareViability'
export const listInterval = 10_000
export const activeInterval = 3000

const profileBase = '/api/AskJoobyModelProfile'
const runBase = '/api/AskJoobyBenchmarkInstance'

export const profilesKey = ['service', 'AskJoobyModelProfile'] as const
export const runsKey = ['service', 'AskJoobyBenchmarkInstance'] as const

export const profileKey = (guid: string) => [...profilesKey, guid] as const
export const runKey = (guid: string) => [...runsKey, guid] as const
export const runProbesKey = (guid: string) => [...runsKey, guid, 'probes'] as const
export const runAsksKey = (guid: string) => [...runsKey, guid, 'asks'] as const
export const runSummaryKey = (guid: string) => [...runsKey, guid, 'summary'] as const

export const modelBenchmarkApi = {
  profiles: () => useApi<ModelProfile[]>(profileBase),
  profile: (guid: string) => useApi<ModelProfile>(`${profileBase}/ByGuid/${guid}`),
  createProfile: (profile: ModelProfileInput) =>
    useApi<ModelProfile>(profileBase, { method: 'POST', body: profile }),
  updateProfile: (profile: ModelProfileInput) =>
    useApi<ModelProfile>(profileBase, { method: 'PUT', body: profile }),
  removeProfile: (guid: string) =>
    useApi<void>(`${profileBase}/ByGuid/${guid}`, { method: 'DELETE' }),
  setKey: (guid: string, apiKey: string) =>
    useApi<ModelProfile>(`${profileBase}/ByGuid/${guid}/Key`, { method: 'PUT', body: { apiKey } }),
  clearKey: (guid: string) =>
    useApi<ModelProfile>(`${profileBase}/ByGuid/${guid}/Key`, { method: 'DELETE' }),
  runs: (profileGuid?: string) =>
    useApi<BenchmarkInstance[]>(runBase, profileGuid ? { query: { profileGuid } } : undefined),
  run: (guid: string) => useApi<BenchmarkInstance>(`${runBase}/ByGuid/${guid}`),
  probes: (guid: string) => useApi<ProbeResult[]>(`${runBase}/ByGuid/${guid}/ProbeResults`),
  asks: (guid: string) => useApi<AskResult[]>(`${runBase}/ByGuid/${guid}/AskResults`),
  summary: (guid: string) => useApi<BenchmarkSummary>(`${runBase}/ByGuid/${guid}/Summary`),
  start: (request: StartRequest) =>
    useApi<BenchmarkInstance>(runBase, { method: 'POST', body: request }),
  cancel: (guid: string) =>
    useApi<BenchmarkInstance>(`${runBase}/ByGuid/${guid}/Cancel`, { method: 'POST' }),
  removeRun: (guid: string) => useApi<void>(`${runBase}/ByGuid/${guid}`, { method: 'DELETE' }),
  compare: (guids: string[]) =>
    useApi<Comparison>(`${runBase}/Compare`, { method: 'POST', body: { guids } }),
}

export function isActive(statusId: number | undefined): boolean {
  return statusId === status.pending || statusId === status.running
}

export function anyActive(runs: BenchmarkInstance[] | undefined): boolean {
  return (runs ?? []).some((run) => isActive(run.statusId))
}

export function listRefetchInterval(runs: BenchmarkInstance[] | undefined): number {
  return anyActive(runs) ? activeInterval : listInterval
}

export function recordRefetchInterval(statusId: number | undefined): number | false {
  return isActive(statusId) ? activeInterval : false
}

export function statusLabelKey(statusId: number): string {
  return `askJoobyBenchmark.states.${statusId}`
}

export function statusTone(statusId: number): GridTone {
  return statusId === status.succeeded
    ? 'success'
    : statusId === status.failed
      ? 'error'
      : statusId === status.running
        ? 'info'
        : 'neutral'
}

export function outcomeLabelKey(outcomeId: number): string {
  return `askJoobyBenchmark.outcomes.${outcomeId}`
}

export function outcomeTone(outcomeId: number, blocking: boolean): GridTone {
  if (outcomeId === outcome.passed) return 'success'
  if (outcomeId === outcome.warning) return 'warning'
  if (outcomeId === outcome.skipped) return 'neutral'

  return blocking ? 'error' : 'warning'
}

export function kindLabelKey(kindId: number): string {
  return `askJoobyBenchmark.kinds.${kindId}`
}

export function tierLabelKey(tierId: number): string {
  return `askJoobyBenchmark.tiers.${tierId}`
}

export function dialectLabelKey(dialectId: number): string {
  return `askJoobyBenchmark.dialects.${dialectId}`
}

export function areaLabelKey(areaId: number): string {
  return `askJoobyBenchmark.areas.${areaId}`
}

export function roleLabelKey(roleId: number): string {
  return `askJoobyBenchmark.roles.${roleId}`
}

export function recommendationCell(
  comparison: Comparison,
  roleId: number,
  tierId: number,
): RecommendationCell | undefined {
  return comparison.recommendation.find(
    (cell) => cell.roleId === roleId && cell.memoryTierId === tierId,
  )
}

export function latestPerProfile(runs: BenchmarkInstance[]): string[] {
  const seen = new Set<string>()
  const chosen: string[] = []

  for (const run of [...runs].sort((a, b) =>
    (b.createdDate ?? '').localeCompare(a.createdDate ?? ''),
  )) {
    if (run.kindId !== kinds.benchmark || run.statusId !== status.succeeded) continue
    if (seen.has(run.profileGuid)) continue

    seen.add(run.profileGuid)
    chosen.push(run.guid)
  }

  return chosen.slice(0, maxCompare)
}

export function platformValues(profile: ModelProfile): { key: string; value: string }[] {
  const values = [
    { key: 'AskJoobyApiEndpoint', value: profile.endpoint ?? '' },
    { key: 'AskJoobyModel', value: profile.model ?? '' },
    { key: 'AskJoobyThinkingDialect', value: String(profile.thinkingDialectId) },
    { key: 'AskJoobyEnableThinking', value: profile.enableThinking ? 'True' : 'False' },
  ]

  if (profile.maxOutputTokens !== null)
    values.push({ key: 'AskJoobyMaxOutputTokens', value: String(profile.maxOutputTokens) })

  return values
}

export function emptyProfile(): ModelProfileInput {
  return {
    name: '',
    description: '',
    endpoint: '',
    model: '',
    thirdParty: true,
    thinkingDialectId: 1,
    enableThinking: false,
    planningCallThinking: false,
    thinkingEffort: 1,
    temperature: null,
    maxOutputTokens: null,
    contextWindowTokens: null,
    memoryTierId: 6,
    parameterBillions: null,
    inputPricePerMillion: null,
    outputPricePerMillion: null,
    baseline: false,
    active: true,
  }
}

export function profileInput(profile: ModelProfile): ModelProfileInput {
  const { id: _id, apiKeySet: _set, version: _version, ...rest } = profile

  return rest
}

export function startRequest(
  profileGuid: string,
  kindId: number,
  repeats: number,
  areaIds: number[],
  confirmed: boolean,
  load: { maxConcurrency: number; promptTokens: number } = loadDefaults,
): StartRequest {
  return {
    ...(kindId === kinds.load
      ? { loadMaxConcurrency: load.maxConcurrency, loadPromptTokens: load.promptTokens }
      : {}),
    profileGuid,
    kindId,
    repeats: kindId === kinds.benchmark ? repeats : 1,
    areaIds: kindId === kinds.benchmark ? areaIds : [],
    confirmExternalEgress: confirmed,
  }
}

export type ModelBenchmarkAddress =
  | { kind: 'list' }
  | { kind: 'new' }
  | { kind: 'profile'; guid: string }
  | { kind: 'start'; guid: string; runKind: number }
  | { kind: 'run'; guid: string; run: string }

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export function encodeModelBenchmarkAddress(address: ModelBenchmarkAddress): string {
  if (address.kind === 'new') return 'new'
  if (address.kind === 'profile') return `profile:${address.guid}`
  if (address.kind === 'start') return `profile:${address.guid}/start:${address.runKind}`
  if (address.kind === 'run') return `profile:${address.guid}/run:${address.run}`

  return ''
}

export function decodeModelBenchmarkAddress(text: string | undefined): ModelBenchmarkAddress {
  if (!text) return { kind: 'list' }
  if (text === 'new') return { kind: 'new' }

  const [head, tail] = text.split('/')
  const [kind, value] = (head ?? '').split(':')

  if (kind !== 'profile' || value === undefined || !guid.test(value)) return { kind: 'list' }
  if (tail === undefined) return { kind: 'profile', guid: value }

  const [part, id] = tail.split(':')

  if (part === 'start' && (id === '1' || id === '2'))
    return { kind: 'start', guid: value, runKind: Number(id) }

  return part === 'run' && id !== undefined && guid.test(id)
    ? { kind: 'run', guid: value, run: id }
    : { kind: 'profile', guid: value }
}

export function probeRows(probes: ProbeResult[]): (ProbeResult & { outcomeBadge: number })[] {
  return probes.map((probe) => ({
    ...probe,
    outcomeBadge: probe.outcomeId + (probe.blocking ? 100 : 0),
  }))
}
