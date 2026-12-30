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

import { dict, many, rows } from '../api/wireRuntime'

type Decoder = (value: unknown) => unknown

export const typesHash = '31FD1D156F96FA24'

function d_Jube_App_Endpoints_ExhaustiveSearchInstanceSetActiveRequest(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    active: a[0] ?? null,
  }
}

function d_Jube_App_Endpoints_ExhaustiveSearchInstanceSetMonitoringThresholdRequest(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    monitoringThreshold: a[0] ?? null,
  }
}

function d_Jube_App_Endpoints_Models_MeResponse(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    userName: a[0] ?? null,
    landlord: a[1] ?? null,
    permissions: a[2] ?? null,
    tenantRegistryId: a[3] ?? null,
    canChangePassword: a[4] ?? null,
    askJoobyInference: a[5] ?? null,
    sessionExpiry: a[6] ?? null,
    svirfd: a[7] ?? null,
    processEngine: a[8] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_DistributionStats(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    count: a[0] ?? null,
    mean: a[1] ?? null,
    min: a[2] ?? null,
    p50: a[3] ?? null,
    p75: a[4] ?? null,
    p90: a[5] ?? null,
    p95: a[6] ?? null,
    max: a[7] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_AgedCase(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    ageMinutes: a[1] ?? null,
    lane: a[2] ?? null,
    priority: a[3] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_AgingBucket(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    label: a[0] ?? null,
    fromMinutes: a[1] ?? null,
    toMinutes: a[2] ?? null,
    total: a[3] ?? null,
    byLane: a[4] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_AgingReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    open: a[0] ?? null,
    buckets: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_AgingBucket))(a[1] ?? null),
    oldest: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_AgedCase))(a[2] ?? null),
  }
}

function d_Jube_CaseRisk_Analytics_Models_CalibrationBin(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    from: a[0] ?? null,
    to: a[1] ?? null,
    cases: a[2] ?? null,
    predicted: a[3] ?? null,
    observed: a[4] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_ChecklistSlaItem(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    itemGuid: a[0] ?? null,
    checklistGuid: a[1] ?? null,
    checklistName: a[2] ?? null,
    itemName: a[3] ?? null,
    targetMinutes: a[4] ?? null,
    shown: a[5] ?? null,
    hidden: a[6] ?? null,
    completed: a[7] ?? null,
    completedWithinSla: a[8] ?? null,
    completedLate: a[9] ?? null,
    open: a[10] ?? null,
    breached: a[11] ?? null,
    medianMinutes: a[12] ?? null,
    p90Minutes: a[13] ?? null,
    attainment: a[14] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_ChecklistSlaReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    items: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_ChecklistSlaItem))(a[0] ?? null),
    shown: a[1] ?? null,
    completed: a[2] ?? null,
    completedWithinSla: a[3] ?? null,
    completedLate: a[4] ?? null,
    breached: a[5] ?? null,
    attainment: a[6] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_CycleTimeReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    cases: a[0] ?? null,
    firstView: d_Jube_CaseRisk_Analytics_DistributionStats(a[1] ?? null),
    ownership: d_Jube_CaseRisk_Analytics_DistributionStats(a[2] ?? null),
    resolution: d_Jube_CaseRisk_Analytics_DistributionStats(a[3] ?? null),
    waitingUnviewed: d_Jube_CaseRisk_Analytics_DistributionStats(a[4] ?? null),
    neverViewed: a[5] ?? null,
    neverOwned: a[6] ?? null,
    firstViewHistogram: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_HistogramBucket))(a[7] ?? null),
    resolutionHistogram: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_HistogramBucket))(a[8] ?? null),
  }
}

function d_Jube_CaseRisk_Analytics_Models_FlowDay(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    date: a[0] ?? null,
    opened: a[1] ?? null,
    closed: a[2] ?? null,
    backlog: a[3] ?? null,
    byStatus: a[4] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_GainsPoint(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    worked: a[0] ?? null,
    found: a[1] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_HandoffBucket(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    label: a[0] ?? null,
    cases: a[1] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_HandoffCase(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    handoffs: a[1] ?? null,
    reopens: a[2] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_HandoffReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    distribution: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_HandoffBucket))(a[0] ?? null),
    reopenedCases: a[1] ?? null,
    reopenRate: a[2] ?? null,
    pingPong: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_HandoffCase))(a[3] ?? null),
  }
}

function d_Jube_CaseRisk_Analytics_Models_HistogramBucket(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    label: a[0] ?? null,
    from: a[1] ?? null,
    to: a[2] ?? null,
    count: a[3] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_MyDay(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    date: a[0] ?? null,
    closed: a[1] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_MyDayReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    goal: a[0] ?? null,
    closedToday: a[1] ?? null,
    streak: a[2] ?? null,
    bestDay: a[3] ?? null,
    typicalDay: a[4] ?? null,
    days: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_MyDay))(a[5] ?? null),
  }
}

function d_Jube_CaseRisk_Analytics_Models_PersonWorkload(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    closed: a[0] ?? null,
    resolution: d_Jube_CaseRisk_Analytics_DistributionStats(a[1] ?? null),
    heldNow: a[2] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_QaSampleReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    picked: a[0] ?? null,
    open: a[1] ?? null,
    closed: a[2] ?? null,
    decided: a[3] ?? null,
    confirmed: a[4] ?? null,
    confirmedRate: a[5] ?? null,
    overallConfirmedRate: a[6] ?? null,
    enough: a[7] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_RankingQualityReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    outcomes: a[0] ?? null,
    confirmed: a[1] ?? null,
    baseRate: a[2] ?? null,
    sufficient: a[3] ?? null,
    priorityAuc: a[4] ?? null,
    likelihoodAuc: a[5] ?? null,
    oldestFirstAuc: a[6] ?? null,
    priorityLiftTop10: a[7] ?? null,
    priorityLiftTop20: a[8] ?? null,
    priorityLiftTop30: a[9] ?? null,
    priorityGains: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_GainsPoint))(a[10] ?? null),
    likelihoodGains: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_GainsPoint))(a[11] ?? null),
    oldestFirstGains: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_GainsPoint))(a[12] ?? null),
    calibration: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_CalibrationBin))(a[13] ?? null),
    brierScore: a[14] ?? null,
    expectedCalibrationError: a[15] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_RhythmReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    arrivalsByWeekdayAndHour: a[0] ?? null,
    medianFirstViewMinutesByHour: a[1] ?? null,
    closuresByHour: a[2] ?? null,
    busiestWeekday: a[3] ?? null,
    busiestHour: a[4] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_RuleEffectiveness(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ruleGuid: a[0] ?? null,
    name: a[1] ?? null,
    cases: a[2] ?? null,
    open: a[3] ?? null,
    confirmed: a[4] ?? null,
    notConfirmed: a[5] ?? null,
    noOutcome: a[6] ?? null,
    precision: a[7] ?? null,
    meanHandlingMinutes: a[8] ?? null,
    wastedMinutes: a[9] ?? null,
    shareOfWastedEffort: a[10] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_SlaDimensionSummary(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dimension: a[0] ?? null,
    met: a[1] ?? null,
    breached: a[2] ?? null,
    atRisk: a[3] ?? null,
    onTrack: a[4] ?? null,
    attainment: a[5] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_SlaReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dimensions: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_SlaDimensionSummary))(a[0] ?? null),
    weekly: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_SlaWeek))(a[1] ?? null),
    watch: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_SlaWatch))(a[2] ?? null),
    openBreached: a[3] ?? null,
    openAtRisk: a[4] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_SlaWatch(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    dimension: a[1] ?? null,
    state: a[2] ?? null,
    elapsedFraction: a[3] ?? null,
    dueDate: a[4] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_SlaWeek(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    weekStart: a[0] ?? null,
    dimension: a[1] ?? null,
    met: a[2] ?? null,
    breached: a[3] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_StatusDwell(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowStatusGuid: a[0] ?? null,
    stays: a[1] ?? null,
    currentlyIn: a[2] ?? null,
    completed: d_Jube_CaseRisk_Analytics_DistributionStats(a[3] ?? null),
    current: d_Jube_CaseRisk_Analytics_DistributionStats(a[4] ?? null),
    totalMinutes: a[5] ?? null,
    shareOfTime: a[6] ?? null,
    maxDwellMinutes: a[7] ?? null,
    breaches: a[8] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_TeamWorkload(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    people: a[0] ?? null,
    medianClosedPerPerson: a[1] ?? null,
    medianResolutionMinutes: a[2] ?? null,
  }
}

function d_Jube_CaseRisk_Analytics_Models_WorkloadReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    mine: d_Jube_CaseRisk_Analytics_Models_PersonWorkload(a[0] ?? null),
    team: d_Jube_CaseRisk_Analytics_Models_TeamWorkload(a[1] ?? null),
  }
}

function d_Jube_Data_Query_DynamicResultsSchema_DynamicResultsSchemaDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    schema: a[0] ?? null,
    rows: ((v) => rows(v, null))(a[1] ?? null),
  }
}

function d_Jube_Data_Query_GetAskJoobyStartupStatsQuery_GetAskJoobyStartupStatsQueryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    bites: a[0] ?? null,
    trails: a[1] ?? null,
    saltlicks: a[2] ?? null,
    joobriks: a[3] ?? null,
    yokes: a[4] ?? null,
  }
}

function d_Jube_Dto_ApplicationLogEntry_ApplicationLogEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    level: a[2] ?? null,
    loggerName: a[3] ?? null,
    threadContext: a[4] ?? null,
    message: a[5] ?? null,
    exception: a[6] ?? null,
    createdDate: a[7] ?? null,
    instance: a[8] ?? null,
  }
}

function d_Jube_Dto_ArchiverStagePerformanceCounter_ArchiverStagePerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    entityAnalysisModelName: a[2] ?? null,
    stageId: a[3] ?? null,
    stageName: a[4] ?? null,
    totalMicroseconds: a[5] ?? null,
    minMicroseconds: a[6] ?? null,
    maxMicroseconds: a[7] ?? null,
    invokeCount: a[8] ?? null,
    createdDate: a[9] ?? null,
    instance: a[10] ?? null,
  }
}

function d_Jube_Dto_ArchiverWarning_ArchiverWarningDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    entityAnalysisModelGuid: a[2] ?? null,
    entityAnalysisModelName: a[3] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[4] ?? null,
    stageId: a[5] ?? null,
    stageName: a[6] ?? null,
    durationMicroseconds: a[7] ?? null,
    createdDate: a[8] ?? null,
    instance: a[9] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyApprovalDecisionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    approve: a[0] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyConversationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    title: a[2] ?? null,
    createdUser: a[3] ?? null,
    createdDate: a[4] ?? null,
    updatedUser: a[5] ?? null,
    updatedDate: a[6] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyConversationEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    id: a[1] ?? null,
    role: a[2] ?? null,
    text: a[3] ?? null,
    createdDate: a[4] ?? null,
    inputTokens: a[5] ?? null,
    outputTokens: a[6] ?? null,
    cachedInputTokens: a[7] ?? null,
    durationMs: a[8] ?? null,
    joobrikCount: a[9] ?? null,
    distinctJoobrikCount: a[10] ?? null,
    totalCost: a[11] ?? null,
    iconId: a[12] ?? null,
    detail: a[13] ?? null,
    attachments: ((v) => many(v, d_Jube_Dto_AskJoobyConversation_AskJoobyMessageAttachmentDto))(a[14] ?? null),
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyConversationPageDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_AskJoobyConversation_AskJoobyConversationDto))(a[0] ?? null),
    hasMore: a[1] ?? null,
    nextCursor: a[2] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyFeedbackRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    isPositive: a[0] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyFileDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    askJoobyConversationId: a[1] ?? null,
    name: a[2] ?? null,
    contentType: a[3] ?? null,
    size: a[4] ?? null,
    createdUser: a[5] ?? null,
    createdDate: a[6] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyFileUploadRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    fileName: a[0] ?? null,
    contentType: a[1] ?? null,
    content: a[2] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyGuidanceRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guidance: a[0] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyMessageAttachmentDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    kind: a[2] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyPendingApprovalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    toolName: a[1] ?? null,
    argumentsJson: a[2] ?? null,
    summary: a[3] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobySendMessageRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    text: a[0] ?? null,
    pageContext: a[1] ?? null,
    attachmentFileIds: a[2] ?? null,
    resumeFromRunId: a[3] ?? null,
    approvalId: a[4] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyStartConversationRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    pageContext: a[0] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyStreamItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    text: a[1] ?? null,
    agentLabel: a[2] ?? null,
    detail: a[3] ?? null,
    iconId: a[4] ?? null,
    suggestions: a[5] ?? null,
    options: a[6] ?? null,
    allowFreeText: a[7] ?? null,
    messageId: a[8] ?? null,
    attachments: ((v) => many(v, d_Jube_Dto_AskJoobyConversation_AskJoobyMessageAttachmentDto))(a[9] ?? null),
    inputTokens: a[10] ?? null,
    outputTokens: a[11] ?? null,
    cachedInputTokens: a[12] ?? null,
    durationMs: a[13] ?? null,
    joobrikCount: a[14] ?? null,
    distinctJoobrikCount: a[15] ?? null,
    totalCost: a[16] ?? null,
    approvalId: a[17] ?? null,
    replace: a[18] ?? null,
    resumeFromRunId: a[19] ?? null,
    health: d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthDto(a[20] ?? null),
    exclusive: a[21] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    level: a[0] ?? null,
    effort: a[1] ?? null,
    advice: a[2] ?? null,
    summary: a[3] ?? null,
    reasons: ((v) => many(v, d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthReasonDto))(a[4] ?? null),
    meters: ((v) => many(v, d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthMeterDto))(a[5] ?? null),
    peakLevel: a[6] ?? null,
    peakEffort: a[7] ?? null,
    measures: ((v) => many(v, d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthMeasureDto))(a[8] ?? null),
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthMeasureDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    value: a[1] ?? null,
    heavy: a[2] ?? null,
    grade: a[3] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthMeterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    used: a[1] ?? null,
    limit: a[2] ?? null,
    percent: a[3] ?? null,
  }
}

function d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthReasonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    severity: a[1] ?? null,
    value: a[2] ?? null,
    limit: a[3] ?? null,
    text: a[4] ?? null,
    subject: a[5] ?? null,
  }
}

function d_Jube_Dto_AskJoobyMemory_AskJoobyMemoryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    scope: a[1] ?? null,
    createdUser: a[2] ?? null,
    content: a[3] ?? null,
    score: a[4] ?? null,
  }
}

function d_Jube_Dto_AskJoobyRagChunk_AskJoobyRagChunkDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    hash: a[1] ?? null,
    parentHash: a[2] ?? null,
    category: a[3] ?? null,
    kind: a[4] ?? null,
    sourceFile: a[5] ?? null,
    startLine: a[6] ?? null,
    endLine: a[7] ?? null,
    qualifiedName: a[8] ?? null,
    content: a[9] ?? null,
    score: a[10] ?? null,
  }
}

function d_Jube_Dto_Authentication_AuthenticationMethodsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    negotiate: a[0] ?? null,
    oauth: a[1] ?? null,
    totp: a[2] ?? null,
    passwordPublicKey: a[3] ?? null,
  }
}

function d_Jube_Dto_Authentication_AuthenticationRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    userName: a[0] ?? null,
    password: a[1] ?? null,
    newPassword: a[2] ?? null,
    repeatNewPassword: a[3] ?? null,
    remoteIp: a[4] ?? null,
    localIp: a[5] ?? null,
    userAgent: a[6] ?? null,
    passwordChangeState: a[7] ?? null,
    mfa: a[8] ?? null,
    enrolmentCode: a[9] ?? null,
  }
}

function d_Jube_Dto_Authentication_AuthenticationResponseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    token: a[0] ?? null,
    expiration: a[1] ?? null,
  }
}

function d_Jube_Dto_Authentication_AuthenticationSchemaRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    userName: a[0] ?? null,
  }
}

function d_Jube_Dto_Authentication_ChangePasswordRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    password: a[0] ?? null,
    newPassword: a[1] ?? null,
  }
}

function d_Jube_Dto_Authentication_PasswordSchemeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    wirePasswordHash: a[0] ?? null,
  }
}

function d_Jube_Dto_Authentication_TotpEnrolmentCodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    enrolmentCode: a[0] ?? null,
  }
}

function d_Jube_Dto_Authentication_TotpEnrolmentConfirmRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    userName: a[0] ?? null,
    password: a[1] ?? null,
    mfa: a[2] ?? null,
  }
}

function d_Jube_Dto_Authentication_TotpEnrolmentDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    provisioningUri: a[0] ?? null,
    secret: a[1] ?? null,
  }
}

function d_Jube_Dto_BackgroundJobPerformanceCounter_BackgroundJobPerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    job: a[2] ?? null,
    instance: a[3] ?? null,
    alive: a[4] ?? null,
    workers: a[5] ?? null,
    runs: a[6] ?? null,
    failures: a[7] ?? null,
    skipped: a[8] ?? null,
    items: a[9] ?? null,
    totalMilliseconds: a[10] ?? null,
    maximumMilliseconds: a[11] ?? null,
    runningMilliseconds: a[12] ?? null,
    consecutiveFailures: a[13] ?? null,
    lastStartedDate: a[14] ?? null,
    lastCompletedDate: a[15] ?? null,
    lastFailedDate: a[16] ?? null,
    lastError: a[17] ?? null,
  }
}

function d_Jube_Dto_BackgroundQueuePerformanceCounter_BackgroundQueuePerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    queue: a[2] ?? null,
    instance: a[3] ?? null,
    depth: a[4] ?? null,
    maximumDepth: a[5] ?? null,
    enqueued: a[6] ?? null,
    dequeued: a[7] ?? null,
    dropped: a[8] ?? null,
    oldestMilliseconds: a[9] ?? null,
  }
}

function d_Jube_Dto_CachePayloadLatestRemovalBatch_CachePayloadLatestRemovalBatchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    modelName: a[2] ?? null,
    key: a[3] ?? null,
    referenceDate: a[4] ?? null,
    expiredSortedSetCount: a[5] ?? null,
    firstExpiredSortedSetReferenceDate: a[6] ?? null,
    lastExpiredSortedSetReferenceDate: a[7] ?? null,
    finishedDate: a[8] ?? null,
    durationMilliseconds: a[9] ?? null,
    entityAnalysisModelGuid: a[10] ?? null,
  }
}

function d_Jube_Dto_CachePayloadRemovalBatch_CachePayloadRemovalBatchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    modelName: a[2] ?? null,
    referenceDate: a[3] ?? null,
    expiredSortedSetCount: a[4] ?? null,
    firstExpiredSortedSetReferenceDate: a[5] ?? null,
    lastExpiredSortedSetReferenceDate: a[6] ?? null,
    finishedDate: a[7] ?? null,
    durationMilliseconds: a[8] ?? null,
    entityAnalysisModelGuid: a[9] ?? null,
  }
}

function d_Jube_Dto_CacheTtlCounterEntryRemovalBatch_CacheTtlCounterEntryRemovalBatchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    counterName: a[2] ?? null,
    modelName: a[3] ?? null,
    referenceDate: a[4] ?? null,
    expiredHashSetCount: a[5] ?? null,
    firstExpiredHashSetReferenceDate: a[6] ?? null,
    lastExpiredHashSetReferenceDate: a[7] ?? null,
    finishedDate: a[8] ?? null,
    durationMilliseconds: a[9] ?? null,
    entityAnalysisModelTtlCounterGuid: a[10] ?? null,
  }
}

function d_Jube_Dto_CaptureQueueHealth_CaptureQueueHealthDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    queueId: a[1] ?? null,
    queueName: a[2] ?? null,
    queueDepth: a[3] ?? null,
    droppedCount: a[4] ?? null,
    createdDate: a[5] ?? null,
    instance: a[6] ?? null,
  }
}

function d_Jube_Dto_CaseCreationStagePerformanceCounter_CaseCreationStagePerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    stageId: a[1] ?? null,
    stageName: a[2] ?? null,
    totalMicroseconds: a[3] ?? null,
    minMicroseconds: a[4] ?? null,
    maxMicroseconds: a[5] ?? null,
    invokeCount: a[6] ?? null,
    createdDate: a[7] ?? null,
    instance: a[8] ?? null,
  }
}

function d_Jube_Dto_CaseCreationWarning_CaseCreationWarningDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[2] ?? null,
    caseWorkflowGuid: a[3] ?? null,
    caseKey: a[4] ?? null,
    caseKeyValue: a[5] ?? null,
    stageId: a[6] ?? null,
    stageName: a[7] ?? null,
    destination: a[8] ?? null,
    durationMicroseconds: a[9] ?? null,
    createdDate: a[10] ?? null,
    instance: a[11] ?? null,
  }
}

function d_Jube_Dto_ContainerLogEntry_ContainerLogEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    containerName: a[2] ?? null,
    streamTypeId: a[3] ?? null,
    streamTypeName: a[4] ?? null,
    message: a[5] ?? null,
    createdDate: a[6] ?? null,
    instance: a[7] ?? null,
  }
}

function d_Jube_Dto_DockerContainerMetric_DockerContainerMetricDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    containerId: a[2] ?? null,
    name: a[3] ?? null,
    image: a[4] ?? null,
    state: a[5] ?? null,
    status: a[6] ?? null,
    restartCount: a[7] ?? null,
    oomKilled: a[8] ?? null,
    exitCode: a[9] ?? null,
    startedAt: a[10] ?? null,
    healthStatus: a[11] ?? null,
    cpuUsagePercent: a[12] ?? null,
    onlineCpus: a[13] ?? null,
    memoryUsageBytes: a[14] ?? null,
    memoryLimitBytes: a[15] ?? null,
    memoryPercent: a[16] ?? null,
    networkRxBytes: a[17] ?? null,
    networkTxBytes: a[18] ?? null,
    blockReadBytes: a[19] ?? null,
    blockWriteBytes: a[20] ?? null,
    pidsCurrent: a[21] ?? null,
    pidsLimit: a[22] ?? null,
    createdDate: a[23] ?? null,
    instance: a[24] ?? null,
  }
}

function d_Jube_Dto_DockerEvent_DockerEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    eventType: a[2] ?? null,
    action: a[3] ?? null,
    actorId: a[4] ?? null,
    actorName: a[5] ?? null,
    scope: a[6] ?? null,
    createdDate: a[7] ?? null,
    instance: a[8] ?? null,
  }
}

function d_Jube_Dto_DockerHostMetric_DockerHostMetricDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    containersTotal: a[1] ?? null,
    containersRunning: a[2] ?? null,
    containersPaused: a[3] ?? null,
    containersStopped: a[4] ?? null,
    imagesCount: a[5] ?? null,
    nCpu: a[6] ?? null,
    memTotalBytes: a[7] ?? null,
    dockerVersion: a[8] ?? null,
    apiVersion: a[9] ?? null,
    kernelVersion: a[10] ?? null,
    operatingSystem: a[11] ?? null,
    osType: a[12] ?? null,
    architecture: a[13] ?? null,
    layersSizeBytes: a[14] ?? null,
    imagesSizeBytes: a[15] ?? null,
    reclaimableImagesBytes: a[16] ?? null,
    containersDiskBytes: a[17] ?? null,
    volumesSizeBytes: a[18] ?? null,
    buildCacheSizeBytes: a[19] ?? null,
    createdDate: a[20] ?? null,
    instance: a[21] ?? null,
  }
}

function d_Jube_Dto_DotNetRuntimeMetric_DotNetRuntimeMetricDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    processorCount: a[3] ?? null,
    gen0CollectionCount: a[4] ?? null,
    gen1CollectionCount: a[5] ?? null,
    gen2CollectionCount: a[6] ?? null,
    totalAllocatedBytes: a[7] ?? null,
    heapSizeBytes: a[8] ?? null,
    fragmentedBytes: a[9] ?? null,
    memoryLoadBytes: a[10] ?? null,
    highMemoryLoadThresholdBytes: a[11] ?? null,
    workingSetBytes: a[12] ?? null,
    privateMemoryBytes: a[13] ?? null,
    threadCount: a[14] ?? null,
    threadPoolWorkerThreadsAvailable: a[15] ?? null,
    threadPoolWorkerThreadsMax: a[16] ?? null,
    threadPoolCompletionPortThreadsAvailable: a[17] ?? null,
    threadPoolCompletionPortThreadsMax: a[18] ?? null,
    threadPoolQueueLength: a[19] ?? null,
    cpuTimeMicroseconds: a[20] ?? null,
    runtimeAvailableMemoryBytes: a[21] ?? null,
    runtimeCommittedMemoryBytes: a[22] ?? null,
    containerCpuLimitCores: a[23] ?? null,
    containerCpuUsageMicroseconds: a[24] ?? null,
    containerCpuThrottledPeriods: a[25] ?? null,
    containerCpuThrottledMicroseconds: a[26] ?? null,
    containerMemoryLimitBytes: a[27] ?? null,
    containerMemoryUsageBytes: a[28] ?? null,
    gcPauseTimeMicroseconds: a[29] ?? null,
    lockContentionCount: a[30] ?? null,
    threadPoolWorkerThreadsBusy: a[31] ?? null,
  }
}

function d_Jube_Dto_DynamicSqlPerformanceCounter_DynamicSqlPerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    consumer: a[2] ?? null,
    instance: a[3] ?? null,
    executions: a[4] ?? null,
    failures: a[5] ?? null,
    timeouts: a[6] ?? null,
    cancellations: a[7] ?? null,
    rowLimitHits: a[8] ?? null,
    rows: a[9] ?? null,
    totalMilliseconds: a[10] ?? null,
    maximumMilliseconds: a[11] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisAsynchronousQueueBalance_EntityAnalysisAsynchronousQueueBalanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    instance: a[1] ?? null,
    createdDate: a[2] ?? null,
    asynchronousEntityInvoke: a[3] ?? null,
    caseCreation: a[4] ?? null,
    tagging: a[5] ?? null,
    notification: a[6] ?? null,
    webhook: a[7] ?? null,
    process: a[8] ?? null,
    asynchronousInvoke: a[9] ?? null,
    callback: a[10] ?? null,
    implicitAsyncOverdue: a[11] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisInlineScript_EntityAnalysisInlineScriptDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModel_EntityAnalysisModelApprovalRequirementDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityApprovalKindId: a[0] ?? null,
    requiredApprovals: a[1] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModel_EntityAnalysisModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    entryName: a[1] ?? null,
    entryXPath: a[2] ?? null,
    entryPayloadLocationTypeId: a[3] ?? null,
    referenceDateName: a[4] ?? null,
    referenceDatePayloadLocationTypeId: a[5] ?? null,
    referenceDateXPath: a[6] ?? null,
    enableCache: a[7] ?? null,
    cacheFetchLimit: a[8] ?? null,
    cacheTtlInterval: a[9] ?? null,
    cacheTtlIntervalValue: a[10] ?? null,
    enableSanctionCache: a[11] ?? null,
    maxResponseElevation: a[12] ?? null,
    enableResponseElevationLimit: a[13] ?? null,
    maxResponseElevationInterval: a[14] ?? null,
    maxResponseElevationValue: a[15] ?? null,
    maxResponseElevationThreshold: a[16] ?? null,
    enableActivationWatcher: a[17] ?? null,
    maxActivationWatcherInterval: a[18] ?? null,
    maxActivationWatcherValue: a[19] ?? null,
    maxActivationWatcherThreshold: a[20] ?? null,
    activationWatcherSample: a[21] ?? null,
    enableTtlCounter: a[22] ?? null,
    enableRdbmsArchive: a[23] ?? null,
    enableImplicitAsync: a[26] ?? null,
    implicitAsyncTimeoutMilliseconds: a[27] ?? null,
    enableTrace: a[28] ?? null,
    enableLogs: a[29] ?? null,
    enableLogsInfo: a[30] ?? null,
    enableSampling: a[31] ?? null,
    samplePercentage: a[32] ?? null,
    enableLogsWarnThreshold: a[33] ?? null,
    logsWarnThresholdMilliseconds: a[34] ?? null,
    enableLogsInResponse: a[35] ?? null,
    active: a[36] ?? null,
    guid: a[37] ?? null,
    locked: a[38] ?? null,
    id: a[39] ?? null,
    createdUser: a[40] ?? null,
    createdDate: a[41] ?? null,
    updatedUser: a[42] ?? null,
    updatedDate: a[43] ?? null,
    version: a[44] ?? null,
    deletedUser: a[45] ?? null,
    deletedDate: a[46] ?? null,
    description: a[48] ?? null,
    approvalRequirements: ((v) => many(v, d_Jube_Dto_EntityAnalysisModel_EntityAnalysisModelApprovalRequirementDto))(a[49] ?? null),
  }
}

function d_Jube_Dto_EntityAnalysisModelAbstractionCalculation_EntityAnalysisModelAbstractionCalculationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    functionScript: a[2] ?? null,
    reportTable: a[3] ?? null,
    responsePayload: a[4] ?? null,
    guid: a[5] ?? null,
    active: a[6] ?? null,
    locked: a[7] ?? null,
    id: a[8] ?? null,
    createdUser: a[9] ?? null,
    createdDate: a[10] ?? null,
    updatedUser: a[11] ?? null,
    updatedDate: a[12] ?? null,
    version: a[13] ?? null,
    deletedUser: a[14] ?? null,
    deletedDate: a[15] ?? null,
    description: a[16] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelAbstractionRule_EntityAnalysisModelAbstractionRuleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    ruleScriptTypeId: a[2] ?? null,
    coderRuleScript: a[3] ?? null,
    search: a[4] ?? null,
    searchKey: a[5] ?? null,
    searchValue: a[6] ?? null,
    searchInterval: a[7] ?? null,
    searchFunctionTypeId: a[8] ?? null,
    searchFunctionKey: a[9] ?? null,
    offset: a[10] ?? null,
    offsetTypeId: a[11] ?? null,
    offsetValue: a[12] ?? null,
    reportTable: a[13] ?? null,
    responsePayload: a[14] ?? null,
    inheritedId: a[15] ?? null,
    guid: a[16] ?? null,
    active: a[17] ?? null,
    locked: a[18] ?? null,
    builderRuleScript: a[19] ?? null,
    json: a[20] ?? null,
    id: a[21] ?? null,
    createdUser: a[22] ?? null,
    createdDate: a[23] ?? null,
    updatedUser: a[24] ?? null,
    updatedDate: a[25] ?? null,
    version: a[26] ?? null,
    deletedUser: a[27] ?? null,
    deletedDate: a[28] ?? null,
    iterationOrderId: a[29] ?? null,
    searchFunctionParameters: a[30] ?? null,
    description: a[31] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelActivationRule_EntityAnalysisModelActivationRuleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    priority: a[2] ?? null,
    ruleScriptTypeId: a[3] ?? null,
    coderRuleScript: a[4] ?? null,
    enableOverride: a[5] ?? null,
    enableForce: a[6] ?? null,
    overrideKey: a[7] ?? null,
    enableCaseWorkflow: a[8] ?? null,
    caseWorkflowGuid: a[9] ?? null,
    caseWorkflowStatusGuid: a[10] ?? null,
    caseKey: a[11] ?? null,
    enableBypass: a[12] ?? null,
    bypassSuspendSample: a[13] ?? null,
    bypassSuspendInterval: a[14] ?? null,
    bypassSuspendValue: a[15] ?? null,
    enableResponseElevation: a[16] ?? null,
    responseElevation: a[17] ?? null,
    responseElevationContent: a[18] ?? null,
    responseElevationRedirect: a[19] ?? null,
    sendToActivationWatcher: a[20] ?? null,
    responseElevationKey: a[21] ?? null,
    responseElevationForeColor: a[22] ?? null,
    responseElevationBackColor: a[23] ?? null,
    enableTtlCounter: a[24] ?? null,
    entityAnalysisModelGuidTtlCounter: a[25] ?? null,
    entityAnalysisModelTtlCounterGuid: a[26] ?? null,
    activationSample: a[27] ?? null,
    visible: a[28] ?? null,
    enableReprocessing: a[29] ?? null,
    reportTable: a[30] ?? null,
    responsePayload: a[31] ?? null,
    evaluationCounter: a[32] ?? null,
    activationCounter: a[33] ?? null,
    activationCounterDate: a[34] ?? null,
    guid: a[35] ?? null,
    active: a[36] ?? null,
    locked: a[37] ?? null,
    builderRuleScript: a[38] ?? null,
    json: a[39] ?? null,
    id: a[40] ?? null,
    createdUser: a[41] ?? null,
    createdDate: a[42] ?? null,
    updatedUser: a[43] ?? null,
    updatedDate: a[44] ?? null,
    version: a[45] ?? null,
    deletedUser: a[46] ?? null,
    deletedDate: a[47] ?? null,
    shadow: a[48] ?? null,
    description: a[49] ?? null,
    enableProcess: a[50] ?? null,
    processDefinitionKey: a[51] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelActivationRule_ShadowVariantRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    baseRuleId: a[0] ?? null,
    ruleText: a[1] ?? null,
    placeholder: a[2] ?? null,
    value: a[3] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelActivationRule_ShadowVariantResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelActivationRuleOverride_EntityAnalysisModelActivationRuleOverrideDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    overrideKey: a[1] ?? null,
    overrideKeyValue: a[2] ?? null,
    entityAnalysisModelActivationRuleName: a[3] ?? null,
    active: a[4] ?? null,
    deleteExpiryDate: a[5] ?? null,
    overrideKind: a[6] ?? null,
    id: a[7] ?? null,
    createdDate: a[8] ?? null,
    updatedUser: a[9] ?? null,
    updatedDate: a[10] ?? null,
    createdUser: a[11] ?? null,
    version: a[12] ?? null,
    deletedUser: a[13] ?? null,
    deletedDate: a[14] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelAsynchronousQueueBalance_EntityAnalysisModelAsynchronousQueueBalanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    instance: a[1] ?? null,
    createdDate: a[2] ?? null,
    archive: a[3] ?? null,
    activationWatcher: a[4] ?? null,
    entityAnalysisModelGuid: a[5] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelDictionary_EntityAnalysisModelDictionaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    name: a[1] ?? null,
    dataName: a[2] ?? null,
    responsePayload: a[3] ?? null,
    guid: a[4] ?? null,
    active: a[5] ?? null,
    locked: a[6] ?? null,
    id: a[7] ?? null,
    createdDate: a[8] ?? null,
    updatedUser: a[9] ?? null,
    updatedDate: a[10] ?? null,
    createdUser: a[11] ?? null,
    version: a[12] ?? null,
    deletedUser: a[13] ?? null,
    deletedDate: a[14] ?? null,
    description: a[15] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictionaryKvpCsvUploadResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    fileName: a[1] ?? null,
    records: a[2] ?? null,
    errors: a[3] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictionaryKvpDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelDictionaryId: a[0] ?? null,
    kvpKey: a[1] ?? null,
    kvpValue: a[2] ?? null,
    deleteExpiryDate: a[3] ?? null,
    guid: a[4] ?? null,
    id: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
    updatedUser: a[8] ?? null,
    updatedDate: a[9] ?? null,
    version: a[10] ?? null,
    deletedUser: a[11] ?? null,
    deletedDate: a[12] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelGatewayRule_EntityAnalysisModelGatewayRuleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    priority: a[3] ?? null,
    ruleScriptTypeId: a[4] ?? null,
    coderRuleScript: a[5] ?? null,
    maxResponseElevation: a[6] ?? null,
    gatewaySample: a[7] ?? null,
    activationCounter: a[9] ?? null,
    activationCounterDate: a[10] ?? null,
    evaluationCounter: a[11] ?? null,
    guid: a[12] ?? null,
    active: a[13] ?? null,
    locked: a[14] ?? null,
    builderRuleScript: a[15] ?? null,
    json: a[16] ?? null,
    id: a[17] ?? null,
    createdUser: a[18] ?? null,
    createdDate: a[19] ?? null,
    updatedUser: a[20] ?? null,
    updatedDate: a[21] ?? null,
    version: a[22] ?? null,
    deletedUser: a[23] ?? null,
    deletedDate: a[24] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelHttpAdaptation_EntityAnalysisModelHttpAdaptationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    httpEndpoint: a[2] ?? null,
    priority: a[3] ?? null,
    reportTable: a[4] ?? null,
    responsePayload: a[5] ?? null,
    inheritedId: a[6] ?? null,
    guid: a[7] ?? null,
    active: a[8] ?? null,
    locked: a[9] ?? null,
    id: a[10] ?? null,
    createdUser: a[11] ?? null,
    createdDate: a[12] ?? null,
    updatedUser: a[13] ?? null,
    updatedDate: a[14] ?? null,
    version: a[15] ?? null,
    deletedUser: a[16] ?? null,
    deletedDate: a[17] ?? null,
    description: a[18] ?? null,
    monitoringThreshold: a[19] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelInlineFunction_EntityAnalysisModelInlineFunctionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    returnDataTypeId: a[2] ?? null,
    functionScript: a[3] ?? null,
    encryptionId: a[4] ?? null,
    reportTable: a[5] ?? null,
    responsePayload: a[6] ?? null,
    guid: a[7] ?? null,
    active: a[8] ?? null,
    locked: a[9] ?? null,
    id: a[10] ?? null,
    createdUser: a[11] ?? null,
    createdDate: a[12] ?? null,
    updatedUser: a[13] ?? null,
    updatedDate: a[14] ?? null,
    version: a[15] ?? null,
    deletedUser: a[16] ?? null,
    deletedDate: a[17] ?? null,
    description: a[18] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelInlineScript_EntityAnalysisModelInlineScriptDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    entityAnalysisInlineScriptId: a[2] ?? null,
    guid: a[3] ?? null,
    active: a[4] ?? null,
    locked: a[5] ?? null,
    id: a[6] ?? null,
    createdUser: a[7] ?? null,
    createdDate: a[8] ?? null,
    updatedUser: a[9] ?? null,
    updatedDate: a[10] ?? null,
    version: a[11] ?? null,
    deletedUser: a[12] ?? null,
    deletedDate: a[13] ?? null,
    description: a[14] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelList_EntityAnalysisModelListDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    name: a[1] ?? null,
    guid: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    id: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
    updatedUser: a[8] ?? null,
    updatedDate: a[9] ?? null,
    version: a[10] ?? null,
    deletedUser: a[11] ?? null,
    deletedDate: a[12] ?? null,
    description: a[13] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelListValue_EntityAnalysisModelListValueCsvUploadResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    fileName: a[1] ?? null,
    entityAnalysisModelListId: a[2] ?? null,
    records: a[3] ?? null,
    errors: a[4] ?? null,
    length: a[5] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelListValue_EntityAnalysisModelListValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelListId: a[0] ?? null,
    listValue: a[1] ?? null,
    deleteExpiryDate: a[2] ?? null,
    guid: a[3] ?? null,
    id: a[4] ?? null,
    createdUser: a[5] ?? null,
    createdDate: a[6] ?? null,
    updatedUser: a[7] ?? null,
    updatedDate: a[8] ?? null,
    version: a[9] ?? null,
    deletedUser: a[10] ?? null,
    deletedDate: a[11] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelOverride_EntityAnalysisModelOverrideDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    overrideKey: a[1] ?? null,
    overrideKeyValue: a[2] ?? null,
    active: a[3] ?? null,
    deleteExpiryDate: a[4] ?? null,
    overrideKind: a[5] ?? null,
    id: a[6] ?? null,
    createdDate: a[7] ?? null,
    updatedUser: a[8] ?? null,
    updatedDate: a[9] ?? null,
    createdUser: a[10] ?? null,
    version: a[11] ?? null,
    deletedUser: a[12] ?? null,
    deletedDate: a[13] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelProcessingCounter_EntityAnalysisModelProcessingCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    id: a[1] ?? null,
    createdDate: a[2] ?? null,
    instance: a[3] ?? null,
    modelInvoke: a[4] ?? null,
    gatewayMatch: a[5] ?? null,
    responseElevation: a[6] ?? null,
    responseElevationSum: a[7] ?? null,
    activationWatcher: a[8] ?? null,
    responseElevationLimit: a[9] ?? null,
    modelTotalResponseTime: a[10] ?? null,
    minResponseTimeMicroseconds: a[11] ?? null,
    maxResponseTimeMicroseconds: a[12] ?? null,
    entityAnalysisModelGuid: a[13] ?? null,
    responseElevationValueGatewayLimit: a[14] ?? null,
    responseElevationValueLimit: a[15] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelReprocessingRule_EntityAnalysisModelReprocessingRuleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    priority: a[2] ?? null,
    ruleScriptTypeId: a[3] ?? null,
    builderRuleScript: a[4] ?? null,
    json: a[5] ?? null,
    coderRuleScript: a[6] ?? null,
    active: a[7] ?? null,
    locked: a[8] ?? null,
    reprocessingSample: a[9] ?? null,
    reprocessingValue: a[10] ?? null,
    reprocessingInterval: a[11] ?? null,
    id: a[12] ?? null,
    createdUser: a[13] ?? null,
    createdDate: a[14] ?? null,
    updatedUser: a[15] ?? null,
    updatedDate: a[16] ?? null,
    version: a[17] ?? null,
    deletedUser: a[18] ?? null,
    deletedDate: a[19] ?? null,
    description: a[20] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelReprocessingRuleInstance_EntityAnalysisModelReprocessingRuleInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelReprocessingRuleId: a[0] ?? null,
    statusId: a[1] ?? null,
    startedDate: a[2] ?? null,
    availableCount: a[3] ?? null,
    sampledCount: a[4] ?? null,
    matchedCount: a[5] ?? null,
    processedCount: a[6] ?? null,
    completedDate: a[7] ?? null,
    errorCount: a[8] ?? null,
    referenceDate: a[9] ?? null,
    id: a[10] ?? null,
    createdUser: a[11] ?? null,
    createdDate: a[12] ?? null,
    updatedUser: a[13] ?? null,
    updatedDate: a[14] ?? null,
    version: a[15] ?? null,
    deletedUser: a[16] ?? null,
    deletedDate: a[17] ?? null,
    windowFromDate: a[18] ?? null,
    windowToDate: a[19] ?? null,
    snapshotDate: a[20] ?? null,
    ruleScriptTypeId: a[21] ?? null,
    ruleScript: a[22] ?? null,
    reprocessingSample: a[23] ?? null,
    rewrittenCount: a[24] ?? null,
    unchangedCount: a[25] ?? null,
    noGatewayMatchCount: a[26] ?? null,
    partialHistoryCount: a[27] ?? null,
    failureCategoryId: a[28] ?? null,
    failureReason: a[29] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelRequestXPath_EntityAnalysisModelRequestXPathDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    dataTypeId: a[2] ?? null,
    xPath: a[3] ?? null,
    defaultValue: a[4] ?? null,
    encryptionId: a[5] ?? null,
    enableOverride: a[6] ?? null,
    cache: a[7] ?? null,
    reportTable: a[8] ?? null,
    responsePayload: a[9] ?? null,
    searchKey: a[10] ?? null,
    searchKeyTtlInterval: a[11] ?? null,
    searchKeyTtlIntervalValue: a[12] ?? null,
    searchKeyFetchLimit: a[13] ?? null,
    searchKeyCache: a[14] ?? null,
    searchKeyCacheInterval: a[15] ?? null,
    searchKeyCacheValue: a[16] ?? null,
    searchKeyCacheSample: a[17] ?? null,
    searchKeyCacheFetchLimit: a[18] ?? null,
    searchKeyCacheTtlInterval: a[19] ?? null,
    searchKeyCacheTtlValue: a[20] ?? null,
    encryptOffDeploymentRegion: a[21] ?? null,
    xPathExpression: a[22] ?? null,
    hashEntityKeyComposite: a[23] ?? null,
    hashEntryKeyComposite: a[24] ?? null,
    active: a[25] ?? null,
    locked: a[26] ?? null,
    id: a[27] ?? null,
    createdUser: a[28] ?? null,
    createdDate: a[29] ?? null,
    updatedUser: a[30] ?? null,
    updatedDate: a[31] ?? null,
    version: a[32] ?? null,
    deletedUser: a[33] ?? null,
    deletedDate: a[34] ?? null,
    description: a[35] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelResponseElevationRange_EntityAnalysisModelResponseElevationRangeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    guid: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    minimum: a[5] ?? null,
    maximum: a[6] ?? null,
    decline: a[7] ?? null,
    hold: a[8] ?? null,
    content: a[9] ?? null,
    redirect: a[10] ?? null,
    foreColor: a[11] ?? null,
    backColor: a[12] ?? null,
    enableHttpEndpoint: a[13] ?? null,
    httpEndpoint: a[14] ?? null,
    httpEndpointTypeId: a[15] ?? null,
    httpEndpointHeaderName: a[16] ?? null,
    httpEndpointCredentialVariable: a[17] ?? null,
    enableNotification: a[18] ?? null,
    notificationTypeId: a[19] ?? null,
    notificationDestination: a[20] ?? null,
    notificationSubject: a[21] ?? null,
    notificationBody: a[22] ?? null,
    label: a[23] ?? null,
    id: a[24] ?? null,
    createdUser: a[25] ?? null,
    createdDate: a[26] ?? null,
    updatedUser: a[27] ?? null,
    updatedDate: a[28] ?? null,
    version: a[29] ?? null,
    deletedUser: a[30] ?? null,
    deletedDate: a[31] ?? null,
    description: a[32] ?? null,
    holdPeriodInterval: a[33] ?? null,
    holdPeriodValue: a[34] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelResponseTimePipelineCounter_EntityAnalysisModelResponseTimePipelineCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    entityAnalysisModelName: a[2] ?? null,
    stageId: a[3] ?? null,
    stageName: a[4] ?? null,
    sequenceNumber: a[5] ?? null,
    totalMicroseconds: a[6] ?? null,
    minMicroseconds: a[7] ?? null,
    maxMicroseconds: a[8] ?? null,
    totalAllocatedBytes: a[9] ?? null,
    minAllocatedBytes: a[10] ?? null,
    maxAllocatedBytes: a[11] ?? null,
    invokeCount: a[12] ?? null,
    createdDate: a[13] ?? null,
    instance: a[14] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelSanction_EntityAnalysisModelSanctionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    multipartStringDataName: a[2] ?? null,
    distance: a[3] ?? null,
    aggregationTypeId: a[4] ?? null,
    maxDistanceRatio: a[5] ?? null,
    maxCoverageRatio: a[6] ?? null,
    cacheInterval: a[7] ?? null,
    cacheValue: a[8] ?? null,
    reportTable: a[9] ?? null,
    responsePayload: a[10] ?? null,
    guid: a[11] ?? null,
    active: a[12] ?? null,
    locked: a[13] ?? null,
    id: a[14] ?? null,
    createdUser: a[15] ?? null,
    createdDate: a[16] ?? null,
    updatedUser: a[17] ?? null,
    updatedDate: a[18] ?? null,
    version: a[19] ?? null,
    deletedUser: a[20] ?? null,
    deletedDate: a[21] ?? null,
    matchAlgorithmId: a[22] ?? null,
    minimumSimilarity: a[23] ?? null,
    transliterate: a[24] ?? null,
    description: a[25] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelStagePerformanceCounter_EntityAnalysisModelStagePerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    entityAnalysisModelName: a[2] ?? null,
    stageId: a[3] ?? null,
    stageName: a[4] ?? null,
    totalMicroseconds: a[5] ?? null,
    minMicroseconds: a[6] ?? null,
    maxMicroseconds: a[7] ?? null,
    invokeCount: a[8] ?? null,
    createdDate: a[9] ?? null,
    instance: a[10] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelTag_EntityAnalysisModelTagDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    guid: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    id: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
    updatedUser: a[8] ?? null,
    updatedDate: a[9] ?? null,
    version: a[10] ?? null,
    deletedUser: a[11] ?? null,
    deletedDate: a[12] ?? null,
    description: a[13] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelTaskPerformanceCounter_EntityAnalysisModelTaskPerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    entityAnalysisModelName: a[2] ?? null,
    directionId: a[3] ?? null,
    directionName: a[4] ?? null,
    taskTypeId: a[5] ?? null,
    taskName: a[6] ?? null,
    totalMicroseconds: a[7] ?? null,
    minMicroseconds: a[8] ?? null,
    maxMicroseconds: a[9] ?? null,
    totalAllocatedBytes: a[10] ?? null,
    minAllocatedBytes: a[11] ?? null,
    maxAllocatedBytes: a[12] ?? null,
    invokeCount: a[13] ?? null,
    createdDate: a[14] ?? null,
    instance: a[15] ?? null,
  }
}

function d_Jube_Dto_EntityAnalysisModelTtlCounter_EntityAnalysisModelTtlCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    ttlCounterDataName: a[2] ?? null,
    enableLiveForever: a[3] ?? null,
    ttlCounterInterval: a[4] ?? null,
    ttlCounterValue: a[5] ?? null,
    resolutionInterval: a[6] ?? null,
    enableSum: a[7] ?? null,
    ttlCounterDataValue: a[8] ?? null,
    responsePayload: a[9] ?? null,
    reportTable: a[10] ?? null,
    onlineAggregation: a[11] ?? null,
    active: a[12] ?? null,
    guid: a[13] ?? null,
    locked: a[14] ?? null,
    id: a[15] ?? null,
    createdUser: a[16] ?? null,
    createdDate: a[17] ?? null,
    updatedUser: a[18] ?? null,
    updatedDate: a[19] ?? null,
    version: a[20] ?? null,
    deletedUser: a[21] ?? null,
    deletedDate: a[22] ?? null,
    description: a[23] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalActionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    note: a[0] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalBulkDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    entityId: a[1] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalBulkResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    approved: a[0] ?? null,
    refusals: a[1] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalChangeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    before: a[1] ?? null,
    after: a[2] ?? null,
    status: a[3] ?? null,
    lines: ((v) => many(v, d_Jube_Dto_EntityApproval_EntityApprovalChangeLineDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalChangeLineDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    text: a[1] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalChangesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    outcome: a[0] ?? null,
    against: a[1] ?? null,
    changes: ((v) => many(v, d_Jube_Dto_EntityApproval_EntityApprovalChangeDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    entityId: a[1] ?? null,
    version: a[2] ?? null,
    note: a[3] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    kind: a[1] ?? null,
    entityId: a[2] ?? null,
    entityVersion: a[3] ?? null,
    state: a[4] ?? null,
    note: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
    returnedDate: a[8] ?? null,
    returnedUser: a[9] ?? null,
    returnedNote: a[10] ?? null,
    returnKindId: a[11] ?? null,
    carriedForwardFromVersion: a[12] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalOverrideScopeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    overrideKey: a[0] ?? null,
    overrideKeyValue: a[1] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalProcessStartedDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instanceId: a[0] ?? null,
    alreadyStarted: a[1] ?? null,
    definitionKey: a[2] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_EntityApprovalStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    entityId: a[1] ?? null,
    name: a[2] ?? null,
    currentVersion: a[3] ?? null,
    effectiveVersion: a[4] ?? null,
    deleted: a[5] ?? null,
    pending: a[6] ?? null,
    rejected: a[7] ?? null,
    makerUser: a[8] ?? null,
    approvalsRecorded: a[9] ?? null,
    approvalsRequired: a[10] ?? null,
    canApprove: a[11] ?? null,
    note: a[12] ?? null,
    returnedNote: a[13] ?? null,
  }
}

function d_Jube_Dto_EntityApproval_PendingApprovalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    entityId: a[1] ?? null,
    name: a[2] ?? null,
    version: a[3] ?? null,
    deleted: a[4] ?? null,
    makerUser: a[5] ?? null,
    modelId: a[6] ?? null,
    parentId: a[7] ?? null,
    scopeKey: a[8] ?? null,
    scopeValue: a[9] ?? null,
  }
}

function d_Jube_Dto_EtcdClusterEvent_EtcdClusterEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    endpoint: a[2] ?? null,
    memberId: a[3] ?? null,
    name: a[4] ?? null,
    eventTypeId: a[5] ?? null,
    eventTypeName: a[6] ?? null,
    previousValue: a[7] ?? null,
    newValue: a[8] ?? null,
    createdDate: a[9] ?? null,
    instance: a[10] ?? null,
  }
}

function d_Jube_Dto_EtcdMemberStatus_EtcdMemberStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    endpoint: a[2] ?? null,
    memberId: a[3] ?? null,
    name: a[4] ?? null,
    peerUrls: a[5] ?? null,
    clientUrls: a[6] ?? null,
    isLearner: a[7] ?? null,
    version: a[8] ?? null,
    clusterVersion: a[9] ?? null,
    healthOk: a[10] ?? null,
    healthReason: a[11] ?? null,
    leaderId: a[12] ?? null,
    isLeader: a[13] ?? null,
    hasLeader: a[14] ?? null,
    leaderChangesTotal: a[15] ?? null,
    dbSizeBytes: a[16] ?? null,
    dbSizeInUseBytes: a[17] ?? null,
    raftIndex: a[18] ?? null,
    raftTerm: a[19] ?? null,
    raftAppliedIndex: a[20] ?? null,
    proposalsCommittedTotal: a[21] ?? null,
    proposalsAppliedTotal: a[22] ?? null,
    proposalsPendingCount: a[23] ?? null,
    proposalsFailedTotal: a[24] ?? null,
    walFsyncAvgMicroseconds: a[25] ?? null,
    backendCommitAvgMicroseconds: a[26] ?? null,
    slowApplyTotal: a[27] ?? null,
    slowReadIndexesTotal: a[28] ?? null,
    alarmCount: a[29] ?? null,
    alarms: a[30] ?? null,
    createdDate: a[31] ?? null,
    instance: a[32] ?? null,
  }
}

function d_Jube_Dto_ExhaustiveInstanceDataset_DatasetDistinctValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    count: a[1] ?? null,
  }
}

function d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    index: a[0] ?? null,
    header: a[1] ?? null,
    kind: a[2] ?? null,
    numericCount: a[3] ?? null,
    textCount: a[4] ?? null,
    missingCount: a[5] ?? null,
    min: a[6] ?? null,
    max: a[7] ?? null,
    mean: a[8] ?? null,
    zeroCount: a[9] ?? null,
    oneCount: a[10] ?? null,
    isBinary: a[11] ?? null,
    isConstant: a[12] ?? null,
    formulaLikeCount: a[13] ?? null,
    include: a[14] ?? null,
    name: a[15] ?? null,
    processingTypeId: a[16] ?? null,
    isCategorical: a[17] ?? null,
    distinctValues: ((v) => many(v, d_Jube_Dto_ExhaustiveInstanceDataset_DatasetDistinctValueDto))(a[18] ?? null),
  }
}

function d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
    kind: a[3] ?? null,
    fileName: a[4] ?? null,
    sourceLabel: a[5] ?? null,
    contentHash: a[6] ?? null,
    rowCount: a[7] ?? null,
    sizeBytes: a[8] ?? null,
    columnCount: a[9] ?? null,
    statusId: a[10] ?? null,
    delimiter: a[11] ?? null,
    columns: ((v) => many(v, d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetColumnDto))(a[12] ?? null),
    warnings: a[13] ?? null,
    createdUser: a[14] ?? null,
    createdDate: a[15] ?? null,
    version: a[16] ?? null,
  }
}

function d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetMappingColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    index: a[0] ?? null,
    include: a[1] ?? null,
    name: a[2] ?? null,
    processingTypeId: a[3] ?? null,
  }
}

function d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetMappingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    columns: ((v) => many(v, d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetMappingColumnDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetUploadDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    kind: a[1] ?? null,
    name: a[2] ?? null,
    source: a[3] ?? null,
    sizeBytes: a[4] ?? null,
    statusId: a[5] ?? null,
    datasetId: a[6] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetUploadErrorDto))(a[7] ?? null),
    warnings: a[8] ?? null,
    errorMessage: a[9] ?? null,
    createdDate: a[10] ?? null,
    startDate: a[11] ?? null,
    endDate: a[12] ?? null,
  }
}

function d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetUploadErrorDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    message: a[1] ?? null,
    row: a[2] ?? null,
    column: a[3] ?? null,
    line: a[4] ?? null,
  }
}

function d_Jube_Dto_ExhaustiveSearchInstance_ExhaustiveSearchInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    dataSourceId: a[2] ?? null,
    exhaustiveInstanceCsvId: a[3] ?? null,
    exhaustiveInstanceJsonId: a[4] ?? null,
    baseRate: a[5] ?? null,
    bootstrap: a[6] ?? null,
    bootstrapTo: a[7] ?? null,
    bootstrapWeightFactor: a[8] ?? null,
    challengerModelBaseProbability: a[9] ?? null,
    calibrationMethod: a[10] ?? null,
    anomaly: a[11] ?? null,
    anomalyProbability: a[12] ?? null,
    anomalyAlgorithmId: a[13] ?? null,
    anomalyParametersJson: a[14] ?? null,
    anomalySummary: a[15] ?? null,
    anomalyReportJson: a[16] ?? null,
    filter: a[17] ?? null,
    filterJson: a[18] ?? null,
    filterSql: a[19] ?? null,
    filterTokens: a[20] ?? null,
    categoricalOptionsJson: a[21] ?? null,
    reportTable: a[22] ?? null,
    responsePayload: a[23] ?? null,
    statusId: a[24] ?? null,
    models: a[25] ?? null,
    modelsSinceBest: a[26] ?? null,
    score: a[27] ?? null,
    topologyComplexity: a[28] ?? null,
    completedDate: a[29] ?? null,
    active: a[30] ?? null,
    guid: a[31] ?? null,
    locked: a[32] ?? null,
    id: a[33] ?? null,
    createdUser: a[34] ?? null,
    createdDate: a[35] ?? null,
    updatedUser: a[36] ?? null,
    updatedDate: a[37] ?? null,
    version: a[38] ?? null,
    deletedUser: a[39] ?? null,
    deletedDate: a[40] ?? null,
    description: a[41] ?? null,
    monitoringThreshold: a[42] ?? null,
  }
}

function d_Jube_Dto_Filter_FilterCountGroupDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    count: a[1] ?? null,
  }
}

function d_Jube_Dto_Filter_FilterCountResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    count: a[1] ?? null,
    groups: ((v) => many(v, d_Jube_Dto_Filter_FilterCountGroupDto))(a[2] ?? null),
    groupsTruncated: a[3] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Filter_FilterFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    dataType: a[1] ?? null,
    operators: a[2] ?? null,
    description: a[3] ?? null,
  }
}

function d_Jube_Dto_HaProxyReachabilityProbe_HaProxyReachabilityProbeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    target: a[2] ?? null,
    haProxyAddress: a[3] ?? null,
    success: a[4] ?? null,
    connectMicroseconds: a[5] ?? null,
    httpStatusCode: a[6] ?? null,
    errorMessage: a[7] ?? null,
    createdDate: a[8] ?? null,
    instance: a[9] ?? null,
  }
}

function d_Jube_Dto_HaProxyServerStatus_HaProxyServerStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    pxName: a[2] ?? null,
    svName: a[3] ?? null,
    status: a[4] ?? null,
    addr: a[5] ?? null,
    checkStatus: a[6] ?? null,
    checkCode: a[7] ?? null,
    chkFail: a[8] ?? null,
    chkDown: a[9] ?? null,
    lastChg: a[10] ?? null,
    scur: a[11] ?? null,
    qcur: a[12] ?? null,
    weight: a[13] ?? null,
    act: a[14] ?? null,
    bck: a[15] ?? null,
    hrsp2Xx: a[16] ?? null,
    hrsp5Xx: a[17] ?? null,
    mode: a[18] ?? null,
    createdDate: a[19] ?? null,
    instance: a[20] ?? null,
  }
}

function d_Jube_Dto_HashCacheAssemblyInstanceJournal_HashCacheAssemblyInstanceJournalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    count: a[3] ?? null,
    bytes: a[4] ?? null,
  }
}

function d_Jube_Dto_Hold_ResponseHold(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    stateId: a[0] ?? null,
    rangeId: a[1] ?? null,
    rangeName: a[2] ?? null,
    rangeMinimum: a[3] ?? null,
    rangeMaximum: a[4] ?? null,
    elevation: a[5] ?? null,
    stampedDate: a[6] ?? null,
    decision: d_Jube_Dto_Hold_ResponseHoldDecision(a[7] ?? null),
    legs: ((v) => many(v, d_Jube_Dto_Hold_ResponseHoldLeg))(a[8] ?? null),
    dueDate: a[9] ?? null,
  }
}

function d_Jube_Dto_Hold_ResponseHoldDecision(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    actor: a[0] ?? null,
    date: a[1] ?? null,
    reason: a[2] ?? null,
    releaseHookId: a[3] ?? null,
    releaseHookName: a[4] ?? null,
    httpStatus: a[5] ?? null,
    originId: a[6] ?? null,
    requestId: a[7] ?? null,
    approvers: a[8] ?? null,
    caseId: a[9] ?? null,
  }
}

function d_Jube_Dto_Hold_ResponseHoldLeg(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    outcomeId: a[1] ?? null,
    date: a[2] ?? null,
    destination: a[3] ?? null,
    httpStatus: a[4] ?? null,
    detail: a[5] ?? null,
  }
}

function d_Jube_Dto_HttpProcessingCounter_HttpProcessingCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: a[0] ?? null,
    createdDate: a[1] ?? null,
    model: a[2] ?? null,
    asynchronousModel: a[3] ?? null,
    tag: a[4] ?? null,
    error: a[5] ?? null,
    sanction: a[6] ?? null,
    exhaustive: a[7] ?? null,
    all: a[8] ?? null,
  }
}

function d_Jube_Dto_Invoke_AdvancedAnalyticsRecallContributionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    weight: a[1] ?? null,
    significance: a[2] ?? null,
    source: a[3] ?? null,
  }
}

function d_Jube_Dto_Invoke_AdvancedAnalyticsRecallDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    score: a[0] ?? null,
    baseValue: a[1] ?? null,
    contribution: ((v) => many(v, d_Jube_Dto_Invoke_AdvancedAnalyticsRecallContributionDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Invoke_ExhaustiveBatchRecallResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rowCount: a[0] ?? null,
    scoredCount: a[1] ?? null,
    mappedVariables: a[2] ?? null,
    unmappedVariables: a[3] ?? null,
    warnings: a[4] ?? null,
    rows: ((v) => many(v, d_Jube_Dto_Invoke_ExhaustiveBatchRecallRowDto))(a[5] ?? null),
  }
}

function d_Jube_Dto_Invoke_ExhaustiveBatchRecallRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rowNumber: a[0] ?? null,
    score: a[1] ?? null,
    baseValue: a[2] ?? null,
    relevance: ((v) => many(v, d_Jube_Dto_Invoke_ExhaustiveRecallVariableRelevanceDto))(a[3] ?? null),
    error: a[4] ?? null,
  }
}

function d_Jube_Dto_Invoke_ExhaustiveRecallDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    score: a[0] ?? null,
    baseValue: a[1] ?? null,
    relevance: ((v) => many(v, d_Jube_Dto_Invoke_ExhaustiveRecallVariableRelevanceDto))(a[2] ?? null),
    nodeRelevance: a[3] ?? null,
  }
}

function d_Jube_Dto_Invoke_ExhaustiveRecallVariableRelevanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    connectionWeight: a[1] ?? null,
    lrpRelevance: a[2] ?? null,
  }
}

function d_Jube_Dto_Invoke_SanctionAggregationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sum: a[0] ?? null,
    average: a[1] ?? null,
    count: a[2] ?? null,
    max: a[3] ?? null,
    min: a[4] ?? null,
    first: a[5] ?? null,
    last: a[6] ?? null,
    confidence: a[7] ?? null,
  }
}

function d_Jube_Dto_Invoke_SanctionAggregationsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    total: d_Jube_Dto_Invoke_SanctionAggregationDto(a[0] ?? null),
    bySource: ((v) => many(v, d_Jube_Dto_Invoke_SanctionSourceAggregationDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Invoke_SanctionEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    sanctionEntrySourceId: a[1] ?? null,
    source: a[2] ?? null,
    reference: a[3] ?? null,
    id: a[4] ?? null,
    distance: a[5] ?? null,
  }
}

function d_Jube_Dto_Invoke_SanctionSearchRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    multiPartString: a[0] ?? null,
    distance: a[1] ?? null,
    maxDistanceRatio: a[2] ?? null,
    maxCoverageRatio: a[3] ?? null,
    matchAlgorithmId: a[4] ?? null,
    minimumSimilarity: a[5] ?? null,
    transliterate: a[6] ?? null,
  }
}

function d_Jube_Dto_Invoke_SanctionSearchResponseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    aggregations: d_Jube_Dto_Invoke_SanctionAggregationsDto(a[0] ?? null),
    entries: ((v) => many(v, d_Jube_Dto_Invoke_SanctionEntryDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Invoke_SanctionSourceAggregationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sum: a[0] ?? null,
    average: a[1] ?? null,
    count: a[2] ?? null,
    max: a[3] ?? null,
    min: a[4] ?? null,
    first: a[5] ?? null,
    last: a[6] ?? null,
    confidence: a[7] ?? null,
    sourceId: a[8] ?? null,
    sourceName: a[9] ?? null,
  }
}

function d_Jube_Dto_LocalCacheInstanceKey_LocalCacheInstanceKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    key: a[3] ?? null,
    requests: a[4] ?? null,
    misses: a[5] ?? null,
    unpackResponseTime: a[6] ?? null,
    hashSetSubscriptions: a[7] ?? null,
    hashRemove: a[8] ?? null,
    hashRemoveMiss: a[9] ?? null,
    hashRemoveSubscription: a[10] ?? null,
    hashRemoveSubscriptionMiss: a[11] ?? null,
    dualMiss: a[12] ?? null,
  }
}

function d_Jube_Dto_LocalCacheInstanceLru_LocalCacheInstanceLruDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    bytes: a[3] ?? null,
    count: a[4] ?? null,
    requestBytes: a[5] ?? null,
    requestCount: a[6] ?? null,
    addBytes: a[7] ?? null,
    addCount: a[8] ?? null,
    removeBytes: a[9] ?? null,
    removeCount: a[10] ?? null,
    evictionBytes: a[11] ?? null,
    evictionCount: a[12] ?? null,
    updateBytes: a[13] ?? null,
    updateCount: a[14] ?? null,
  }
}

function d_Jube_Dto_ModelInvokeWarning_ModelInvokeWarningDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    entityAnalysisModelGuid: a[2] ?? null,
    entityAnalysisModelName: a[3] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[4] ?? null,
    message: a[5] ?? null,
    elapsedMicroseconds: a[6] ?? null,
    sinceLastEntryMicroseconds: a[7] ?? null,
    threadId: a[8] ?? null,
    createdDate: a[9] ?? null,
    instance: a[10] ?? null,
  }
}

function d_Jube_Dto_OpenTelemetryExclude_OpenTelemetryExcludeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    active: a[1] ?? null,
    locked: a[2] ?? null,
    id: a[3] ?? null,
    createdUser: a[4] ?? null,
    createdDate: a[5] ?? null,
    updatedUser: a[6] ?? null,
    updatedDate: a[7] ?? null,
    version: a[8] ?? null,
    deletedUser: a[9] ?? null,
    deletedDate: a[10] ?? null,
    description: a[11] ?? null,
  }
}

function d_Jube_Dto_OpenTelemetryLogCounter_OpenTelemetryLogCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    regex: a[1] ?? null,
    active: a[2] ?? null,
    locked: a[3] ?? null,
    id: a[4] ?? null,
    createdUser: a[5] ?? null,
    createdDate: a[6] ?? null,
    updatedUser: a[7] ?? null,
    updatedDate: a[8] ?? null,
    version: a[9] ?? null,
    deletedUser: a[10] ?? null,
    deletedDate: a[11] ?? null,
    description: a[12] ?? null,
  }
}

function d_Jube_Dto_OpenTelemetryMetric_OpenTelemetryMetricDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    metricName: a[2] ?? null,
    instrumentType: a[3] ?? null,
    tags: a[4] ?? null,
    count: a[5] ?? null,
    sum: a[6] ?? null,
    min: a[7] ?? null,
    max: a[8] ?? null,
    createdDate: a[9] ?? null,
    instance: a[10] ?? null,
  }
}

function d_Jube_Dto_OtlpDispatchCounter_OtlpDispatchCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    signalId: a[1] ?? null,
    signalName: a[2] ?? null,
    count: a[3] ?? null,
    successCount: a[4] ?? null,
    failureCount: a[5] ?? null,
    itemCount: a[6] ?? null,
    droppedCount: a[7] ?? null,
    totalMicroseconds: a[8] ?? null,
    minMicroseconds: a[9] ?? null,
    maxMicroseconds: a[10] ?? null,
    createdDate: a[11] ?? null,
    instance: a[12] ?? null,
  }
}

function d_Jube_Dto_OverlayNetworkTaskDrift_OverlayNetworkTaskDriftDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    serviceName: a[2] ?? null,
    dnsResolvedAddresses: a[3] ?? null,
    swarmTaskAddresses: a[4] ?? null,
    addressesOnlyInDns: a[5] ?? null,
    addressesOnlyInSwarm: a[6] ?? null,
    isConsistent: a[7] ?? null,
    createdDate: a[8] ?? null,
    instance: a[9] ?? null,
  }
}

function d_Jube_Dto_PatroniClusterEvent_PatroniClusterEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    scope: a[2] ?? null,
    name: a[3] ?? null,
    eventTypeId: a[4] ?? null,
    eventTypeName: a[5] ?? null,
    previousValue: a[6] ?? null,
    newValue: a[7] ?? null,
    reason: a[8] ?? null,
    timelineId: a[9] ?? null,
    lsnBytes: a[10] ?? null,
    createdDate: a[11] ?? null,
    instance: a[12] ?? null,
  }
}

function d_Jube_Dto_PatroniMemberStatus_PatroniMemberStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    name: a[2] ?? null,
    host: a[3] ?? null,
    port: a[4] ?? null,
    apiUrl: a[5] ?? null,
    role: a[6] ?? null,
    state: a[7] ?? null,
    timelineId: a[8] ?? null,
    lagBytes: a[9] ?? null,
    pendingRestart: a[10] ?? null,
    patroniVersion: a[11] ?? null,
    scope: a[12] ?? null,
    postgresServerVersion: a[13] ?? null,
    databaseSystemIdentifier: a[14] ?? null,
    xlogLocationBytes: a[15] ?? null,
    receivedLocationBytes: a[16] ?? null,
    replayPaused: a[17] ?? null,
    clusterUnlocked: a[18] ?? null,
    syncStandby: a[19] ?? null,
    createdDate: a[20] ?? null,
    instance: a[21] ?? null,
  }
}

function d_Jube_Dto_Payload_BacktestChartRequest(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dark: a[0] ?? null,
    entityAnalysisModelBacktestInstanceId: a[1] ?? null,
  }
}

function d_Jube_Dto_Payload_ColumnStatistics(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    min: a[0] ?? null,
    max: a[1] ?? null,
    mean: a[2] ?? null,
    median: a[3] ?? null,
    standardDeviation: a[4] ?? null,
    histogram: ((v) => many(v, d_Jube_Dto_Payload_HistogramBucket))(a[5] ?? null),
    count: a[6] ?? null,
    firstQuartile: a[7] ?? null,
    thirdQuartile: a[8] ?? null,
    lowerWhisker: a[9] ?? null,
    upperWhisker: a[10] ?? null,
    outlierCount: a[11] ?? null,
    outliers: a[12] ?? null,
  }
}

function d_Jube_Dto_Payload_HistogramBucket(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    bin: a[0] ?? null,
    frequency: a[1] ?? null,
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ApplicationLogEntry_ApplicationLogEntryDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_ApplicationLogEntry_ApplicationLogEntryDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ArchiverStagePerformanceCounter_ArchiverStagePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_ArchiverStagePerformanceCounter_ArchiverStagePerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ArchiverWarning_ArchiverWarningDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_ArchiverWarning_ArchiverWarningDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_BackgroundJobPerformanceCounter_BackgroundJobPerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_BackgroundJobPerformanceCounter_BackgroundJobPerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_BackgroundQueuePerformanceCounter_BackgroundQueuePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_BackgroundQueuePerformanceCounter_BackgroundQueuePerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CachePayloadLatestRemovalBatch_CachePayloadLatestRemovalBatchDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_CachePayloadLatestRemovalBatch_CachePayloadLatestRemovalBatchDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CachePayloadRemovalBatch_CachePayloadRemovalBatchDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_CachePayloadRemovalBatch_CachePayloadRemovalBatchDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CacheTtlCounterEntryRemovalBatch_CacheTtlCounterEntryRemovalBatchDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_CacheTtlCounterEntryRemovalBatch_CacheTtlCounterEntryRemovalBatchDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CaptureQueueHealth_CaptureQueueHealthDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_CaptureQueueHealth_CaptureQueueHealthDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CaseCreationStagePerformanceCounter_CaseCreationStagePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_CaseCreationStagePerformanceCounter_CaseCreationStagePerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CaseCreationWarning_CaseCreationWarningDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_CaseCreationWarning_CaseCreationWarningDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ContainerLogEntry_ContainerLogEntryDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_ContainerLogEntry_ContainerLogEntryDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DockerContainerMetric_DockerContainerMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_DockerContainerMetric_DockerContainerMetricDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DockerEvent_DockerEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_DockerEvent_DockerEventDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DockerHostMetric_DockerHostMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_DockerHostMetric_DockerHostMetricDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DotNetRuntimeMetric_DotNetRuntimeMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_DotNetRuntimeMetric_DotNetRuntimeMetricDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DynamicSqlPerformanceCounter_DynamicSqlPerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_DynamicSqlPerformanceCounter_DynamicSqlPerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisAsynchronousQueueBalance_EntityAnalysisAsynchronousQueueBalanceDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EntityAnalysisAsynchronousQueueBalance_EntityAnalysisAsynchronousQueueBalanceDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelAsynchronousQueueBalance_EntityAnalysisModelAsynchronousQueueBalanceDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EntityAnalysisModelAsynchronousQueueBalance_EntityAnalysisModelAsynchronousQueueBalanceDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelProcessingCounter_EntityAnalysisModelProcessingCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EntityAnalysisModelProcessingCounter_EntityAnalysisModelProcessingCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelResponseTimePipelineCounter_EntityAnalysisModelResponseTimePipelineCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EntityAnalysisModelResponseTimePipelineCounter_EntityAnalysisModelResponseTimePipelineCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelStagePerformanceCounter_EntityAnalysisModelStagePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EntityAnalysisModelStagePerformanceCounter_EntityAnalysisModelStagePerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelTaskPerformanceCounter_EntityAnalysisModelTaskPerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EntityAnalysisModelTaskPerformanceCounter_EntityAnalysisModelTaskPerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EtcdClusterEvent_EtcdClusterEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EtcdClusterEvent_EtcdClusterEventDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EtcdMemberStatus_EtcdMemberStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_EtcdMemberStatus_EtcdMemberStatusDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HaProxyReachabilityProbe_HaProxyReachabilityProbeDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_HaProxyReachabilityProbe_HaProxyReachabilityProbeDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HaProxyServerStatus_HaProxyServerStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_HaProxyServerStatus_HaProxyServerStatusDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HashCacheAssemblyInstanceJournal_HashCacheAssemblyInstanceJournalDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_HashCacheAssemblyInstanceJournal_HashCacheAssemblyInstanceJournalDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HttpProcessingCounter_HttpProcessingCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_HttpProcessingCounter_HttpProcessingCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_LocalCacheInstanceKey_LocalCacheInstanceKeyDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_LocalCacheInstanceKey_LocalCacheInstanceKeyDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_LocalCacheInstanceLru_LocalCacheInstanceLruDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_LocalCacheInstanceLru_LocalCacheInstanceLruDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ModelInvokeWarning_ModelInvokeWarningDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_ModelInvokeWarning_ModelInvokeWarningDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_OpenTelemetryMetric_OpenTelemetryMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_OpenTelemetryMetric_OpenTelemetryMetricDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_OtlpDispatchCounter_OtlpDispatchCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_OtlpDispatchCounter_OtlpDispatchCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_OverlayNetworkTaskDrift_OverlayNetworkTaskDriftDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_OverlayNetworkTaskDrift_OverlayNetworkTaskDriftDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PatroniClusterEvent_PatroniClusterEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PatroniClusterEvent_PatroniClusterEventDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PatroniMemberStatus_PatroniMemberStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PatroniMemberStatus_PatroniMemberStatusDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresActivity_PostgresActivityDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PostgresActivity_PostgresActivityDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresIndexStatistics_PostgresIndexStatisticsDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PostgresIndexStatistics_PostgresIndexStatisticsDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresLogEntry_PostgresLogEntryDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PostgresLogEntry_PostgresLogEntryDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresMetric_PostgresMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PostgresMetric_PostgresMetricDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresReplicationStatus_PostgresReplicationStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PostgresReplicationStatus_PostgresReplicationStatusDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresStatementStatistics_PostgresStatementStatisticsDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PostgresStatementStatistics_PostgresStatementStatisticsDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresTableStatistics_PostgresTableStatisticsDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_PostgresTableStatistics_PostgresTableStatisticsDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_Repository_DynamicSqlQueryLog_DynamicSqlQueryLogDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_Repository_DynamicSqlQueryLog_DynamicSqlQueryLogDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_Repository_VisualisationRegistryDatasourceExecutionLog_VisualisationRegistryDatasourceExecutionLogDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasourceExecutionLog_VisualisationRegistryDatasourceExecutionLogDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespCallCounter_RespCallCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespCallCounter_RespCallCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespConnectionEvent_RespConnectionEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespConnectionEvent_RespConnectionEventDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespConnectionMultiplexerMetric_RespConnectionMultiplexerMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespConnectionMultiplexerMetric_RespConnectionMultiplexerMetricDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespMessageQueuePerformanceCounter_RespMessageQueuePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespMessageQueuePerformanceCounter_RespMessageQueuePerformanceCounterDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespMetric_RespMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespMetric_RespMetricDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespOrchestratorEvent_RespOrchestratorEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespOrchestratorEvent_RespOrchestratorEventDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespOrchestratorQuorum_RespOrchestratorQuorumDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespOrchestratorQuorum_RespOrchestratorQuorumDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespOrchestratorStatus_RespOrchestratorStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespOrchestratorStatus_RespOrchestratorStatusDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespSentinelEvent_RespSentinelEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespSentinelEvent_RespSentinelEventDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespSentinelStatus_RespSentinelStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespSentinelStatus_RespSentinelStatusDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespSlowOperation_RespSlowOperationDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_RespSlowOperation_RespSlowOperationDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_UserLogin_UserLoginDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_UserLogin_UserLoginDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_UserLogout_UserLogoutDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_UserLogout_UserLogoutDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_WafAttack_WafAttackDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_WafAttack_WafAttackDto))(a[0] ?? null),
    total: a[1] ?? null,
    statistics: d_Jube_Dto_Payload_PayloadStatistics(a[2] ?? null),
  }
}

function d_Jube_Dto_Payload_PayloadStatistics(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    columns: ((v) => dict(v, d_Jube_Dto_Payload_ColumnStatistics))(a[0] ?? null),
  }
}

function d_Jube_Dto_Payload_StatisticsChartRequest(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    title: a[0] ?? null,
    unit: a[1] ?? null,
    dark: a[2] ?? null,
    colour: a[3] ?? null,
    statistics: d_Jube_Dto_Payload_ColumnStatistics(a[4] ?? null),
    area: a[5] ?? null,
  }
}

function d_Jube_Dto_Payload_WatcherSummaryChartRequest(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dark: a[0] ?? null,
    columnColour: a[1] ?? null,
    lineColour: a[2] ?? null,
    rules: ((v) => many(v, d_Jube_Dto_Payload_WatcherSummaryRule))(a[3] ?? null),
  }
}

function d_Jube_Dto_Payload_WatcherSummaryRule(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    frequency: a[1] ?? null,
    aggregate: a[2] ?? null,
  }
}

function d_Jube_Dto_PostgresActivity_PostgresActivityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    pid: a[0] ?? null,
    databaseName: a[1] ?? null,
    userName: a[2] ?? null,
    applicationName: a[3] ?? null,
    clientAddress: a[4] ?? null,
    backendType: a[5] ?? null,
    state: a[6] ?? null,
    waitEventType: a[7] ?? null,
    waitEvent: a[8] ?? null,
    blockedByPids: a[9] ?? null,
    backendStartDate: a[10] ?? null,
    transactionStartDate: a[11] ?? null,
    transactionDurationSeconds: a[12] ?? null,
    queryStartDate: a[13] ?? null,
    queryDurationSeconds: a[14] ?? null,
    query: a[15] ?? null,
  }
}

function d_Jube_Dto_PostgresIndexStatistics_PostgresIndexStatisticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    schemaName: a[0] ?? null,
    tableName: a[1] ?? null,
    indexName: a[2] ?? null,
    indexScans: a[3] ?? null,
    indexTuplesRead: a[4] ?? null,
    indexTuplesFetched: a[5] ?? null,
    indexSizeBytes: a[6] ?? null,
    isUnique: a[7] ?? null,
    isPrimary: a[8] ?? null,
    isUnused: a[9] ?? null,
  }
}

function d_Jube_Dto_PostgresLock_PostgresLockDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    pid: a[0] ?? null,
    userName: a[1] ?? null,
    query: a[2] ?? null,
    lockType: a[3] ?? null,
    mode: a[4] ?? null,
    granted: a[5] ?? null,
    relationName: a[6] ?? null,
    virtualTransactionId: a[7] ?? null,
    fastPath: a[8] ?? null,
  }
}

function d_Jube_Dto_PostgresLogEntry_PostgresLogEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    level: a[2] ?? null,
    pid: a[3] ?? null,
    message: a[4] ?? null,
    createdDate: a[5] ?? null,
    instance: a[6] ?? null,
  }
}

function d_Jube_Dto_PostgresMetric_PostgresMetricDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    activeConnections: a[3] ?? null,
    transactionsCommitted: a[4] ?? null,
    transactionsRolledBack: a[5] ?? null,
    blocksRead: a[6] ?? null,
    blocksHit: a[7] ?? null,
    cacheHitRatioPercent: a[8] ?? null,
    rowsReturned: a[9] ?? null,
    rowsFetched: a[10] ?? null,
    rowsInserted: a[11] ?? null,
    rowsUpdated: a[12] ?? null,
    rowsDeleted: a[13] ?? null,
    deadlocks: a[14] ?? null,
    tempFilesCreated: a[15] ?? null,
    tempBytesWritten: a[16] ?? null,
    conflicts: a[17] ?? null,
    isInRecovery: a[18] ?? null,
    replicationLagSeconds: a[19] ?? null,
    replicaCount: a[20] ?? null,
    databaseSizeBytes: a[21] ?? null,
    longestRunningQuerySeconds: a[22] ?? null,
    waitingBackends: a[23] ?? null,
    walBytesGenerated: a[24] ?? null,
  }
}

function d_Jube_Dto_PostgresReplicationStatus_PostgresReplicationStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    pid: a[2] ?? null,
    userName: a[3] ?? null,
    applicationName: a[4] ?? null,
    clientAddress: a[5] ?? null,
    state: a[6] ?? null,
    sentLsn: a[7] ?? null,
    writeLsn: a[8] ?? null,
    flushLsn: a[9] ?? null,
    replayLsn: a[10] ?? null,
    writeLagSeconds: a[11] ?? null,
    flushLagSeconds: a[12] ?? null,
    replayLagSeconds: a[13] ?? null,
    syncState: a[14] ?? null,
    syncPriority: a[15] ?? null,
    createdDate: a[16] ?? null,
    instance: a[17] ?? null,
  }
}

function d_Jube_Dto_PostgresStatementStatistics_PostgresStatementStatisticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    queryId: a[0] ?? null,
    databaseName: a[1] ?? null,
    userName: a[2] ?? null,
    query: a[3] ?? null,
    calls: a[4] ?? null,
    rows: a[5] ?? null,
    totalExecTimeMilliseconds: a[6] ?? null,
    meanExecTimeMilliseconds: a[7] ?? null,
    minExecTimeMilliseconds: a[8] ?? null,
    maxExecTimeMilliseconds: a[9] ?? null,
    stddevExecTimeMilliseconds: a[10] ?? null,
    sharedBlksHitBytes: a[11] ?? null,
    sharedBlksReadBytes: a[12] ?? null,
    tempBlksReadBytes: a[13] ?? null,
    tempBlksWrittenBytes: a[14] ?? null,
    walBytes: a[15] ?? null,
  }
}

function d_Jube_Dto_PostgresTableStatistics_PostgresTableStatisticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    schemaName: a[0] ?? null,
    tableName: a[1] ?? null,
    sequentialScans: a[2] ?? null,
    sequentialTuplesRead: a[3] ?? null,
    indexScans: a[4] ?? null,
    indexTuplesFetched: a[5] ?? null,
    liveTupleCount: a[6] ?? null,
    deadTupleCount: a[7] ?? null,
    tableSizeBytes: a[8] ?? null,
    indexesSizeBytes: a[9] ?? null,
    totalSizeBytes: a[10] ?? null,
    lastVacuum: a[11] ?? null,
    lastAutoVacuum: a[12] ?? null,
    lastAnalyze: a[13] ?? null,
    lastAutoAnalyze: a[14] ?? null,
    likelyMissingIndex: a[15] ?? null,
  }
}

function d_Jube_Dto_Preservation_PreservationSnapshotDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    bytes: a[2] ?? null,
    takenAtUtc: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_AdvancedAnalyticsNarrative_AdvancedAnalyticsNarrativeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    holistic: a[0] ?? null,
    groups: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchDetailDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    summary: d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchRowDto(a[0] ?? null),
    entries: ((v) => many(v, d_Jube_Dto_AskJoobyConversation_AskJoobyConversationEntryDto))(a[1] ?? null),
    canReadTranscript: a[2] ?? null,
    canReadTurns: a[3] ?? null,
    canControl: a[4] ?? null,
    turns: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorRowDto))(a[5] ?? null),
  }
}

function d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchListDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    landlord: a[0] ?? null,
    hasMore: a[1] ?? null,
    nextAfterId: a[2] ?? null,
    rows: ((v) => many(v, d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchRowDto))(a[3] ?? null),
    canReadTranscript: a[4] ?? null,
    canReadTurns: a[5] ?? null,
    canControl: a[6] ?? null,
    liveCount: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    text: a[0] ?? null,
    user: a[1] ?? null,
    origin: a[2] ?? null,
    from: a[3] ?? null,
    to: a[4] ?? null,
    state: a[5] ?? null,
    flagged: a[6] ?? null,
    guardRejected: a[7] ?? null,
    afterId: a[8] ?? null,
    pageSize: a[9] ?? null,
    turnStateId: a[10] ?? null,
    stopReasonId: a[11] ?? null,
    healthFlagId: a[12] ?? null,
    agent: a[13] ?? null,
    healthLevelId: a[14] ?? null,
    healthEffortId: a[15] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    title: a[2] ?? null,
    createdUser: a[3] ?? null,
    origin: a[4] ?? null,
    createdDate: a[5] ?? null,
    lastActivityDate: a[6] ?? null,
    deleted: a[7] ?? null,
    deletedDate: a[8] ?? null,
    deletedUser: a[9] ?? null,
    messages: a[10] ?? null,
    turns: a[11] ?? null,
    flagged: a[12] ?? null,
    guardRejected: a[13] ?? null,
    excerpt: a[14] ?? null,
    caseId: a[15] ?? null,
    processInstanceId: a[16] ?? null,
    runAsUser: a[17] ?? null,
    liveTurns: a[18] ?? null,
    healthLevel: a[19] ?? null,
    healthEffort: a[20] ?? null,
    health: a[21] ?? null,
    inputTokens: a[22] ?? null,
    outputTokens: a[23] ?? null,
    cachedInputTokens: a[24] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchTurnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rootRunId: a[0] ?? null,
    conversationId: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorControlResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rootRunId: a[0] ?? null,
    outcome: a[1] ?? null,
    stateId: a[2] ?? null,
    stopReason: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorDetailDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    summary: d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorRowDto(a[0] ?? null),
    canControl: a[1] ?? null,
    payloadLimit: a[2] ?? null,
    nodes: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorNodeDto))(a[3] ?? null),
    toolCalls: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorToolCallDto))(a[4] ?? null),
    modelCalls: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorModelCallDto))(a[5] ?? null),
    findings: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorHealthFindingDto))(a[6] ?? null),
    guardRejections: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorGuardRejectionDto))(a[7] ?? null),
    path: d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathDto(a[8] ?? null),
    events: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorEventDto))(a[9] ?? null),
    turnHealth: d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthDto(a[10] ?? null),
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    kindId: a[1] ?? null,
    detail: a[2] ?? null,
    createdUser: a[3] ?? null,
    createdDate: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorGuardRejectionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ruleName: a[0] ?? null,
    pipeline: a[1] ?? null,
    createdDate: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorHealthFindingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    flag: a[0] ?? null,
    runId: a[1] ?? null,
    subject: a[2] ?? null,
    count: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorModelCallDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    runId: a[1] ?? null,
    inputTokens: a[2] ?? null,
    outputTokens: a[3] ?? null,
    cachedInputTokens: a[4] ?? null,
    finishReason: a[5] ?? null,
    durationMs: a[6] ?? null,
    firstChunkMs: a[7] ?? null,
    createdDate: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    runId: a[0] ?? null,
    parentRunId: a[1] ?? null,
    agent: a[2] ?? null,
    depth: a[3] ?? null,
    stateId: a[4] ?? null,
    durationMs: a[5] ?? null,
    createdDate: a[6] ?? null,
    inputTokens: a[7] ?? null,
    outputTokens: a[8] ?? null,
    cachedInputTokens: a[9] ?? null,
    toolCalls: a[10] ?? null,
    modelCalls: a[11] ?? null,
    task: a[12] ?? null,
    result: a[13] ?? null,
    truncated: a[14] ?? null,
    alignment: a[15] ?? null,
    planStepNumber: a[16] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hasPlan: a[0] ?? null,
    revisions: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathRevisionDto))(a[1] ?? null),
    steps: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathStepDto))(a[2] ?? null),
    items: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathItemDto))(a[3] ?? null),
    marker: d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathMarkerDto(a[4] ?? null),
    stepStatusFromEvents: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sequence: a[0] ?? null,
    kindId: a[1] ?? null,
    name: a[2] ?? null,
    runId: a[3] ?? null,
    toolCallId: a[4] ?? null,
    statusId: a[5] ?? null,
    durationMs: a[6] ?? null,
    startedDate: a[7] ?? null,
    alignment: a[8] ?? null,
    planStepNumber: a[9] ?? null,
    descendants: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathMarkerDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sequence: a[0] ?? null,
    reason: a[1] ?? null,
    subject: a[2] ?? null,
    outcome: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathRevisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    number: a[0] ?? null,
    createdDate: a[1] ?? null,
    accepted: a[2] ?? null,
    steps: ((v) => many(v, d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathStepDto))(a[3] ?? null),
    reason: a[4] ?? null,
    replan: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathStepDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    number: a[0] ?? null,
    step: a[1] ?? null,
    specialist: a[2] ?? null,
    stable: a[3] ?? null,
    check: a[4] ?? null,
    statusId: a[5] ?? null,
    delegations: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rootRunId: a[0] ?? null,
    createdUser: a[1] ?? null,
    createdDate: a[2] ?? null,
    lastActivityDate: a[3] ?? null,
    ask: a[4] ?? null,
    agent: a[5] ?? null,
    routingStage: a[6] ?? null,
    stateId: a[7] ?? null,
    stopReasonId: a[8] ?? null,
    stopReason: a[9] ?? null,
    durationMs: a[10] ?? null,
    inputTokens: a[11] ?? null,
    outputTokens: a[12] ?? null,
    cachedInputTokens: a[13] ?? null,
    cost: a[14] ?? null,
    agents: a[15] ?? null,
    toolCalls: a[16] ?? null,
    modelCalls: a[17] ?? null,
    planSteps: a[18] ?? null,
    planStepsDelegated: a[19] ?? null,
    offPlan: a[20] ?? null,
    health: a[21] ?? null,
    settingsStamp: a[22] ?? null,
    stopRequestedDate: a[23] ?? null,
    healthLevel: a[24] ?? null,
    healthEffort: a[25] ?? null,
    peakHealthLevel: a[26] ?? null,
    peakHealthEffort: a[27] ?? null,
    processInstanceId: a[28] ?? null,
    promptAdditionsHash: a[29] ?? null,
    conversationId: a[30] ?? null,
    modelMs: a[31] ?? null,
    toolMs: a[32] ?? null,
    firstChunkMs: a[33] ?? null,
    slowestTool: a[34] ?? null,
    slowestToolMs: a[35] ?? null,
    failedToolCalls: a[36] ?? null,
    repeatedToolCalls: a[37] ?? null,
    guardRejections: a[38] ?? null,
    verdict: a[39] ?? null,
    flagged: a[40] ?? null,
    resumeFromRunId: a[41] ?? null,
    compacted: a[42] ?? null,
    settingsChanged: a[43] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorSteerDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    text: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorToolCallDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    runId: a[1] ?? null,
    tool: a[2] ?? null,
    statusId: a[3] ?? null,
    durationMs: a[4] ?? null,
    createdDate: a[5] ?? null,
    arguments: a[6] ?? null,
    result: a[7] ?? null,
    truncated: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsChartRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsRequestDto(a[0] ?? null),
    dark: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsHeadlineDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    opened: a[0] ?? null,
    closed: a[1] ?? null,
    openNow: a[2] ?? null,
    netChange: a[3] ?? null,
    unassessedOpen: a[4] ?? null,
    urgentOpen: a[5] ?? null,
    decided: a[6] ?? null,
    confirmedRate: a[7] ?? null,
    medianFirstViewMinutes: a[8] ?? null,
    medianResolutionMinutes: a[9] ?? null,
    slaBreachedOpen: a[10] ?? null,
    slaAtRiskOpen: a[11] ?? null,
    reopenRate: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    from: a[1] ?? null,
    to: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseBulk_CaseBulkCloseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseIds: a[0] ?? null,
    closedReasonId: a[1] ?? null,
    closedReasonNote: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseBulk_CaseBulkItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    done: a[1] ?? null,
    skipReasonId: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseBulk_CaseBulkReassignDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseIds: a[0] ?? null,
    toUser: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseBulk_CaseBulkResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    items: ((v) => many(v, d_Jube_Dto_Query_CaseBulk_CaseBulkItemDto))(a[0] ?? null),
    done: a[1] ?? null,
    skipped: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseByCaseKeyValue_CaseByCaseKeyValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    diaryDate: a[2] ?? null,
    caseWorkflowGuid: a[3] ?? null,
    caseWorkflowStatusName: a[4] ?? null,
    createdDate: a[5] ?? null,
    locked: a[6] ?? null,
    lockedUser: a[7] ?? null,
    lockedDate: a[8] ?? null,
    closedStatusId: a[9] ?? null,
    closedDate: a[10] ?? null,
    closedUser: a[11] ?? null,
    caseKey: a[12] ?? null,
    diary: a[13] ?? null,
    diaryUser: a[14] ?? null,
    rating: a[15] ?? null,
    caseKeyValue: a[16] ?? null,
    lastClosedStatus: a[17] ?? null,
    closedStatusMigrationDate: a[18] ?? null,
    foreColor: a[19] ?? null,
    backColor: a[20] ?? null,
  }
}

function d_Jube_Dto_Query_CaseById_CaseByIdActivationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseById_CaseByIdDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    diaryDate: a[2] ?? null,
    caseWorkflowGuid: a[3] ?? null,
    caseWorkflowStatusGuid: a[4] ?? null,
    createdDate: a[5] ?? null,
    locked: a[6] ?? null,
    lockedUser: a[7] ?? null,
    lockedDate: a[8] ?? null,
    closedStatusId: a[9] ?? null,
    closedDate: a[10] ?? null,
    closedUser: a[11] ?? null,
    caseKey: a[12] ?? null,
    diary: a[13] ?? null,
    diaryUser: a[14] ?? null,
    rating: a[15] ?? null,
    caseKeyValue: a[16] ?? null,
    lastClosedStatus: a[17] ?? null,
    closedStatusMigrationDate: a[18] ?? null,
    foreColor: a[19] ?? null,
    backColor: a[20] ?? null,
    json: a[21] ?? null,
    formattedPayload: ((v) => many(v, d_Jube_Dto_Query_CaseById_CaseByIdFieldEntryDto))(a[22] ?? null),
    activation: ((v) => many(v, d_Jube_Dto_Query_CaseById_CaseByIdActivationDto))(a[23] ?? null),
    enableVisualisation: a[24] ?? null,
    visualisationRegistryGuid: a[25] ?? null,
    enableGraph: a[26] ?? null,
    graphRegistryGuid: a[27] ?? null,
    entityAnalysisModelId: a[28] ?? null,
  }
}

function d_Jube_Dto_Query_CaseById_CaseByIdFieldEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    value: a[1] ?? null,
    cellFormatForeColor: a[2] ?? null,
    cellFormatForeRow: a[3] ?? null,
    cellFormatBackColor: a[4] ?? null,
    cellFormatBackRow: a[5] ?? null,
    existsMatch: a[6] ?? null,
    conditionalRegularExpressionFormatting: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileActivationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    diaryDate: a[2] ?? null,
    caseWorkflowGuid: a[3] ?? null,
    caseWorkflowStatusGuid: a[4] ?? null,
    createdDate: a[5] ?? null,
    locked: a[6] ?? null,
    lockedUser: a[7] ?? null,
    lockedDate: a[8] ?? null,
    closedStatusId: a[9] ?? null,
    closedDate: a[10] ?? null,
    closedUser: a[11] ?? null,
    caseKey: a[12] ?? null,
    diary: a[13] ?? null,
    diaryUser: a[14] ?? null,
    rating: a[15] ?? null,
    caseKeyValue: a[16] ?? null,
    lastClosedStatus: a[17] ?? null,
    closedStatusMigrationDate: a[18] ?? null,
    foreColor: a[19] ?? null,
    backColor: a[20] ?? null,
    json: a[21] ?? null,
    formattedPayload: ((v) => many(v, d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileFieldEntryDto))(a[22] ?? null),
    activation: ((v) => many(v, d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileActivationDto))(a[23] ?? null),
    enableVisualisation: a[24] ?? null,
    visualisationRegistryGuid: a[25] ?? null,
    enableGraph: a[26] ?? null,
    graphRegistryGuid: a[27] ?? null,
    entityAnalysisModelId: a[28] ?? null,
  }
}

function d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileFieldEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    value: a[1] ?? null,
    cellFormatForeColor: a[2] ?? null,
    cellFormatForeRow: a[3] ?? null,
    cellFormatBackColor: a[4] ?? null,
    cellFormatBackRow: a[5] ?? null,
    existsMatch: a[6] ?? null,
    conditionalRegularExpressionFormatting: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseChecklist_CaseChecklistDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    checklists: ((v) => many(v, d_Jube_Dto_Query_CaseChecklist_CaseChecklistGroupDto))(a[1] ?? null),
    required: a[2] ?? null,
    done: a[3] ?? null,
    open: a[4] ?? null,
    breached: a[5] ?? null,
    reconciledDate: a[6] ?? null,
    override: d_Jube_Dto_Query_CaseChecklist_CaseChecklistOverrideDto(a[7] ?? null),
    complete: a[8] ?? null,
    openSteps: ((v) => many(v, d_Jube_Dto_Query_CaseChecklist_CaseChecklistOpenStepDto))(a[9] ?? null),
    openStepsUnavailable: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_CaseChecklist_CaseChecklistGroupDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowChecklistGuid: a[0] ?? null,
    name: a[1] ?? null,
    items: ((v) => many(v, d_Jube_Dto_Query_CaseChecklist_CaseChecklistItemDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseChecklist_CaseChecklistHistoryEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    actionId: a[1] ?? null,
    itemName: a[2] ?? null,
    actor: a[3] ?? null,
    createdDate: a[4] ?? null,
    detail: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseChecklist_CaseChecklistItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowChecklistItemGuid: a[1] ?? null,
    name: a[2] ?? null,
    priority: a[3] ?? null,
    stateId: a[4] ?? null,
    firstShownDate: a[5] ?? null,
    shownDate: a[6] ?? null,
    dueDate: a[7] ?? null,
    slaBreachedDate: a[8] ?? null,
    completedDate: a[9] ?? null,
    completedUser: a[10] ?? null,
    slaStateId: a[11] ?? null,
    minutesRemaining: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_CaseChecklist_CaseChecklistOpenStepDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    taskId: a[0] ?? null,
    stepName: a[1] ?? null,
    processName: a[2] ?? null,
    assignee: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseChecklist_CaseChecklistOverrideDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    reason: a[2] ?? null,
    grantedUser: a[3] ?? null,
    grantedDate: a[4] ?? null,
    openItems: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseChecklist_CaseChecklistOverrideRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    reason: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseDiary_CaseDiaryClearDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseDiary_CaseDiarySetDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    diaryTypeId: a[1] ?? null,
    dueDate: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseEventByCaseKeyValue_CaseEventByCaseKeyValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    caseEventTypeId: a[2] ?? null,
    caseEventType: a[3] ?? null,
    createdDate: a[4] ?? null,
    createdUser: a[5] ?? null,
    before: a[6] ?? null,
    after: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseHold_CaseHoldDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    reason: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseHold_CaseHoldDecisionResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    stateId: a[0] ?? null,
    releaseHookName: a[1] ?? null,
    httpStatus: a[2] ?? null,
    version: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseHold_CaseHoldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelInstanceEntryGuid: a[0] ?? null,
    entryKeyValue: a[1] ?? null,
    referenceDate: a[2] ?? null,
    stateId: a[3] ?? null,
    rangeName: a[4] ?? null,
    rangeMinimum: a[5] ?? null,
    rangeMaximum: a[6] ?? null,
    elevation: a[7] ?? null,
    stampedDate: a[8] ?? null,
    deadlineDate: a[9] ?? null,
    decision: d_Jube_Dto_Hold_ResponseHoldDecision(a[10] ?? null),
    legs: ((v) => many(v, d_Jube_Dto_Hold_ResponseHoldLeg))(a[11] ?? null),
    releaseHookName: a[12] ?? null,
    refuseCallsHook: a[13] ?? null,
    dueDate: a[14] ?? null,
  }
}

function d_Jube_Dto_Query_CaseJournal_CaseJournalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    schema: a[0] ?? null,
    rows: ((v) => rows(v, null))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationCardDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    sourceId: a[1] ?? null,
    name: a[2] ?? null,
    humanLabel: a[3] ?? null,
    fired: a[4] ?? null,
    forced: a[5] ?? null,
    anchorId: a[6] ?? null,
    anchorDate: a[7] ?? null,
    value: a[8] ?? null,
    threshold: a[9] ?? null,
    calibrated: a[10] ?? null,
    bandId: a[11] ?? null,
    observedRate: a[12] ?? null,
    expectedRate: a[13] ?? null,
    bandSample: a[14] ?? null,
    modelName: a[15] ?? null,
    modelVersion: a[16] ?? null,
    drivers: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationDriverDto))(a[17] ?? null),
    otherDrivers: a[18] ?? null,
    path: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationPathDto))(a[19] ?? null),
    hiddenPath: a[20] ?? null,
    shadow: a[21] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationDriverDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    label: a[0] ?? null,
    signed: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationPathDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    groupId: a[0] ?? null,
    name: a[1] ?? null,
    value: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    meta: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationsMetaDto(a[0] ?? null),
    cards: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationCardDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationsMetaDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    value: a[1] ?? null,
    caseWorkflowGuid: a[2] ?? null,
    rowCount: a[3] ?? null,
    limit: a[4] ?? null,
    truncated: a[5] ?? null,
    from: a[6] ?? null,
    to: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sourceId: a[0] ?? null,
    name: a[1] ?? null,
    value: a[2] ?? null,
    error: a[3] ?? null,
    humanLabel: a[4] ?? null,
    narrative: a[5] ?? null,
    model: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationModelDto(a[6] ?? null),
    result: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationResultDto(a[7] ?? null),
    calibration: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCalibrationDto(a[8] ?? null),
    contribution: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalContributionDto(a[9] ?? null),
    journey: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalJourneyNodeDto))(a[10] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    family: a[1] ?? null,
    version: a[2] ?? null,
    artifactHash: a[3] ?? null,
    trainedDate: a[4] ?? null,
    featureCount: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    threshold: a[0] ?? null,
    activated: a[1] ?? null,
    expectedPositiveRate: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    meta: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsMetaDto(a[0] ?? null),
    fields: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsFieldDto))(a[1] ?? null),
    summary: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalSummary(a[2] ?? null),
    notable: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableReport(a[3] ?? null),
    progression: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionReport(a[4] ?? null),
    distributions: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDistributionReport))(a[5] ?? null),
    velocity: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalVelocityReport(a[6] ?? null),
    gaps: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalGapReport(a[7] ?? null),
    novelty: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNoveltyReport(a[8] ?? null),
    counterparties: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCounterpartyProfile))(a[9] ?? null),
    correlation: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCorrelationReport(a[10] ?? null),
    drift: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDriftReport(a[11] ?? null),
    peers: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPeersDto(a[12] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    title: a[1] ?? null,
    lens: a[2] ?? null,
    group: a[3] ?? null,
    roleId: a[4] ?? null,
    roleInferred: a[5] ?? null,
    kind: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsMetaDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    value: a[1] ?? null,
    caseWorkflowGuid: a[2] ?? null,
    rowCount: a[3] ?? null,
    limit: a[4] ?? null,
    truncated: a[5] ?? null,
    from: a[6] ?? null,
    to: a[7] ?? null,
    lowConfidence: a[8] ?? null,
    sections: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    lens: a[3] ?? null,
    from: a[4] ?? null,
    to: a[5] ?? null,
    limit: a[6] ?? null,
    activationsOnly: a[7] ?? null,
    responseElevation: a[8] ?? null,
    caseId: a[9] ?? null,
    pinnedOnly: a[10] ?? null,
    merge: a[11] ?? null,
    filter: a[12] ?? null,
    archiveIds: a[13] ?? null,
    sections: a[14] ?? null,
    fields: a[15] ?? null,
    amountField: a[16] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    from: a[0] ?? null,
    to: a[1] ?? null,
    groups: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundGroupDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundGroupDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    truncated: a[3] ?? null,
    rows: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundRowDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    referenceDate: a[1] ?? null,
    responseElevation: a[2] ?? null,
    activationCount: a[3] ?? null,
    activations: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalBoxSummary(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    q1: a[0] ?? null,
    median: a[1] ?? null,
    q3: a[2] ?? null,
    lowerFence: a[3] ?? null,
    upperFence: a[4] ?? null,
    outliers: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalBurst(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    windowHours: a[0] ?? null,
    max: a[1] ?? null,
    at: a[2] ?? null,
    median: a[3] ?? null,
    ratio: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCalibrationBandDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    lower: a[0] ?? null,
    upper: a[1] ?? null,
    expected: a[2] ?? null,
    observed: a[3] ?? null,
    count: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCalibrationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    space: a[0] ?? null,
    calibrated: a[1] ?? null,
    method: a[2] ?? null,
    validatedDate: a[3] ?? null,
    sample: a[4] ?? null,
    brier: a[5] ?? null,
    intercept: a[6] ?? null,
    slope: a[7] ?? null,
    bands: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCalibrationBandDto))(a[8] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalChartRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsRequestDto(a[0] ?? null),
    field: a[1] ?? null,
    dark: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    title: a[1] ?? null,
    type: a[2] ?? null,
    roleId: a[3] ?? null,
    roleInferred: a[4] ?? null,
    lens: a[5] ?? null,
    group: a[6] ?? null,
    drill: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalContributionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    space: a[0] ?? null,
    method: a[1] ?? null,
    exact: a[2] ?? null,
    baseValue: a[3] ?? null,
    items: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalContributionItemDto))(a[4] ?? null),
    hiddenItems: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalContributionItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    weight: a[1] ?? null,
    direction: a[2] ?? null,
    significance: a[3] ?? null,
    source: a[4] ?? null,
    humanLabel: a[5] ?? null,
    signed: a[6] ?? null,
    hidden: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCorrelationPair(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    first: a[0] ?? null,
    second: a[1] ?? null,
    r: a[2] ?? null,
    pairs: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCorrelationReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    fields: a[0] ?? null,
    matrix: a[1] ?? null,
    strong: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCorrelationPair))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCounterpartyEntry(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    count: a[1] ?? null,
    share: a[2] ?? null,
    amount: a[3] ?? null,
    firstSeen: a[4] ?? null,
    lastSeen: a[5] ?? null,
    new: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCounterpartyProfile(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    distinct: a[1] ?? null,
    concentration: a[2] ?? null,
    newCount: a[3] ?? null,
    top: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCounterpartyEntry))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDistributionBin(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    from: a[0] ?? null,
    to: a[1] ?? null,
    count: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDistributionReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    count: a[1] ?? null,
    min: a[2] ?? null,
    max: a[3] ?? null,
    mean: a[4] ?? null,
    median: a[5] ?? null,
    p5: a[6] ?? null,
    p95: a[7] ?? null,
    bins: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDistributionBin))(a[8] ?? null),
    box: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalBoxSummary(a[9] ?? null),
    latest: a[10] ?? null,
    latestPercentile: a[11] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDormancy(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hours: a[0] ?? null,
    from: a[1] ?? null,
    to: a[2] ?? null,
    eventsInNextDay: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDriftReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    splitAt: a[0] ?? null,
    prior: a[1] ?? null,
    recent: a[2] ?? null,
    fields: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldDrift))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDrillKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    title: a[1] ?? null,
    dataTypeId: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    meta: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalMetaDto(a[0] ?? null),
    columns: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalColumnDto))(a[1] ?? null),
    lenses: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalLensDto))(a[2] ?? null),
    rows: ((v) => rows(v, null))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldDrift(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    statistic: a[1] ?? null,
    critical: a[2] ?? null,
    drifted: a[3] ?? null,
    priorMedian: a[4] ?? null,
    recentMedian: a[5] ?? null,
    shift: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldNorm(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    count: a[1] ?? null,
    median: a[2] ?? null,
    scale: a[3] ?? null,
    confident: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldSummary(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    count: a[1] ?? null,
    sum: a[2] ?? null,
    mean: a[3] ?? null,
    median: a[4] ?? null,
    max: a[5] ?? null,
    latest: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalGapBin(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    label: a[0] ?? null,
    fromMinutes: a[1] ?? null,
    toMinutes: a[2] ?? null,
    count: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalGapReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    bins: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalGapBin))(a[0] ?? null),
    medianHours: a[1] ?? null,
    longest: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDormancy(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalJourneyNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    feature: a[0] ?? null,
    operator: a[1] ?? null,
    threshold: a[2] ?? null,
    thresholdCategory: a[3] ?? null,
    source: a[4] ?? null,
    humanLabel: a[5] ?? null,
    hidden: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalLensDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    lens: a[0] ?? null,
    rows: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalLocationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    latitude: a[0] ?? null,
    longitude: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalMetaDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    drillKeys: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDrillKeyDto))(a[0] ?? null),
    key: a[1] ?? null,
    value: a[2] ?? null,
    caseWorkflowGuid: a[3] ?? null,
    lens: a[4] ?? null,
    rowCount: a[5] ?? null,
    limit: a[6] ?? null,
    truncated: a[7] ?? null,
    total: a[8] ?? null,
    location: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalLocationDto(a[9] ?? null),
    from: a[10] ?? null,
    to: a[11] ?? null,
    keyNotIndexed: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNewValue(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    firstSeen: a[1] ?? null,
    eventId: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableReason(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    value: a[1] ?? null,
    median: a[2] ?? null,
    z: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    norms: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldNorm))(a[0] ?? null),
    rows: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableRow))(a[1] ?? null),
    lowConfidenceFields: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableRow(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    score: a[1] ?? null,
    worst: a[2] ?? null,
    reasons: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableReason))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNoveltyField(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    distinct: a[1] ?? null,
    recent: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNewValue))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNoveltyReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    fields: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNoveltyField))(a[0] ?? null),
    rows: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPayloadDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    fields: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPeerComparison(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    keyMedian: a[1] ?? null,
    keyRows: a[2] ?? null,
    peerMedian: a[3] ?? null,
    peerScale: a[4] ?? null,
    peerQ1: a[5] ?? null,
    peerQ3: a[6] ?? null,
    peerKeys: a[7] ?? null,
    z: a[8] ?? null,
    percentile: a[9] ?? null,
    direction: a[10] ?? null,
    lowConfidence: a[11] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPeersDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    available: a[0] ?? null,
    reason: a[1] ?? null,
    computedDate: a[2] ?? null,
    windowDays: a[3] ?? null,
    segment: a[4] ?? null,
    segmentValue: a[5] ?? null,
    segmentFallback: a[6] ?? null,
    comparisons: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPeerComparison))(a[7] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPinRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    transactions: a[1] ?? null,
    pinned: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPinsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    transactions: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionPoint(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    start: a[0] ?? null,
    median: a[1] ?? null,
    count: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    bucket: a[0] ?? null,
    series: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionSeries))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionSeries(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    points: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionPoint))(a[1] ?? null),
    latest: a[2] ?? null,
    previousMedian: a[3] ?? null,
    change: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalReplayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    caseId: a[1] ?? null,
    name: a[2] ?? null,
    days: a[3] ?? null,
    merge: a[4] ?? null,
    filter: a[5] ?? null,
    limitKmh: a[6] ?? null,
    minimumKilometres: a[7] ?? null,
    impossibleOnly: a[8] ?? null,
    showAll: a[9] ?? null,
    lens: a[10] ?? null,
    createdUser: a[11] ?? null,
    createdDate: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalReplayRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    name: a[1] ?? null,
    days: a[2] ?? null,
    merge: a[3] ?? null,
    filter: a[4] ?? null,
    limitKmh: a[5] ?? null,
    minimumKilometres: a[6] ?? null,
    impossibleOnly: a[7] ?? null,
    showAll: a[8] ?? null,
    lens: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalReplaysDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    replays: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalReplayDto))(a[0] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    lens: a[3] ?? null,
    from: a[4] ?? null,
    to: a[5] ?? null,
    limit: a[6] ?? null,
    activationsOnly: a[7] ?? null,
    responseElevation: a[8] ?? null,
    caseId: a[9] ?? null,
    pinnedOnly: a[10] ?? null,
    merge: a[11] ?? null,
    filter: a[12] ?? null,
    archiveIds: a[13] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalSummary(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    count: a[0] ?? null,
    first: a[1] ?? null,
    last: a[2] ?? null,
    activeDays: a[3] ?? null,
    activations: a[4] ?? null,
    activationRows: a[5] ?? null,
    maxElevation: a[6] ?? null,
    fields: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldSummary))(a[7] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalSvirfdDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    ip: a[1] ?? null,
    storedJson: a[2] ?? null,
    storedAt: a[3] ?? null,
    fresh: d_Jube_Dto_Query_Svirfd_SvirfdLookupDto(a[4] ?? null),
    drift: ((v) => many(v, d_Jube_Dto_Query_Svirfd_SvirfdDriftItemDto))(a[5] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalSvirfdRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    id: a[1] ?? null,
    field: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    previous: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagSetDto))(a[0] ?? null),
    current: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagSetDto))(a[1] ?? null),
    skipped: a[2] ?? null,
    locked: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    caseWorkflowGuid: a[1] ?? null,
    kindId: a[2] ?? null,
    stateId: a[3] ?? null,
    key: a[4] ?? null,
    value: a[5] ?? null,
    add: a[6] ?? null,
    remove: a[7] ?? null,
    undoOf: a[8] ?? null,
    total: a[9] ?? null,
    processed: a[10] ?? null,
    changed: a[11] ?? null,
    skipped: a[12] ?? null,
    locked: a[13] ?? null,
    error: a[14] ?? null,
    canUndo: a[15] ?? null,
    createdDate: a[16] ?? null,
    startedDate: a[17] ?? null,
    finishedDate: a[18] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobPreviewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    matching: a[0] ?? null,
    limit: a[1] ?? null,
    tooMany: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobPreviewRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    from: a[3] ?? null,
    to: a[4] ?? null,
    activationsOnly: a[5] ?? null,
    responseElevation: a[6] ?? null,
    merge: a[7] ?? null,
    filter: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    from: a[3] ?? null,
    to: a[4] ?? null,
    activationsOnly: a[5] ?? null,
    responseElevation: a[6] ?? null,
    merge: a[7] ?? null,
    filter: a[8] ?? null,
    add: a[9] ?? null,
    remove: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagOptionsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    tag: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    transactions: a[1] ?? null,
    add: a[2] ?? null,
    remove: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagRestoreRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    sets: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagSetDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagSetDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    transaction: a[0] ?? null,
    tag: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTrackDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    meta: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTrackMetaDto(a[0] ?? null),
    summary: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTravelSummaryDto(a[1] ?? null),
    points: ((v) => rows(v, null))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTrackMetaDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    value: a[1] ?? null,
    from: a[2] ?? null,
    to: a[3] ?? null,
    total: a[4] ?? null,
    matched: a[5] ?? null,
    located: a[6] ?? null,
    unlocated: a[7] ?? null,
    limit: a[8] ?? null,
    truncated: a[9] ?? null,
    location: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalLocationDto(a[10] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTrackRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    from: a[3] ?? null,
    to: a[4] ?? null,
    activationsOnly: a[5] ?? null,
    responseElevation: a[6] ?? null,
    merge: a[7] ?? null,
    filter: a[8] ?? null,
    summaryOnly: a[9] ?? null,
    caseId: a[10] ?? null,
    includeUnmatched: a[11] ?? null,
    limitKmh: a[12] ?? null,
    minimumKilometres: a[13] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionActivationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    forced: a[1] ?? null,
    shadow: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionChartRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionRequestDto(a[0] ?? null),
    adaptation: a[1] ?? null,
    sourceId: a[2] ?? null,
    dark: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    referenceDate: a[2] ?? null,
    createdDate: a[3] ?? null,
    responseElevation: a[4] ?? null,
    responseElevationName: a[5] ?? null,
    hold: d_Jube_Dto_Hold_ResponseHold(a[6] ?? null),
    entryKeyValue: a[7] ?? null,
    modelName: a[8] ?? null,
    tags: a[9] ?? null,
    activations: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionActivationDto))(a[10] ?? null),
    values: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionValueDto))(a[11] ?? null),
    keys: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionKeyDto))(a[12] ?? null),
    adaptations: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationDto))(a[13] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    value: a[1] ?? null,
    drill: a[2] ?? null,
    payloadKey: a[3] ?? null,
    dataTypeId: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    id: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    group: a[0] ?? null,
    name: a[1] ?? null,
    value: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTravelLegDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    lane: a[0] ?? null,
    fromTransaction: a[1] ?? null,
    toTransaction: a[2] ?? null,
    fromDate: a[3] ?? null,
    toDate: a[4] ?? null,
    kilometres: a[5] ?? null,
    hours: a[6] ?? null,
    speedKmh: a[7] ?? null,
    impossible: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTravelSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    legs: a[0] ?? null,
    impossible: a[1] ?? null,
    limitKmh: a[2] ?? null,
    minimumKilometres: a[3] ?? null,
    worst: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTravelLegDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalVelocityReport(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hourByWeekday: a[0] ?? null,
    bursts: ((v) => many(v, d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalBurst))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_CaseNoteByCaseKeyValue_CaseNoteByCaseKeyValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    createdDate: a[2] ?? null,
    createdUser: a[3] ?? null,
    note: a[4] ?? null,
    actionId: a[5] ?? null,
    action: a[6] ?? null,
    priorityId: a[7] ?? null,
    priority: a[8] ?? null,
    sourceId: a[9] ?? null,
    kindId: a[10] ?? null,
    isFinding: a[11] ?? null,
    version: a[12] ?? null,
    supersedesNoteId: a[13] ?? null,
    files: ((v) => many(v, d_Jube_Dto_Repository_CaseFile_CaseFileDto))(a[14] ?? null),
    askJoobyConversationId: a[15] ?? null,
    fixedUser: a[16] ?? null,
    fixedDate: a[17] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchAttentionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    needed: a[0] ?? null,
    reasons: ((v) => many(v, d_Jube_Dto_Query_CaseSearch_CaseSearchAttentionReasonDto))(a[1] ?? null),
    lastViewedDate: a[2] ?? null,
    changesSince: a[3] ?? null,
    priorityRise: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchAttentionReasonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    text: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    label: a[1] ?? null,
    kindId: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchCountDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    key: a[1] ?? null,
    name: a[2] ?? null,
    count: a[3] ?? null,
    mine: a[4] ?? null,
    failed: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchPageDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    total: a[0] ?? null,
    take: a[1] ?? null,
    skip: a[2] ?? null,
    sort: a[3] ?? null,
    generatedAt: a[4] ?? null,
    rows: ((v) => many(v, d_Jube_Dto_Query_CaseSearch_CaseSearchRowDto))(a[5] ?? null),
    columns: ((v) => many(v, d_Jube_Dto_Query_CaseSearch_CaseSearchColumnDto))(a[6] ?? null),
    filterSorted: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    view: a[1] ?? null,
    caseWorkflowFilterGuid: a[2] ?? null,
    caseSearchFilterGuid: a[3] ?? null,
    sessionGuid: a[4] ?? null,
    sort: a[5] ?? null,
    take: a[6] ?? null,
    skip: a[7] ?? null,
    caseKeyValue: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchRiskMatrixCellDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    likelihoodBand: a[0] ?? null,
    impact: a[1] ?? null,
    cases: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchRiskMatrixChartRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Query_CaseSearch_CaseSearchRequestDto(a[0] ?? null),
    dark: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchRiskMatrixDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    total: a[0] ?? null,
    cells: ((v) => many(v, d_Jube_Dto_Query_CaseSearch_CaseSearchRiskMatrixCellDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchRiskSnapshotDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    assessed: a[0] ?? null,
    sequence: a[1] ?? null,
    lane: a[2] ?? null,
    laneName: a[3] ?? null,
    laneReason: a[4] ?? null,
    likelihood: a[5] ?? null,
    likelihoodBand: a[6] ?? null,
    likelihoodBandName: a[7] ?? null,
    impact: a[8] ?? null,
    impactName: a[9] ?? null,
    priority: a[10] ?? null,
    expectedHarm: a[11] ?? null,
    method: a[12] ?? null,
    evidenceCount: a[13] ?? null,
    nextDeadline: a[14] ?? null,
    deadlineBreached: a[15] ?? null,
    topDriver: a[16] ?? null,
    topDriverFamily: a[17] ?? null,
    assessedDate: a[18] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseKey: a[1] ?? null,
    caseKeyValue: a[2] ?? null,
    createdDate: a[3] ?? null,
    ageMinutes: a[4] ?? null,
    caseWorkflowGuid: a[5] ?? null,
    caseWorkflowName: a[6] ?? null,
    caseWorkflowStatusGuid: a[7] ?? null,
    statusName: a[8] ?? null,
    foreColor: a[9] ?? null,
    backColor: a[10] ?? null,
    statusEnteredDate: a[11] ?? null,
    locked: a[12] ?? null,
    lockedUser: a[13] ?? null,
    mine: a[14] ?? null,
    closedStatusId: a[15] ?? null,
    diary: a[16] ?? null,
    diaryDate: a[17] ?? null,
    diaryTypeId: a[18] ?? null,
    diaryType: a[19] ?? null,
    qaSample: a[20] ?? null,
    value: a[21] ?? null,
    risk: d_Jube_Dto_Query_CaseSearch_CaseSearchRiskSnapshotDto(a[22] ?? null),
    attention: d_Jube_Dto_Query_CaseSearch_CaseSearchAttentionDto(a[23] ?? null),
    serviceLevel: d_Jube_Dto_Query_CaseSearch_CaseSearchServiceLevelDto(a[24] ?? null),
    firstViewedDate: a[25] ?? null,
    firstViewedBy: a[26] ?? null,
    firstOwnedDate: a[27] ?? null,
    firstOwnedBy: a[28] ?? null,
    checklistOpen: a[29] ?? null,
    checklistBreached: a[30] ?? null,
    lastEventTypeId: a[31] ?? null,
    lastEventUser: a[32] ?? null,
    lastEventDate: a[33] ?? null,
    columnValues: a[34] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchServiceLevelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    state: a[0] ?? null,
    stateName: a[1] ?? null,
    worst: d_Jube_Dto_Query_CaseSearch_CaseSearchServiceLevelMeasureDto(a[2] ?? null),
    measures: ((v) => many(v, d_Jube_Dto_Query_CaseSearch_CaseSearchServiceLevelMeasureDto))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchServiceLevelMeasureDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dimension: a[0] ?? null,
    dimensionName: a[1] ?? null,
    state: a[2] ?? null,
    stateName: a[3] ?? null,
    dueDate: a[4] ?? null,
    elapsedFraction: a[5] ?? null,
    actualMinutes: a[6] ?? null,
    targetMinutes: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchSkimDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    case: d_Jube_Dto_Query_CaseSearch_CaseSearchRowDto(a[0] ?? null),
    nextCaseIds: a[1] ?? null,
    remaining: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSearch_CaseSearchWorkflowChoiceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    name: a[1] ?? null,
    modelName: a[2] ?? null,
    modelGuid: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    built: a[0] ?? null,
    checkedDate: a[1] ?? null,
    similar: a[2] ?? null,
    closed: a[3] ?? null,
    confirmed: a[4] ?? null,
    open: a[5] ?? null,
    enoughToJudge: a[6] ?? null,
    neighbours: ((v) => many(v, d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityNeighbourDto))(a[7] ?? null),
    enabled: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityNeighbourDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseKey: a[1] ?? null,
    caseKeyValue: a[2] ?? null,
    status: a[3] ?? null,
    closedStatusId: a[4] ?? null,
    outcomeId: a[5] ?? null,
    createdDate: a[6] ?? null,
    closedDate: a[7] ?? null,
    bandId: a[8] ?? null,
    score: a[9] ?? null,
    linked: a[10] ?? null,
    reasons: ((v) => many(v, d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityReasonDto))(a[11] ?? null),
  }
}

function d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityReasonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryChecklistSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    required: a[0] ?? null,
    done: a[1] ?? null,
    open: a[2] ?? null,
    breached: a[3] ?? null,
    nextDueDate: a[4] ?? null,
    complete: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryContributionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    family: a[0] ?? null,
    label: a[1] ?? null,
    source: a[2] ?? null,
    confirmed: a[3] ?? null,
    closed: a[4] ?? null,
    precision: a[5] ?? null,
    logLikelihoodRatio: a[6] ?? null,
    decay: a[7] ?? null,
    weight: a[8] ?? null,
    logOdds: a[9] ?? null,
    sharesInputs: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryDeltaDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    firstLook: a[0] ?? null,
    lastViewedDate: a[1] ?? null,
    priorityThen: a[2] ?? null,
    priorityNow: a[3] ?? null,
    changes: ((v) => many(v, d_Jube_Dto_Query_CaseSummary_CaseSummaryEventSummaryDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    case: d_Jube_Dto_Query_CaseSearch_CaseSearchRowDto(a[0] ?? null),
    contributions: ((v) => many(v, d_Jube_Dto_Query_CaseSummary_CaseSummaryContributionDto))(a[1] ?? null),
    baseRate: a[2] ?? null,
    impact: d_Jube_Dto_Query_CaseSummary_CaseSummaryImpactComponentsDto(a[3] ?? null),
    riskHistory: ((v) => many(v, d_Jube_Dto_Query_CaseSummary_CaseSummaryRiskHistoryItemDto))(a[4] ?? null),
    stays: ((v) => many(v, d_Jube_Dto_Query_CaseSummary_CaseSummaryStayDto))(a[5] ?? null),
    recentEvents: ((v) => many(v, d_Jube_Dto_Query_CaseSummary_CaseSummaryEventSummaryDto))(a[6] ?? null),
    notes: ((v) => many(v, d_Jube_Dto_Query_CaseSummary_CaseSummaryNoteSummaryDto))(a[7] ?? null),
    research: ((v) => many(v, d_Jube_Dto_Repository_CaseResearch_CaseResearchDto))(a[8] ?? null),
    keyHistory: d_Jube_Dto_Query_CaseSummary_CaseSummaryKeyHistoryDto(a[9] ?? null),
    checklist: d_Jube_Dto_Query_CaseSummary_CaseSummaryChecklistSummaryDto(a[10] ?? null),
    since: d_Jube_Dto_Query_CaseSummary_CaseSummaryDeltaDto(a[11] ?? null),
    narrative: d_Jube_Dto_Query_CaseSummary_CaseSummaryNarrativeSummaryDto(a[12] ?? null),
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryEventSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    eventTypeId: a[0] ?? null,
    eventType: a[1] ?? null,
    user: a[2] ?? null,
    date: a[3] ?? null,
    before: a[4] ?? null,
    after: a[5] ?? null,
    new: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryImpactComponentsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    typologySeverity: a[0] ?? null,
    moneyBand: a[1] ?? null,
    value: a[2] ?? null,
    exposureUplift: a[3] ?? null,
    breadthUplift: a[4] ?? null,
    floor: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryKeyHistoryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    closed: a[0] ?? null,
    confirmed: a[1] ?? null,
    newestClosedDate: a[2] ?? null,
    otherOpenCases: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryNarrativeSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    text: a[0] ?? null,
    version: a[1] ?? null,
    date: a[2] ?? null,
    fixed: a[3] ?? null,
    fixedUser: a[4] ?? null,
    sourceId: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryNoteSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    note: a[0] ?? null,
    user: a[1] ?? null,
    date: a[2] ?? null,
    files: ((v) => many(v, d_Jube_Dto_Repository_CaseFile_CaseFileDto))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryRiskHistoryItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sequence: a[0] ?? null,
    createdDate: a[1] ?? null,
    trigger: a[2] ?? null,
    lane: a[3] ?? null,
    likelihood: a[4] ?? null,
    impact: a[5] ?? null,
    priority: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryStayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowStatusGuid: a[0] ?? null,
    statusName: a[1] ?? null,
    enterReason: a[2] ?? null,
    enteredDate: a[3] ?? null,
    enteredUser: a[4] ?? null,
    exitedDate: a[5] ?? null,
    exitReason: a[6] ?? null,
    minutes: a[7] ?? null,
    maxMinutes: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSummary_CaseSummaryWaterfallRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    dark: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionAnalystWorkloadDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    user: a[0] ?? null,
    holding: a[1] ?? null,
    oldestHoldMinutes: a[2] ?? null,
    taken: a[3] ?? null,
    peeks: a[4] ?? null,
    closed: a[5] ?? null,
    medianResolutionMinutes: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionBreakLockDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    reason: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    from: a[1] ?? null,
    to: a[2] ?? null,
    unassigned: a[3] ?? null,
    held: a[4] ?? null,
    analysts: ((v) => many(v, d_Jube_Dto_Query_CaseSupervision_CaseSupervisionAnalystWorkloadDto))(a[5] ?? null),
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionLegalHoldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    hold: a[1] ?? null,
    reason: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionLegalHoldStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hold: a[0] ?? null,
    reason: a[1] ?? null,
    user: a[2] ?? null,
    date: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionReassignDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    toUser: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionStuckLockDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseKey: a[1] ?? null,
    caseKeyValue: a[2] ?? null,
    statusName: a[3] ?? null,
    lockedUser: a[4] ?? null,
    lockedDate: a[5] ?? null,
    lastActivityDate: a[6] ?? null,
    idleMinutes: a[7] ?? null,
    priority: a[8] ?? null,
    lane: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionStuckLocksRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    idleMinutes: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionTakeOverDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    reason: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSupervision_CaseSupervisionTakeOverResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    previousHolder: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesInForceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    isRule: a[1] ?? null,
    overrideKey: a[2] ?? null,
    overrideKeyValue: a[3] ?? null,
    entityAnalysisModelName: a[4] ?? null,
    ruleName: a[5] ?? null,
    overrideKindId: a[6] ?? null,
    expiryDate: a[7] ?? null,
    createdUser: a[8] ?? null,
    createdDate: a[9] ?? null,
    originCaseId: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    isCaseKey: a[1] ?? null,
    enabled: a[2] ?? null,
    reason: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesLaneCountDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    laneKey: a[0] ?? null,
    laneValue: a[1] ?? null,
    count: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesReasonDraftDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    reason: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    merge: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesTransactionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    archiveId: a[0] ?? null,
    referenceDate: a[1] ?? null,
    responseElevation: a[2] ?? null,
    activationCount: a[3] ?? null,
    activations: a[4] ?? null,
    laneKey: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    count: a[1] ?? null,
    firstSeenDate: a[2] ?? null,
    lastSeenDate: a[3] ?? null,
    lanes: ((v) => many(v, d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesLaneCountDto))(a[4] ?? null),
    widerCountStateId: a[5] ?? null,
    widerTransactions: a[6] ?? null,
    widerKeys: a[7] ?? null,
    widerCapped: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionDispatchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    sourceKindId: a[2] ?? null,
    sourceName: a[3] ?? null,
    channelId: a[4] ?? null,
    modeId: a[5] ?? null,
    destination: a[6] ?? null,
    subject: a[7] ?? null,
    body: a[8] ?? null,
    outcomeId: a[9] ?? null,
    detail: a[10] ?? null,
    responseStatus: a[11] ?? null,
    correlationId: a[12] ?? null,
    rows: a[13] ?? null,
    createdUser: a[14] ?? null,
    createdDate: a[15] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionDispatchesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseWorkflowDisplayId: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormEntriesRenderDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormEntryValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    value: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormEntryViewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    formName: a[2] ?? null,
    createdUser: a[3] ?? null,
    createdDate: a[4] ?? null,
    html: a[5] ?? null,
    otherValues: ((v) => many(v, d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormEntryValueDto))(a[6] ?? null),
    error: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    kind: a[1] ?? null,
    options: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormRenderDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseWorkflowFormId: a[1] ?? null,
    values: a[2] ?? null,
    readOnly: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormRenderResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    html: a[0] ?? null,
    visibleFields: a[1] ?? null,
    fields: ((v) => many(v, d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormFieldDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionSqlColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    dataType: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionSqlTestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sql: a[0] ?? null,
    caseId: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionSqlTestResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ok: a[0] ?? null,
    error: a[1] ?? null,
    columns: ((v) => many(v, d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionSqlColumnDto))(a[2] ?? null),
    rows: ((v) => rows(v, null))(a[3] ?? null),
    rowCount: a[4] ?? null,
    truncated: a[5] ?? null,
    milliseconds: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowFormEntryByCaseKeyValue_CaseWorkflowFormEntryByCaseKeyValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    createdDate: a[2] ?? null,
    createdUser: a[3] ?? null,
    responseStatusId: a[4] ?? null,
    name: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowMacroExecution_CaseWorkflowMacroExecutionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseWorkflowMacroId: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_CaseWorkflowRiskSummary_CaseWorkflowRiskSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    learningGapId: a[1] ?? null,
    settings: ((v) => many(v, d_Jube_Dto_Query_CaseWorkflowRiskSummary_CaseWorkflowRiskSummarySettingDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_CaseWorkflowRiskSummary_CaseWorkflowRiskSummarySettingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    settingId: a[0] ?? null,
    value: a[1] ?? null,
    environmentDefault: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Completions_CompletionsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    name: a[1] ?? null,
    meta: a[2] ?? null,
    score: a[3] ?? null,
    dataType: a[4] ?? null,
    group: a[5] ?? null,
    field: a[6] ?? null,
    xPath: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelActivationRuleOverrideQuery_EntityAnalysisModelActivationRuleOverrideQueryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    hasOverride: a[1] ?? null,
    entityAnalysisModelActivationRuleOverrideId: a[2] ?? null,
    entityAnalysisModelGuid: a[3] ?? null,
    enableForce: a[4] ?? null,
    overrideKind: a[5] ?? null,
    deleteExpiryDate: a[6] ?? null,
    overrideId: a[7] ?? null,
    pendingRemoval: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestExplainRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestRequestDto(a[0] ?? null),
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestExplanationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    entryKeyValue: a[2] ?? null,
    referenceDate: a[3] ?? null,
    tags: a[4] ?? null,
    passedFilter: a[5] ?? null,
    filterError: a[6] ?? null,
    fired: a[7] ?? null,
    ruleError: a[8] ?? null,
    positive: a[9] ?? null,
    values: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestValueDto))(a[10] ?? null),
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[11] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestFieldsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    filterFields: ((v) => many(v, d_Jube_Dto_Filter_FilterFieldDto))(a[0] ?? null),
    classFields: ((v) => many(v, d_Jube_Dto_Filter_FilterFieldDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    entityAnalysisModelId: a[2] ?? null,
    ruleType: a[3] ?? null,
    ruleId: a[4] ?? null,
    status: a[5] ?? null,
    progress: a[6] ?? null,
    scanned: a[7] ?? null,
    evaluated: a[8] ?? null,
    createdDate: a[9] ?? null,
    createdUser: a[10] ?? null,
    startedDate: a[11] ?? null,
    completedDate: a[12] ?? null,
    error: a[13] ?? null,
    request: d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestRequestDto(a[14] ?? null),
    fired: a[15] ?? null,
    positives: a[16] ?? null,
    truePositives: a[17] ?? null,
    falsePositives: a[18] ?? null,
    falseNegatives: a[19] ?? null,
    trueNegatives: a[20] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    ruleType: a[1] ?? null,
    ruleId: a[2] ?? null,
    ruleText: a[3] ?? null,
    filterJson: a[4] ?? null,
    filterRuleText: a[5] ?? null,
    classJson: a[6] ?? null,
    from: a[7] ?? null,
    to: a[8] ?? null,
    limit: a[9] ?? null,
    sampleSize: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    scanned: a[1] ?? null,
    filteredOut: a[2] ?? null,
    filterErrors: a[3] ?? null,
    evaluated: a[4] ?? null,
    limitReached: a[5] ?? null,
    earliestReferenceDate: a[6] ?? null,
    latestReferenceDate: a[7] ?? null,
    fired: a[8] ?? null,
    notFired: a[9] ?? null,
    runtimeErrors: a[10] ?? null,
    aborted: a[11] ?? null,
    abortReason: a[12] ?? null,
    classDefined: a[13] ?? null,
    positives: a[14] ?? null,
    truePositives: a[15] ?? null,
    falsePositives: a[16] ?? null,
    falseNegatives: a[17] ?? null,
    trueNegatives: a[18] ?? null,
    durationMicroseconds: a[19] ?? null,
    tagsInSample: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTagCountDto))(a[20] ?? null),
    truePositiveSamples: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSampleDto))(a[21] ?? null),
    falsePositiveSamples: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSampleDto))(a[22] ?? null),
    falseNegativeSamples: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSampleDto))(a[23] ?? null),
    errorSamples: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSampleDto))(a[24] ?? null),
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[25] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSampleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelInstanceEntryGuid: a[0] ?? null,
    entryKeyValue: a[1] ?? null,
    referenceDate: a[2] ?? null,
    fired: a[3] ?? null,
    positive: a[4] ?? null,
    error: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSubmitRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestRequestDto(a[0] ?? null),
    windowInterval: a[1] ?? null,
    windowValue: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSubmitResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    instance: d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestInstanceDto(a[1] ?? null),
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTagCountDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    count: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTuneRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestRequestDto(a[0] ?? null),
    placeholder: a[1] ?? null,
    candidates: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTuneResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    variants: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTuneVariantDto))(a[1] ?? null),
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTuneVariantDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    evaluated: a[1] ?? null,
    fired: a[2] ?? null,
    runtimeErrors: a[3] ?? null,
    truePositives: a[4] ?? null,
    falsePositives: a[5] ?? null,
    falseNegatives: a[6] ?? null,
    trueNegatives: a[7] ?? null,
    precision: a[8] ?? null,
    recall: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    value: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dependent: d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyEntityDto(a[0] ?? null),
    target: d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyEntityDto(a[1] ?? null),
    dependencyKind: a[2] ?? null,
    name: a[3] ?? null,
    line: a[4] ?? null,
    depth: a[5] ?? null,
    via: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyEntityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    id: a[1] ?? null,
    name: a[2] ?? null,
    active: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyImpactDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entity: d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyEntityDto(a[0] ?? null),
    dependents: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyDto))(a[1] ?? null),
    directDependents: a[2] ?? null,
    deleteBlocked: a[3] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyIssuesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dangling: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyDto))(a[0] ?? null),
    onInactiveTargets: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyDto))(a[1] ?? null),
    unreferenced: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyEntityDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyListDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entity: d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyEntityDto(a[0] ?? null),
    dependencies: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyDto))(a[1] ?? null),
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelHistorySimulation_EntityAnalysisModelHistorySimulationAbstractionResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    simulated: a[0] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[1] ?? null),
    cacheBacked: a[2] ?? null,
    searchKey: a[3] ?? null,
    searchKeyValue: a[4] ?? null,
    fetchLimit: a[5] ?? null,
    documentsFetched: a[6] ?? null,
    fetchLimitReached: a[7] ?? null,
    documentsEvaluated: a[8] ?? null,
    matched: a[9] ?? null,
    inWindow: a[10] ?? null,
    windowFrom: a[11] ?? null,
    windowTo: a[12] ?? null,
    windowShortenedBySearchKey: a[13] ?? null,
    value: a[14] ?? null,
    sample: ((v) => rows(v, null))(a[15] ?? null),
    runtimeError: a[16] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelHistorySimulation_EntityAnalysisModelHistorySimulationTtlCounterValueResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    read: a[0] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[1] ?? null),
    name: a[2] ?? null,
    dataName: a[3] ?? null,
    dataValue: a[4] ?? null,
    onlineAggregation: a[5] ?? null,
    windowFrom: a[6] ?? null,
    value: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityCheckDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    title: a[1] ?? null,
    severity: a[2] ?? null,
    category: a[3] ?? null,
    entityKind: a[4] ?? null,
    entityId: a[5] ?? null,
    entityName: a[6] ?? null,
    message: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineInstanceStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: a[0] ?? null,
    started: a[1] ?? null,
    capturedDate: a[2] ?? null,
    loaded: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineLoadedCountDto))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineLoadedCountDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    count: a[1] ?? null,
    entities: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineLoadedEntityDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineLoadedEntityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    guid: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: a[0] ?? null,
    heartbeatDate: a[1] ?? null,
    synchronisedDate: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    source: a[0] ?? null,
    nodes: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineNodeDto))(a[1] ?? null),
    instances: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineInstanceStateDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    nodes: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphNodeDto))(a[0] ?? null),
    edges: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphEdgeDto))(a[1] ?? null),
    truncated: a[2] ?? null,
    maxNodes: a[3] ?? null,
    focus: a[4] ?? null,
    collapseAbove: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphEdgeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    from: a[0] ?? null,
    to: a[1] ?? null,
    label: a[2] ?? null,
    dashed: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    label: a[1] ?? null,
    kind: a[2] ?? null,
    active: a[3] ?? null,
    detail: a[4] ?? null,
    errors: a[5] ?? null,
    warnings: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    active: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityReportDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    modelName: a[1] ?? null,
    checkedDate: a[2] ?? null,
    engineSource: a[3] ?? null,
    errors: a[4] ?? null,
    warnings: a[5] ?? null,
    infos: a[6] ?? null,
    checks: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityCheckDto))(a[7] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    source: a[1] ?? null,
    referenceDate: a[2] ?? null,
    entryId: a[3] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[4] ?? null,
    values: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextValueDto))(a[5] ?? null),
    stages: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextStageDto))(a[6] ?? null),
    errors: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextFromArchiveDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextFromRequestJsonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    requestJson: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextOverlayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    context: d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextDto(a[0] ?? null),
    values: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextStageDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    stage: a[0] ?? null,
    status: a[1] ?? null,
    note: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    group: a[1] ?? null,
    dataType: a[2] ?? null,
    value: a[3] ?? null,
    origin: a[4] ?? null,
    note: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    name: a[1] ?? null,
    contentType: a[2] ?? null,
    path: a[3] ?? null,
    body: a[4] ?? null,
    couldNotPlace: a[5] ?? null,
    maximumRequestBytes: a[6] ?? null,
    enableProxy: a[7] ?? null,
    proxyStub: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleRelayHeaderDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    value: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleRelayRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    body: a[0] ?? null,
    async: a[1] ?? null,
    idempotencyKey: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleRelayResponseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    url: a[0] ?? null,
    statusCode: a[1] ?? null,
    reasonPhrase: a[2] ?? null,
    failureId: a[3] ?? null,
    elapsedMilliseconds: a[4] ?? null,
    sizeBytes: a[5] ?? null,
    truncated: a[6] ?? null,
    headers: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleRelayHeaderDto))(a[7] ?? null),
    body: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelNumericRequestXPathNames_EntityAnalysisModelNumericRequestXPathNamesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    dataTypeId: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelOverrideQuery_EntityAnalysisModelOverrideQueryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    hasOverride: a[2] ?? null,
    overrideKind: a[3] ?? null,
    deleteExpiryDate: a[4] ?? null,
    overrideId: a[5] ?? null,
    pendingRemoval: a[6] ?? null,
    entityAnalysisModelId: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelOverrideQuery_EntityAnalysisModelOverrideQueryKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    overrideKey: a[0] ?? null,
    enabledOnModels: a[1] ?? null,
    values: a[2] ?? null,
    overrides: a[3] ?? null,
    forced: a[4] ?? null,
    activationRules: a[5] ?? null,
    allActivationRules: a[6] ?? null,
    nextExpiryDate: a[7] ?? null,
    lastCreatedDate: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelOverrideQuery_EntityAnalysisModelOverrideQueryValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    overrideKeyValue: a[0] ?? null,
    name: a[1] ?? null,
    entityAnalysisModelGuid: a[2] ?? null,
    overrideKind: a[3] ?? null,
    createdUser: a[4] ?? null,
    createdDate: a[5] ?? null,
    deleteExpiryDate: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelSample_EntityAnalysisModelSampleOptionsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    dateFrom: a[1] ?? null,
    dateTo: a[2] ?? null,
    sample: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelSynchronisationNodeStatusEntries_EntityAnalysisModelSynchronisationNodeStatusEntriesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    synchronisationPending: a[0] ?? null,
    instanceAvailable: a[1] ?? null,
    instance: a[2] ?? null,
    synchronisedDate: a[3] ?? null,
    heartbeatDate: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelTimeWindow_EntityAnalysisModelTimeWindowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    kind: a[1] ?? null,
    interval: a[2] ?? null,
    intervalName: a[3] ?? null,
    value: a[4] ?? null,
    from: a[5] ?? null,
    to: a[6] ?? null,
    lengthSeconds: a[7] ?? null,
    searchKeyShortensTheWindow: a[8] ?? null,
    liveForever: a[9] ?? null,
    note: a[10] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[11] ?? null),
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelTimeWindow_EntityAnalysisModelTimeWindowIntervalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisModelTimeWindow_EntityAnalysisModelTimeWindowKindDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    intervals: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelTimeWindow_EntityAnalysisModelTimeWindowIntervalDto))(a[1] ?? null),
    arithmetic: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataType_EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    dataTypeId: a[1] ?? null,
    searchKey: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveNarrative_ExhaustiveNarrativeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    holistic: a[0] ?? null,
    groups: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceConfusion_ExhaustiveSearchInstancePromotedTrialInstanceConfusionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    score: a[1] ?? null,
    falsePositive: a[2] ?? null,
    truePositive: a[3] ?? null,
    falseNegative: a[4] ?? null,
    trueNegative: a[5] ?? null,
    tableTotal: a[6] ?? null,
    positiveRowTotal: a[7] ?? null,
    positiveColumnTotal: a[8] ?? null,
    negativeRowTotal: a[9] ?? null,
    negativeColumnTotal: a[10] ?? null,
    positiveRowTableTotal: a[11] ?? null,
    positiveColumnTableTotal: a[12] ?? null,
    negativeRowTableTotal: a[13] ?? null,
    negativeColumnTableTotal: a[14] ?? null,
    truePositiveRowTotal: a[15] ?? null,
    truePositiveColumnTotal: a[16] ?? null,
    truePositiveTableTotal: a[17] ?? null,
    falsePositiveRowTotal: a[18] ?? null,
    falsePositiveColumnTotal: a[19] ?? null,
    falsePositiveTableTotal: a[20] ?? null,
    falseNegativeRowTotal: a[21] ?? null,
    falseNegativeColumnTotal: a[22] ?? null,
    falseNegativeTableTotal: a[23] ?? null,
    trueNegativeRowTotal: a[24] ?? null,
    trueNegativeColumnTotal: a[25] ?? null,
    trueNegativeTableTotal: a[26] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogram_ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    bin: a[0] ?? null,
    frequency: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceLearningCurve_ExhaustiveSearchInstancePromotedTrialInstanceLearningCurveDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    score: a[0] ?? null,
    createdDate: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstancePredictedActual_ExhaustiveSearchInstancePromotedTrialInstancePredictedActualDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    predicted: a[0] ?? null,
    actual: a[1] ?? null,
    error: a[2] ?? null,
    value: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceQuery_ExhaustiveSearchInstancePromotedTrialInstanceQueryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    exhaustiveSearchInstanceTrialInstanceId: a[1] ?? null,
    active: a[2] ?? null,
    score: a[3] ?? null,
    topologyComplexity: a[4] ?? null,
    kind: a[5] ?? null,
    json: a[6] ?? null,
    createdDate: a[7] ?? null,
    calibrationMethod: a[8] ?? null,
    calibrationInput: a[9] ?? null,
    calibrationSlope: a[10] ?? null,
    calibrationIntercept: a[11] ?? null,
    calibrationEpsilon: a[12] ?? null,
    trainingPrior: a[13] ?? null,
    calibrationPrior: a[14] ?? null,
    baseRate: a[15] ?? null,
    baseRateSource: a[16] ?? null,
    calibrationSampleSize: a[17] ?? null,
    calibrationStatus: a[18] ?? null,
    calibrationReason: a[19] ?? null,
    calibrationQualityJson: a[20] ?? null,
    calibrationParametersJson: a[21] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ExhaustiveSearchInstancePromotedTrialInstanceRocDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    score: a[1] ?? null,
    fpr: a[2] ?? null,
    tpr: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    variableMean: a[2] ?? null,
    variableStandardDeviation: a[3] ?? null,
    variableMaximum: a[4] ?? null,
    variableMinimum: a[5] ?? null,
    prescriptionMean: a[6] ?? null,
    prescriptionStandardDeviation: a[7] ?? null,
    prescriptionMaximum: a[8] ?? null,
    prescriptionMinimum: a[9] ?? null,
    sensitivity: a[10] ?? null,
    positive: a[11] ?? null,
    promotedTrialInstanceVariableId: a[12] ?? null,
    histogramValues: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionHistogramValueDto))(a[13] ?? null),
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionHistogramValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    frequency: a[0] ?? null,
    bin: a[1] ?? null,
    binEnd: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstancePromotionHistory_ExhaustiveSearchInstancePromotionHistoryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    exhaustiveSearchInstanceTrialInstanceId: a[1] ?? null,
    score: a[2] ?? null,
    topologyComplexity: a[3] ?? null,
    createdDate: a[4] ?? null,
    active: a[5] ?? null,
    trialInstances: a[6] ?? null,
    trialInstancesToDate: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceListQuery_ExhaustiveSearchInstanceTrialInstanceListQueryDetailDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    kind: a[1] ?? null,
    score: a[2] ?? null,
    hasDiagram: a[3] ?? null,
    evidence: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceListQuery_ExhaustiveSearchInstanceTrialInstanceListQueryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    kind: a[2] ?? null,
    score: a[3] ?? null,
    promoted: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceVariable_ExhaustiveSearchInstanceTrialInstanceVariableDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    mean: a[2] ?? null,
    maximum: a[3] ?? null,
    minimum: a[4] ?? null,
    standardDeviation: a[5] ?? null,
    normalisationTypeId: a[6] ?? null,
    emptyRange: a[7] ?? null,
    variableSequence: a[8] ?? null,
    processingTypeId: a[9] ?? null,
    categoricalSourceName: a[10] ?? null,
    categoricalKind: a[11] ?? null,
    categoricalLevel: a[12] ?? null,
    categoricalReferenceLabel: a[13] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceVariableVariance_ExhaustiveSearchInstanceTrialInstanceVariableVarianceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    correlation: a[1] ?? null,
    correlationAbsRank: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceVariableDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    mean: a[1] ?? null,
    standardDeviation: a[2] ?? null,
    name: a[3] ?? null,
    processingTypeId: a[4] ?? null,
    kurtosis: a[5] ?? null,
    skewness: a[6] ?? null,
    maximum: a[7] ?? null,
    minimum: a[8] ?? null,
    iqr: a[9] ?? null,
    normalisationType: a[10] ?? null,
    distinctValues: a[11] ?? null,
    correlation: a[12] ?? null,
    correlationAbsRank: a[13] ?? null,
    categoricalSourceName: a[14] ?? null,
    categoricalKind: a[15] ?? null,
    categoricalLevel: a[16] ?? null,
    histogramValues: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceVariableHistogramValueDto))(a[17] ?? null),
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceVariableHistogramValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    frequency: a[0] ?? null,
    bin: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceVariableReallocateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    processingTypeId: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    start: a[0] ?? null,
    end: a[1] ?? null,
    frequency: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    population: d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsSummaryDto(a[2] ?? null),
    populationBins: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto))(a[3] ?? null),
    classificationBins: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto))(a[4] ?? null),
    anomalyBins: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto))(a[5] ?? null),
    negativeBins: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto))(a[6] ?? null),
    positiveBins: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto))(a[7] ?? null),
    prescriptionBins: ((v) => many(v, d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto))(a[8] ?? null),
    classification: d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsSummaryDto(a[9] ?? null),
    anomaly: d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsSummaryDto(a[10] ?? null),
    prescription: d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsSummaryDto(a[11] ?? null),
  }
}

function d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    mean: a[0] ?? null,
    standardDeviation: a[1] ?? null,
    minimum: a[2] ?? null,
    maximum: a[3] ?? null,
    iqr: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelApprovalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    historyRoute: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelChildDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    area: a[0] ?? null,
    label: a[1] ?? null,
    hub: a[2] ?? null,
    order: a[3] ?? null,
    parentKey: a[4] ?? null,
    listRoute: a[5] ?? null,
    parentField: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelConditionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    property: a[0] ?? null,
    op: a[1] ?? null,
    values: a[2] ?? null,
    matchMode: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    area: a[0] ?? null,
    operations: a[1] ?? null,
    endpoint: a[2] ?? null,
    approval: d_Jube_Dto_Query_FormModel_FormModelApprovalDto(a[3] ?? null),
    roles: d_Jube_Dto_Query_FormModel_FormModelRolesDto(a[4] ?? null),
    values: d_Jube_Dto_Query_FormModel_FormModelValuesDto(a[5] ?? null),
    editors: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelEditorDto))(a[6] ?? null),
    keys: d_Jube_Dto_Query_FormModel_FormModelKeysDto(a[7] ?? null),
    lockFields: a[8] ?? null,
    groups: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelGroupDto))(a[9] ?? null),
    fields: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelFieldDto))(a[10] ?? null),
    listColumns: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelListColumnDto))(a[11] ?? null),
    children: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelChildDto))(a[12] ?? null),
  }
}

function d_Jube_Dto_Query_FormModel_FormModelEditorDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    parseType: a[1] ?? null,
    roles: a[2] ?? null,
    reads: a[3] ?? null,
    parameterSets: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelParameterSetDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_FormModel_FormModelFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    label: a[1] ?? null,
    description: a[2] ?? null,
    type: a[3] ?? null,
    nullable: a[4] ?? null,
    group: a[5] ?? null,
    order: a[6] ?? null,
    widget: a[7] ?? null,
    span: a[8] ?? null,
    readOnly: a[9] ?? null,
    placeholder: a[10] ?? null,
    help: a[11] ?? null,
    editor: a[12] ?? null,
    lookup: d_Jube_Dto_Query_FormModel_FormModelLookupDto(a[13] ?? null),
    newDefault: a[14] ?? null,
    required: a[15] ?? null,
    minLength: a[16] ?? null,
    maxLength: a[17] ?? null,
    min: a[18] ?? null,
    max: a[19] ?? null,
    exclusiveMin: a[20] ?? null,
    exclusiveMax: a[21] ?? null,
    patterns: a[22] ?? null,
    options: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelOptionDto))(a[23] ?? null),
    visibleWhen: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelConditionDto))(a[24] ?? null),
    requiredWhen: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelConditionDto))(a[25] ?? null),
    enabledWhen: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelConditionDto))(a[26] ?? null),
    token: a[27] ?? null,
    otherOptions: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelOptionDto))(a[28] ?? null),
  }
}

function d_Jube_Dto_Query_FormModel_FormModelGroupDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    path: a[0] ?? null,
    label: a[1] ?? null,
    order: a[2] ?? null,
    widget: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelKeysDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    parent: a[1] ?? null,
    naturalKey: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelListColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    title: a[1] ?? null,
    order: a[2] ?? null,
    sortable: a[3] ?? null,
    filterable: a[4] ?? null,
    hidden: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelLookupDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    source: a[0] ?? null,
    textField: a[1] ?? null,
    valueField: a[2] ?? null,
    parentField: a[3] ?? null,
    upperField: a[4] ?? null,
    allowEmpty: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelOptionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    value: a[1] ?? null,
    label: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelParameterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    kind: a[1] ?? null,
    default: a[2] ?? null,
    minimum: a[3] ?? null,
    maximum: a[4] ?? null,
    minimumIsExclusive: a[5] ?? null,
    maximumIsExclusive: a[6] ?? null,
    description: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelParameterSetDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    orderSensitive: a[3] ?? null,
    parameters: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelParameterDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_FormModel_FormModelRolesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    endpoint: a[0] ?? null,
    parentKey: a[1] ?? null,
    hint: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelValueFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    title: a[1] ?? null,
    type: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_FormModel_FormModelValuesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    area: a[0] ?? null,
    endpoint: a[1] ?? null,
    parentField: a[2] ?? null,
    parentKind: a[3] ?? null,
    fields: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelValueFieldDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Query_Graph_GraphAnchorDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    x: a[1] ?? null,
    y: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphCaptureRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    render: d_Jube_Dto_Query_Graph_GraphRenderRequestDto(a[1] ?? null),
    note: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphCaptureResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    svgCaseFileId: a[0] ?? null,
    definitionCaseFileId: a[1] ?? null,
    caseNoteId: a[2] ?? null,
    hash: a[3] ?? null,
    nodes: a[4] ?? null,
    edges: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphComboDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    viaNodeId: a[1] ?? null,
    key: a[2] ?? null,
    count: a[3] ?? null,
    nodeIds: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphCommunityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    size: a[1] ?? null,
    density: a[2] ?? null,
    confirmedCount: a[3] ?? null,
    closedCount: a[4] ?? null,
    confirmedRate: a[5] ?? null,
    tenantRateRatio: a[6] ?? null,
    label: a[7] ?? null,
    computedDate: a[8] ?? null,
    members: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphNodeDto))(a[9] ?? null),
    sentence: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphCommunityListRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    limit: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEdgeDefinitionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    name: a[1] ?? null,
    kindId: a[2] ?? null,
    restricted: a[3] ?? null,
    visible: a[4] ?? null,
    iconName: a[5] ?? null,
    fromNodeKey: a[6] ?? null,
    toNodeKey: a[7] ?? null,
    fromNodeIcon: a[8] ?? null,
    toNodeIcon: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEdgeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    definitionGuid: a[1] ?? null,
    definitionName: a[2] ?? null,
    kindId: a[3] ?? null,
    fromNodeId: a[4] ?? null,
    toNodeId: a[5] ?? null,
    count: a[6] ?? null,
    amountSum: a[7] ?? null,
    windowCount: a[8] ?? null,
    windowAmount: a[9] ?? null,
    firstSeen: a[10] ?? null,
    lastSeen: a[11] ?? null,
    windowFirst: a[12] ?? null,
    windowLast: a[13] ?? null,
    weight: a[14] ?? null,
    specificity: a[15] ?? null,
    restricted: a[16] ?? null,
    archiveIds: a[17] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEdgeTransactionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    archiveId: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    occurredDate: a[2] ?? null,
    amount: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEdgeTransactionsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    edge: d_Jube_Dto_Query_Graph_GraphEdgeDto(a[0] ?? null),
    transactions: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphEdgeTransactionDto))(a[1] ?? null),
    archiveIds: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEdgeTransactionsRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    edgeId: a[0] ?? null,
    from: a[1] ?? null,
    to: a[2] ?? null,
    limit: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEntityMatchDecideDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    decisionId: a[1] ?? null,
    note: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEntityMatchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    nodeIdA: a[1] ?? null,
    keyA: a[2] ?? null,
    valueA: a[3] ?? null,
    nodeIdB: a[4] ?? null,
    keyB: a[5] ?? null,
    valueB: a[6] ?? null,
    sourceId: a[7] ?? null,
    posterior: a[8] ?? null,
    evidence: a[9] ?? null,
    decisionId: a[10] ?? null,
    decidedUser: a[11] ?? null,
    decidedDate: a[12] ?? null,
    decisionNote: a[13] ?? null,
    resolvedEntityId: a[14] ?? null,
    createdDate: a[15] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphEntityMatchListRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    decisionId: a[0] ?? null,
    limit: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphExplodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    node: d_Jube_Dto_Query_Graph_GraphNodeDto(a[0] ?? null),
    lanes: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphExplodeLaneDto))(a[1] ?? null),
    from: a[2] ?? null,
    to: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphExplodeLaneDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    node: d_Jube_Dto_Query_Graph_GraphNodeDto(a[0] ?? null),
    count: a[1] ?? null,
    total: a[2] ?? null,
    first: a[3] ?? null,
    last: a[4] ?? null,
    definitions: a[5] ?? null,
    edgeIds: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphExplodeRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    registryGuid: a[0] ?? null,
    nodeId: a[1] ?? null,
    from: a[2] ?? null,
    to: a[3] ?? null,
    edges: a[4] ?? null,
    limit: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphExplorationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    graphRegistryGuid: a[2] ?? null,
    address: a[3] ?? null,
    pinned: a[4] ?? null,
    createdDate: a[5] ?? null,
    updatedDate: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphFlowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    forward: a[0] ?? null,
    graph: d_Jube_Dto_Query_Graph_GraphNeighbourhoodDto(a[1] ?? null),
    tranches: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphFlowTrancheDto))(a[2] ?? null),
    passThroughNodeIds: a[3] ?? null,
    sentences: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphFlowRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    registryGuid: a[0] ?? null,
    nodeId: a[1] ?? null,
    archiveId: a[2] ?? null,
    at: a[3] ?? null,
    amount: a[4] ?? null,
    forward: a[5] ?? null,
    hopWindowHours: a[6] ?? null,
    tolerance: a[7] ?? null,
    depth: a[8] ?? null,
    fanOut: a[9] ?? null,
    edges: a[10] ?? null,
    from: a[11] ?? null,
    to: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphFlowTrancheDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    depth: a[0] ?? null,
    at: a[1] ?? null,
    amount: a[2] ?? null,
    nodeId: a[3] ?? null,
    nodeIds: a[4] ?? null,
    edgeIds: a[5] ?? null,
    archiveIds: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphHubOverrideRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    nodeId: a[0] ?? null,
    overrideId: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphNeighbourhoodDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    seed: d_Jube_Dto_Query_Graph_GraphNodeDto(a[0] ?? null),
    nodes: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphNodeDto))(a[1] ?? null),
    edges: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphEdgeDto))(a[2] ?? null),
    combos: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphComboDto))(a[3] ?? null),
    definitions: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphEdgeDefinitionDto))(a[4] ?? null),
    hiddenHubs: a[5] ?? null,
    overCap: a[6] ?? null,
    from: a[7] ?? null,
    to: a[8] ?? null,
    hops: a[9] ?? null,
    builtDate: a[10] ?? null,
    noDefinitions: a[11] ?? null,
    relevance: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphNeighbourhoodRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    registryGuid: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    hops: a[3] ?? null,
    fanOut: a[4] ?? null,
    from: a[5] ?? null,
    to: a[6] ?? null,
    minimumAmount: a[7] ?? null,
    edges: a[8] ?? null,
    includeHubs: a[9] ?? null,
    expanded: a[10] ?? null,
    relevance: a[11] ?? null,
    cap: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphNodeCasesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    open: a[0] ?? null,
    closed: a[1] ?? null,
    confirmed: a[2] ?? null,
    latestCaseId: a[3] ?? null,
    latestOpenCaseId: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphNodeDefinitionCountDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    name: a[1] ?? null,
    counterparts: a[2] ?? null,
    count: a[3] ?? null,
    total: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
    hub: a[3] ?? null,
    hubOverrideId: a[4] ?? null,
    degree: a[5] ?? null,
    degreeMoney: a[6] ?? null,
    degreeIdentity: a[7] ?? null,
    hubNeighbourCount: a[8] ?? null,
    componentId: a[9] ?? null,
    componentSize: a[10] ?? null,
    communityId: a[11] ?? null,
    coreNumber: a[12] ?? null,
    pageRank: a[13] ?? null,
    clusteringCoefficient: a[14] ?? null,
    distanceToConfirmed: a[15] ?? null,
    confirmedWithin1: a[16] ?? null,
    confirmedWithin2: a[17] ?? null,
    confirmedWithin3: a[18] ?? null,
    propagationScore: a[19] ?? null,
    hubScore: a[20] ?? null,
    authorityScore: a[21] ?? null,
    distanceToNotConfirmed: a[22] ?? null,
    interest: a[23] ?? null,
    computedDate: a[24] ?? null,
    nearestTag: a[25] ?? null,
    nearestTagDistance: a[26] ?? null,
    tags: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphNodeTagDto))(a[27] ?? null),
    firstSeen: a[28] ?? null,
    lastSeen: a[29] ?? null,
    depth: a[30] ?? null,
    viaNodeId: a[31] ?? null,
    seed: a[32] ?? null,
    cases: d_Jube_Dto_Query_Graph_GraphNodeCasesDto(a[33] ?? null),
  }
}

function d_Jube_Dto_Query_Graph_GraphNodeFactsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    node: d_Jube_Dto_Query_Graph_GraphNodeDto(a[0] ?? null),
    definitions: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphNodeDefinitionCountDto))(a[1] ?? null),
    community: d_Jube_Dto_Query_Graph_GraphCommunityDto(a[2] ?? null),
    patterns: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphPatternDto))(a[3] ?? null),
    sentences: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphNodeRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    nodeId: a[0] ?? null,
    key: a[1] ?? null,
    value: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphNodeTagDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    tag: a[0] ?? null,
    distance: a[1] ?? null,
    within1: a[2] ?? null,
    within2: a[3] ?? null,
    within3: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphPathDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hops: a[0] ?? null,
    weight: a[1] ?? null,
    nodeIds: a[2] ?? null,
    edgeIds: a[3] ?? null,
    sentence: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphPathsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    from: d_Jube_Dto_Query_Graph_GraphNodeDto(a[0] ?? null),
    to: d_Jube_Dto_Query_Graph_GraphNodeDto(a[1] ?? null),
    paths: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphPathDto))(a[2] ?? null),
    nodes: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphNodeDto))(a[3] ?? null),
    edges: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphEdgeDto))(a[4] ?? null),
    sentences: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphPathsRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    registryGuid: a[0] ?? null,
    fromNodeId: a[1] ?? null,
    toNodeId: a[2] ?? null,
    maxHops: a[3] ?? null,
    k: a[4] ?? null,
    includeHubs: a[5] ?? null,
    edges: a[6] ?? null,
    from: a[7] ?? null,
    to: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphPatternDecideRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    stateId: a[1] ?? null,
    caseId: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphPatternDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    kindId: a[1] ?? null,
    kind: a[2] ?? null,
    anchor: d_Jube_Dto_Query_Graph_GraphNodeDto(a[3] ?? null),
    score: a[4] ?? null,
    windowFrom: a[5] ?? null,
    windowTo: a[6] ?? null,
    parameters: a[7] ?? null,
    archiveIds: a[8] ?? null,
    memberCount: a[9] ?? null,
    members: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphPatternMemberDto))(a[10] ?? null),
    stateId: a[11] ?? null,
    caseId: a[12] ?? null,
    firstDetectedDate: a[13] ?? null,
    lastDetectedDate: a[14] ?? null,
    decidedUser: a[15] ?? null,
    decidedDate: a[16] ?? null,
    sentence: a[17] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphPatternListRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    stateId: a[0] ?? null,
    kindId: a[1] ?? null,
    limit: a[2] ?? null,
    from: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphPatternMemberDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    node: d_Jube_Dto_Query_Graph_GraphNodeDto(a[0] ?? null),
    role: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphRenderRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    query: d_Jube_Dto_Query_Graph_GraphNeighbourhoodRequestDto(a[0] ?? null),
    flow: d_Jube_Dto_Query_Graph_GraphFlowRequestDto(a[1] ?? null),
    layoutId: a[2] ?? null,
    measureId: a[3] ?? null,
    anchors: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphAnchorDto))(a[4] ?? null),
    dark: a[5] ?? null,
    captions: a[6] ?? null,
    aspectRatio: a[7] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphRenderResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    svg: a[0] ?? null,
    positions: ((v) => many(v, d_Jube_Dto_Query_Graph_GraphAnchorDto))(a[1] ?? null),
    graph: d_Jube_Dto_Query_Graph_GraphNeighbourhoodDto(a[2] ?? null),
    layoutId: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_Graph_GraphTimeStripRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    query: d_Jube_Dto_Query_Graph_GraphNeighbourhoodRequestDto(a[0] ?? null),
    bins: a[1] ?? null,
    dark: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_GridModel_GridModelColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    field: a[0] ?? null,
    title: a[1] ?? null,
    description: a[2] ?? null,
    type: a[3] ?? null,
    format: a[4] ?? null,
    unit: a[5] ?? null,
    order: a[6] ?? null,
    sortable: a[7] ?? null,
    hidden: a[8] ?? null,
    numerator: a[9] ?? null,
    denominator: a[10] ?? null,
  }
}

function d_Jube_Dto_Query_GridModel_GridModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    area: a[0] ?? null,
    endpoint: a[1] ?? null,
    title: a[2] ?? null,
    snapshot: a[3] ?? null,
    sortField: a[4] ?? null,
    sortDirection: a[5] ?? null,
    take: a[6] ?? null,
    timeField: a[7] ?? null,
    windowMinutes: a[8] ?? null,
    search: d_Jube_Dto_Query_GridModel_GridModelFilterDto(a[9] ?? null),
    filters: ((v) => many(v, d_Jube_Dto_Query_GridModel_GridModelFilterDto))(a[10] ?? null),
    columns: ((v) => many(v, d_Jube_Dto_Query_GridModel_GridModelColumnDto))(a[11] ?? null),
  }
}

function d_Jube_Dto_Query_GridModel_GridModelFilterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    param: a[0] ?? null,
    label: a[1] ?? null,
    kind: a[2] ?? null,
    options: ((v) => many(v, d_Jube_Dto_Query_FormModel_FormModelOptionDto))(a[3] ?? null),
    lookup: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_Health_HealthCheckDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    check: a[0] ?? null,
    familyId: a[1] ?? null,
    severityId: a[2] ?? null,
    subject: a[3] ?? null,
    value: a[4] ?? null,
    comparisonId: a[5] ?? null,
    threshold: a[6] ?? null,
    thresholdSourceId: a[7] ?? null,
    unit: a[8] ?? null,
    sampleCount: a[9] ?? null,
    statusId: a[10] ?? null,
    breached: a[11] ?? null,
    timeout: a[12] ?? null,
    errored: a[13] ?? null,
  }
}

function d_Jube_Dto_Query_Health_HealthDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    breach: a[0] ?? null,
    evaluatedDate: a[1] ?? null,
    windowFromDate: a[2] ?? null,
    windowToDate: a[3] ?? null,
    cached: a[4] ?? null,
    catalogueHash: a[5] ?? null,
    thresholdHash: a[6] ?? null,
    thresholdsUnavailable: a[7] ?? null,
    checksEvaluated: a[8] ?? null,
    alertsBreached: a[9] ?? null,
    notesBreached: a[10] ?? null,
    sourcesTimedOut: a[11] ?? null,
    sourcesErrored: a[12] ?? null,
    elapsedMilliseconds: a[13] ?? null,
    checks: ((v) => many(v, d_Jube_Dto_Query_Health_HealthCheckDto))(a[14] ?? null),
  }
}

function d_Jube_Dto_Query_Health_HealthRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    windowMinutes: a[0] ?? null,
    family: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_Icons_IconsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
  }
}

function d_Jube_Dto_Query_InboundQueue_InboundQueueDeadDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    attempts: a[2] ?? null,
    lastError: a[3] ?? null,
    enqueuedBy: a[4] ?? null,
    createdDate: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_InboundQueue_InboundQueueDepthDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    pending: a[0] ?? null,
    processing: a[1] ?? null,
    dead: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_ModelGovernance_ModelGovernanceDriftObservationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sourceId: a[0] ?? null,
    scoreName: a[1] ?? null,
    observedDate: a[2] ?? null,
    modelKindId: a[3] ?? null,
    modelGuid: a[4] ?? null,
    modelVersion: a[5] ?? null,
    baselineCount: a[6] ?? null,
    currentCount: a[7] ?? null,
    psi: a[8] ?? null,
    statusId: a[9] ?? null,
    fixedBaselineFromDate: a[10] ?? null,
    fixedPsi: a[11] ?? null,
    fixedStatusId: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_ModelGovernance_ModelGovernanceHistoryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    current: d_Jube_Dto_Query_ModelGovernance_ModelGovernanceRecordDto(a[0] ?? null),
    history: ((v) => many(v, d_Jube_Dto_Query_ModelGovernance_ModelGovernanceRecordDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_ModelGovernance_ModelGovernanceInventoryRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    modelGuid: a[1] ?? null,
    name: a[2] ?? null,
    recorded: a[3] ?? null,
    ownerUser: a[4] ?? null,
    riskTierId: a[5] ?? null,
    nextReviewDate: a[6] ?? null,
    reviewStatusId: a[7] ?? null,
    parentModelGuid: a[8] ?? null,
    driftStatusId: a[9] ?? null,
    lastApprovedDate: a[10] ?? null,
    lastApprovedUser: a[11] ?? null,
    parentModelId: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_ModelGovernance_ModelGovernanceRecordDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    modelGuid: a[1] ?? null,
    version: a[2] ?? null,
    ownerUser: a[3] ?? null,
    intendedPurpose: a[4] ?? null,
    riskTierId: a[5] ?? null,
    humanOversight: a[6] ?? null,
    nextReviewDate: a[7] ?? null,
    createdUser: a[8] ?? null,
    createdDate: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_ModelGovernance_ModelGovernanceSignalAnalysisDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    days: a[0] ?? null,
    from: a[1] ?? null,
    tags: a[2] ?? null,
    rows: ((v) => many(v, d_Jube_Dto_Query_ModelGovernance_ModelGovernanceSignalRowDto))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_ModelGovernance_ModelGovernanceSignalChartRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    modelGuid: a[0] ?? null,
    days: a[1] ?? null,
    sourceId: a[2] ?? null,
    name: a[3] ?? null,
    dark: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_ModelGovernance_ModelGovernanceSignalRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sourceId: a[0] ?? null,
    name: a[1] ?? null,
    month: a[2] ?? null,
    modelKindId: a[3] ?? null,
    modelGuid: a[4] ?? null,
    threshold: a[5] ?? null,
    transactions: a[6] ?? null,
    observed: a[7] ?? null,
    fired: a[8] ?? null,
    held: a[9] ?? null,
    declined: a[10] ?? null,
    untagged: a[11] ?? null,
    tagCounts: a[12] ?? null,
  }
}

function d_Jube_Dto_Query_Parser_ParserParseRuleErrorSpanDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    start: a[0] ?? null,
    length: a[1] ?? null,
    message: a[2] ?? null,
    line: a[3] ?? null,
    column: a[4] ?? null,
    endColumn: a[5] ?? null,
    code: a[6] ?? null,
  }
}

function d_Jube_Dto_Query_Parser_ParserParseRuleRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ruleParseType: a[0] ?? null,
    ruleText: a[1] ?? null,
    entityAnalysisModelId: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Parser_ParserParseRuleResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    message: a[0] ?? null,
    errorSpans: ((v) => many(v, d_Jube_Dto_Query_Parser_ParserParseRuleErrorSpanDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Query_PaymentHold_PaymentHoldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    entryKeyValue: a[2] ?? null,
    referenceDate: a[3] ?? null,
    stateId: a[4] ?? null,
    rangeName: a[5] ?? null,
    elevation: a[6] ?? null,
    stampedDate: a[7] ?? null,
    decision: d_Jube_Dto_Hold_ResponseHoldDecision(a[8] ?? null),
    legs: ((v) => many(v, d_Jube_Dto_Hold_ResponseHoldLeg))(a[9] ?? null),
    releaseHookName: a[10] ?? null,
    refuseCallsHook: a[11] ?? null,
    request: d_Jube_Dto_Query_PaymentHold_PaymentHoldRequestDto(a[12] ?? null),
    dueDate: a[13] ?? null,
  }
}

function d_Jube_Dto_Query_PaymentHold_PaymentHoldPageDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_Query_PaymentHold_PaymentHoldDto))(a[0] ?? null),
    nextCursor: a[1] ?? null,
    canRequest: a[2] ?? null,
    ranges: ((v) => many(v, d_Jube_Dto_Query_PaymentHold_PaymentHoldRangeDto))(a[3] ?? null),
  }
}

function d_Jube_Dto_Query_PaymentHold_PaymentHoldRangeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_PaymentHold_PaymentHoldRequestActionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    version: a[1] ?? null,
    note: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_PaymentHold_PaymentHoldRequestCreateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    entityAnalysisModelInstanceEntryGuid: a[1] ?? null,
    actionId: a[2] ?? null,
    reason: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_PaymentHold_PaymentHoldRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    version: a[1] ?? null,
    actionId: a[2] ?? null,
    reason: a[3] ?? null,
    maker: a[4] ?? null,
    createdDate: a[5] ?? null,
    statusId: a[6] ?? null,
    approvers: a[7] ?? null,
    approvalsRequired: a[8] ?? null,
    note: a[9] ?? null,
    canApprove: a[10] ?? null,
    canApply: a[11] ?? null,
    canRetract: a[12] ?? null,
    canResubmit: a[13] ?? null,
  }
}

function d_Jube_Dto_Query_PaymentHold_PaymentHoldResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    version: a[1] ?? null,
    statusId: a[2] ?? null,
    releaseHookName: a[3] ?? null,
    httpStatus: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_QueryBuilder_QueryBuilderOperatorArgumentDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    kind: a[1] ?? null,
    many: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_QueryBuilder_QueryBuilderOperatorDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    type: a[0] ?? null,
    label: a[1] ?? null,
    group: a[2] ?? null,
    arguments: ((v) => many(v, d_Jube_Dto_Query_QueryBuilder_QueryBuilderOperatorArgumentDto))(a[3] ?? null),
    applyTo: a[4] ?? null,
    template: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    kind: a[1] ?? null,
    overloads: ((v) => many(v, d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordOverloadDto))(a[2] ?? null),
    description: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordOverloadDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    signature: a[0] ?? null,
    receiverType: a[1] ?? null,
    returnType: a[2] ?? null,
    parameters: ((v) => many(v, d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordParameterDto))(a[3] ?? null),
    description: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordPageDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    items: ((v) => many(v, d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordSummaryDto))(a[0] ?? null),
    more: a[1] ?? null,
  }
}

function d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordParameterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    type: a[1] ?? null,
    optional: a[2] ?? null,
    defaultValue: a[3] ?? null,
    description: a[4] ?? null,
  }
}

function d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    kind: a[1] ?? null,
    receiverTypes: a[2] ?? null,
    overloads: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_Svirfd_SvirfdDriftItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    path: a[0] ?? null,
    stored: a[1] ?? null,
    fresh: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Svirfd_SvirfdLookupDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ip: a[0] ?? null,
    recordJson: a[1] ?? null,
    headline: a[2] ?? null,
    narrative: ((v) => many(v, d_Jube_Dto_Query_Svirfd_SvirfdNarrativeGroupDto))(a[3] ?? null),
    narrativeVersion: a[4] ?? null,
    attribution: a[5] ?? null,
    licenceUrl: a[6] ?? null,
    modeId: a[7] ?? null,
    seq: a[8] ?? null,
    rttChartSvg: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_Svirfd_SvirfdNarrativeGroupDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    title: a[1] ?? null,
    paragraphs: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_Svirfd_SvirfdStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    enabled: a[0] ?? null,
    ready: a[1] ?? null,
    modeId: a[2] ?? null,
    seq: a[3] ?? null,
    remoteEngineLookup: a[4] ?? null,
    attribution: a[5] ?? null,
    licenceUrl: a[6] ?? null,
    stateId: a[7] ?? null,
    lastError: a[8] ?? null,
    nextRetryAt: a[9] ?? null,
    stalenessSeconds: a[10] ?? null,
    tenantRemoteLookupsEnabled: a[11] ?? null,
  }
}

function d_Jube_Dto_Query_TreeChildren_TreeChildrenCasesWorkflowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    casesWorkflowId: a[0] ?? null,
    key: a[1] ?? null,
    name: a[2] ?? null,
    color: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_TreeChildren_TreeChildrenEntityAnalysisModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    key: a[2] ?? null,
    name: a[3] ?? null,
    color: a[4] ?? null,
    deleted: a[5] ?? null,
  }
}

function d_Jube_Dto_Query_TreeChildren_TreeChildrenRoleRegistryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    roleRegistryGuid: a[0] ?? null,
    key: a[1] ?? null,
    name: a[2] ?? null,
    color: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_TreeChildren_TreeChildrenVisualisationRegistryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    visualisationRegistryId: a[0] ?? null,
    key: a[1] ?? null,
    name: a[2] ?? null,
    color: a[3] ?? null,
  }
}

function d_Jube_Dto_Query_VisualisationDashboard_VisualisationDashboardDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    registry: d_Jube_Dto_Repository_VisualisationRegistry_VisualisationRegistryDto(a[0] ?? null),
    parameters: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryParameter_VisualisationRegistryParameterDto))(a[1] ?? null),
    tiles: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Query_VisualisationRegistrySummary_VisualisationRegistrySummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    registryId: a[0] ?? null,
    datasourceCount: a[1] ?? null,
    parameterCount: a[2] ?? null,
    displayKindIds: a[3] ?? null,
    executionsInWindow: a[4] ?? null,
    failuresInWindow: a[5] ?? null,
    averageResponseMilliseconds: a[6] ?? null,
    lastExecutionDate: a[7] ?? null,
    lastExecutionUser: a[8] ?? null,
    windowDays: a[9] ?? null,
  }
}

function d_Jube_Dto_Query_WireSchema_WireSchemaDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hash: a[0] ?? null,
    types: ((v) => dict(v, d_Jube_Dto_Query_WireSchema_WireSchemaTypeDto))(a[1] ?? null),
    routes: ((v) => many(v, d_Jube_Dto_Query_WireSchema_WireSchemaRouteDto))(a[2] ?? null),
    modeId: a[3] ?? null,
    encryption: a[4] ?? null,
    encryptionPublicKey: a[5] ?? null,
    typesHash: a[6] ?? null,
    generatedDecoders: a[7] ?? null,
    defaults: a[8] ?? null,
  }
}

function d_Jube_Dto_Query_WireSchema_WireSchemaFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    index: a[0] ?? null,
    name: a[1] ?? null,
    type: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_WireSchema_WireSchemaRouteDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    method: a[0] ?? null,
    template: a[1] ?? null,
    shape: a[2] ?? null,
  }
}

function d_Jube_Dto_Query_WireSchema_WireSchemaTypeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    fields: ((v) => many(v, d_Jube_Dto_Query_WireSchema_WireSchemaFieldDto))(a[0] ?? null),
  }
}

function d_Jube_Dto_Repository_ActivationWatcher_ActivationWatcherDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    tenantRegistryId: a[1] ?? null,
    key: a[2] ?? null,
    keyValue: a[3] ?? null,
    longitude: a[4] ?? null,
    latitude: a[5] ?? null,
    activationRuleSummary: a[6] ?? null,
    responseElevationContent: a[7] ?? null,
    responseElevation: a[8] ?? null,
    backColor: a[9] ?? null,
    foreColor: a[10] ?? null,
    createdDate: a[11] ?? null,
    previousLatitude: a[12] ?? null,
    previousLongitude: a[13] ?? null,
    previousCreatedDate: a[14] ?? null,
    responseElevationName: a[15] ?? null,
  }
}

function d_Jube_Dto_Repository_Archive_ArchiveTagDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelInstanceEntryGuid: a[0] ?? null,
    tag: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    entityAnalysisModelName: a[2] ?? null,
    tenantName: a[3] ?? null,
    sourceKindId: a[4] ?? null,
    sourceGuid: a[5] ?? null,
    key: a[6] ?? null,
    statusId: a[7] ?? null,
    statusPhrase: a[8] ?? null,
    requestKindId: a[9] ?? null,
    requestedDate: a[10] ?? null,
    requestedUser: a[11] ?? null,
    eligibleDate: a[12] ?? null,
    startedDate: a[13] ?? null,
    completedDate: a[14] ?? null,
    heartbeatDate: a[15] ?? null,
    continuing: a[16] ?? null,
    runCount: a[17] ?? null,
    errorCode: a[18] ?? null,
    errorMessage: a[19] ?? null,
    highWaterMarkId: a[20] ?? null,
    lastArchiveId: a[21] ?? null,
    percent: a[22] ?? null,
    scanned: a[23] ?? null,
    withValue: a[24] ?? null,
    inserted: a[25] ?? null,
    updated: a[26] ?? null,
    castFailed: a[27] ?? null,
    sampleCompared: a[28] ?? null,
    sampleMismatched: a[29] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexFieldRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sourceKindId: a[0] ?? null,
    sourceGuid: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexFieldStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hasRecord: a[0] ?? null,
    statusId: a[1] ?? null,
    statusPhrase: a[2] ?? null,
    percent: a[3] ?? null,
    continuing: a[4] ?? null,
    completedDate: a[5] ?? null,
    withValue: a[6] ?? null,
    errorMessage: a[7] ?? null,
    guid: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexModelSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    entityAnalysisModelName: a[1] ?? null,
    total: a[2] ?? null,
    awaitingSynchronisation: a[3] ?? null,
    pending: a[4] ?? null,
    running: a[5] ?? null,
    indexed: a[6] ?? null,
    failed: a[7] ?? null,
    retired: a[8] ?? null,
    indexing: a[9] ?? null,
    fields: ((v) => many(v, d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexDto))(a[10] ?? null),
  }
}

function d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    readDate: a[0] ?? null,
    archiveKeyTable: d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsTableStatisticsDto(a[1] ?? null),
    archiveTable: d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsTableStatisticsDto(a[2] ?? null),
    keysPerArchivedTransaction: a[3] ?? null,
    indexes: ((v) => many(v, d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsIndexStatisticsDto))(a[4] ?? null),
    findings: ((v) => many(v, d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsFindingDto))(a[5] ?? null),
    keyEstimates: ((v) => many(v, d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsKeyEstimateDto))(a[6] ?? null),
    fields: ((v) => many(v, d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsFieldCountersDto))(a[7] ?? null),
  }
}

function d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsFieldCountersDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    tenantName: a[1] ?? null,
    entityAnalysisModelName: a[2] ?? null,
    key: a[3] ?? null,
    statusId: a[4] ?? null,
    highWaterMarkId: a[5] ?? null,
    completedDate: a[6] ?? null,
    scanned: a[7] ?? null,
    withValue: a[8] ?? null,
    inserted: a[9] ?? null,
    updated: a[10] ?? null,
    castFailed: a[11] ?? null,
    sampleCompared: a[12] ?? null,
    sampleMismatched: a[13] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsFindingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    subject: a[1] ?? null,
    message: a[2] ?? null,
    severityId: a[3] ?? null,
    meaning: a[4] ?? null,
    action: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsIndexStatisticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    indexName: a[0] ?? null,
    indexSizeBytes: a[1] ?? null,
    indexScans: a[2] ?? null,
    isUnique: a[3] ?? null,
    isValid: a[4] ?? null,
    predicate: a[5] ?? null,
    definition: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsKeyEstimateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    frequency: a[1] ?? null,
    estimatedRows: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsTableStatisticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    tableName: a[0] ?? null,
    estimatedRows: a[1] ?? null,
    tableSizeBytes: a[2] ?? null,
    totalSizeBytes: a[3] ?? null,
    deadTupleRatio: a[4] ?? null,
    lastVacuumDate: a[5] ?? null,
    lastAnalyseDate: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceAskResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    askId: a[0] ?? null,
    ask: a[1] ?? null,
    capabilityId: a[2] ?? null,
    areaId: a[3] ?? null,
    repeat: a[4] ?? null,
    passed: a[5] ?? null,
    errorKindId: a[6] ?? null,
    errorKind: a[7] ?? null,
    stopReason: a[8] ?? null,
    expectedTools: a[9] ?? null,
    expectedToolsCalled: a[10] ?? null,
    toolCalls: a[11] ?? null,
    failedToolCalls: a[12] ?? null,
    unexpectedWriteCalls: a[13] ?? null,
    ragSearches: a[14] ?? null,
    delegations: a[15] ?? null,
    modelCalls: a[16] ?? null,
    maxToolCalls: a[17] ?? null,
    maxModelCalls: a[18] ?? null,
    inputTokens: a[19] ?? null,
    outputTokens: a[20] ?? null,
    durationMs: a[21] ?? null,
    routedAgentType: a[22] ?? null,
    expectedRoute: a[23] ?? null,
    routeMatched: a[24] ?? null,
    failures: a[25] ?? null,
    answerExcerpt: a[26] ?? null,
    conversationId: a[27] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceCompareRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guids: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceComparisonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceComparisonRowDto))(a[0] ?? null),
    recommendation: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRecommendationCellDto))(a[1] ?? null),
    passRateBar: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceComparisonRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instanceGuid: a[0] ?? null,
    profileName: a[1] ?? null,
    model: a[2] ?? null,
    memoryTierId: a[3] ?? null,
    parameterBillions: a[4] ?? null,
    baseline: a[5] ?? null,
    corpusHash: a[6] ?? null,
    ragBuild: a[7] ?? null,
    differsFromBaseline: a[8] ?? null,
    asks: a[9] ?? null,
    passed: a[10] ?? null,
    passRate: a[11] ?? null,
    toolRecall: a[12] ?? null,
    wastedCallsPerAsk: a[13] ?? null,
    unexpectedWriteCalls: a[14] ?? null,
    meanTokensPerAsk: a[15] ?? null,
    durationP50Ms: a[16] ?? null,
    durationP90Ms: a[17] ?? null,
    flakeRate: a[18] ?? null,
    erroredAsks: a[19] ?? null,
    costPer100Asks: a[20] ?? null,
    probesPassed: a[21] ?? null,
    probesWarned: a[22] ?? null,
    probesFailed: a[23] ?? null,
    blockingFailures: a[24] ?? null,
    verdict: d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRoleVerdictDto(a[25] ?? null),
    probes: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceProbeOutcomeDto))(a[26] ?? null),
    areas: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceSummaryRowDto))(a[27] ?? null),
    viability: d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceViabilityDto(a[28] ?? null),
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    profileGuid: a[1] ?? null,
    profileName: a[2] ?? null,
    kindId: a[3] ?? null,
    statusId: a[4] ?? null,
    cancelRequested: a[5] ?? null,
    progress: a[6] ?? null,
    stopCauseId: a[7] ?? null,
    stopCause: a[8] ?? null,
    errorCodeId: a[9] ?? null,
    error: a[10] ?? null,
    model: a[11] ?? null,
    endpointHost: a[12] ?? null,
    thinkingDialectId: a[13] ?? null,
    enableThinking: a[14] ?? null,
    thinkingEffort: a[15] ?? null,
    repeats: a[16] ?? null,
    areaIds: a[17] ?? null,
    maxAsks: a[18] ?? null,
    maxTokens: a[19] ?? null,
    asksTotal: a[20] ?? null,
    asksDone: a[21] ?? null,
    asksPassed: a[22] ?? null,
    asksErrored: a[23] ?? null,
    probesTotal: a[24] ?? null,
    probesPassed: a[25] ?? null,
    probesWarned: a[26] ?? null,
    probesFailed: a[27] ?? null,
    inputTokens: a[28] ?? null,
    outputTokens: a[29] ?? null,
    corpusHash: a[30] ?? null,
    ragBuild: a[31] ?? null,
    settingsStamp: a[32] ?? null,
    createdUser: a[33] ?? null,
    egressConfirmedUser: a[34] ?? null,
    egressConfirmedDate: a[35] ?? null,
    createdDate: a[36] ?? null,
    startedDate: a[37] ?? null,
    completedDate: a[38] ?? null,
    heartbeatDate: a[39] ?? null,
    planningCallThinking: a[40] ?? null,
    loadMaxConcurrency: a[41] ?? null,
    loadPromptTokens: a[42] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceErrorCountDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    errorKindId: a[0] ?? null,
    errorKind: a[1] ?? null,
    count: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceLoadResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    concurrency: a[0] ?? null,
    requests: a[1] ?? null,
    errored: a[2] ?? null,
    firstTokenP50Ms: a[3] ?? null,
    firstTokenP95Ms: a[4] ?? null,
    durationP50Ms: a[5] ?? null,
    durationP95Ms: a[6] ?? null,
    outputTokensPerSecond: a[7] ?? null,
    inputTokens: a[8] ?? null,
    outputTokens: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceProbeOutcomeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    probeId: a[0] ?? null,
    outcomeId: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceProbeResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    probeId: a[0] ?? null,
    title: a[1] ?? null,
    meaning: a[2] ?? null,
    outcomeId: a[3] ?? null,
    blocking: a[4] ?? null,
    observedId: a[5] ?? null,
    observed: a[6] ?? null,
    observedValue: a[7] ?? null,
    httpStatus: a[8] ?? null,
    hint: a[9] ?? null,
    sample: a[10] ?? null,
    inputTokens: a[11] ?? null,
    outputTokens: a[12] ?? null,
    durationMs: a[13] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRecommendationCellDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    roleId: a[0] ?? null,
    memoryTierId: a[1] ?? null,
    profileName: a[2] ?? null,
    noteId: a[3] ?? null,
    durationP50Ms: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    profileGuid: a[0] ?? null,
    kindId: a[1] ?? null,
    repeats: a[2] ?? null,
    areaIds: a[3] ?? null,
    askIds: a[4] ?? null,
    confirmExternalEgress: a[5] ?? null,
    loadMaxConcurrency: a[6] ?? null,
    loadPromptTokens: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRoleVerdictDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    mainChat: a[0] ?? null,
    validator: a[1] ?? null,
    utility: a[2] ?? null,
    jsonSteps: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    overall: d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceSummaryRowDto(a[0] ?? null),
    areas: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceSummaryRowDto))(a[1] ?? null),
    erroredByKind: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceErrorCountDto))(a[2] ?? null),
    verdict: d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRoleVerdictDto(a[3] ?? null),
    cost: a[4] ?? null,
    viability: d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceViabilityDto(a[5] ?? null),
    load: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceLoadResultDto))(a[6] ?? null),
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceSummaryRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    areaId: a[0] ?? null,
    asks: a[1] ?? null,
    passed: a[2] ?? null,
    passRate: a[3] ?? null,
    toolRecall: a[4] ?? null,
    wastedCallsPerAsk: a[5] ?? null,
    unexpectedWriteCalls: a[6] ?? null,
    meanTokensPerAsk: a[7] ?? null,
    durationP50Ms: a[8] ?? null,
    durationP90Ms: a[9] ?? null,
    flakeRate: a[10] ?? null,
    inputTokens: a[11] ?? null,
    outputTokens: a[12] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceViabilityComponentDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    weight: a[1] ?? null,
    value: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceViabilityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    score: a[0] ?? null,
    low: a[1] ?? null,
    high: a[2] ?? null,
    noBaseline: a[3] ?? null,
    tooFewAsks: a[4] ?? null,
    gateFailures: a[5] ?? null,
    components: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceViabilityComponentDto))(a[6] ?? null),
    version: a[7] ?? null,
    baselineWeak: a[8] ?? null,
    partial: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyModelProfile_AskJoobyModelProfileDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
    description: a[3] ?? null,
    endpoint: a[4] ?? null,
    model: a[5] ?? null,
    apiKeySet: a[6] ?? null,
    thirdParty: a[7] ?? null,
    thinkingDialectId: a[8] ?? null,
    enableThinking: a[9] ?? null,
    thinkingEffort: a[10] ?? null,
    temperature: a[11] ?? null,
    maxOutputTokens: a[12] ?? null,
    contextWindowTokens: a[13] ?? null,
    memoryTierId: a[14] ?? null,
    parameterBillions: a[15] ?? null,
    inputPricePerMillion: a[16] ?? null,
    outputPricePerMillion: a[17] ?? null,
    baseline: a[18] ?? null,
    active: a[19] ?? null,
    version: a[20] ?? null,
    createdDate: a[21] ?? null,
    createdUser: a[22] ?? null,
    updatedDate: a[23] ?? null,
    updatedUser: a[24] ?? null,
    planningCallThinking: a[25] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyModelProfile_AskJoobyModelProfileKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    apiKey: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionChangeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    scope: a[0] ?? null,
    body: a[1] ?? null,
    description: a[2] ?? null,
    active: a[3] ?? null,
    changeNote: a[4] ?? null,
    expectedVersion: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionListDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    tenantRegistryId: a[0] ?? null,
    canWrite: a[1] ?? null,
    landlord: a[2] ?? null,
    hash: a[3] ?? null,
    maximumBodyCharacters: a[4] ?? null,
    maximumDescriptionCharacters: a[5] ?? null,
    maximumActive: a[6] ?? null,
    maximumTotalCharacters: a[7] ?? null,
    activeCharacters: a[8] ?? null,
    scopes: a[9] ?? null,
    additions: ((v) => many(v, d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionViewDto))(a[10] ?? null),
  }
}

function d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionRemoveDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    changeNote: a[0] ?? null,
    expectedVersion: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionRevertDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    changeNote: a[1] ?? null,
    expectedVersion: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    actionId: a[1] ?? null,
    scope: a[2] ?? null,
    body: a[3] ?? null,
    description: a[4] ?? null,
    active: a[5] ?? null,
    revertedFromVersion: a[6] ?? null,
    changeNote: a[7] ?? null,
    createdUser: a[8] ?? null,
    createdDate: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionViewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    scope: a[1] ?? null,
    body: a[2] ?? null,
    description: a[3] ?? null,
    active: a[4] ?? null,
    version: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
    updatedUser: a[8] ?? null,
    updatedDate: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingChangeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    value: a[0] ?? null,
    changeNote: a[1] ?? null,
    expectedVersion: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingListDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    tenantRegistryId: a[0] ?? null,
    canWrite: a[1] ?? null,
    landlord: a[2] ?? null,
    cacheSeconds: a[3] ?? null,
    settings: ((v) => many(v, d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingViewDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingRevertDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    changeNote: a[1] ?? null,
    expectedVersion: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    actionId: a[1] ?? null,
    value: a[2] ?? null,
    revertedFromVersion: a[3] ?? null,
    changeNote: a[4] ?? null,
    createdUser: a[5] ?? null,
    createdDate: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingViewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    categoryId: a[1] ?? null,
    label: a[2] ?? null,
    description: a[3] ?? null,
    typeId: a[4] ?? null,
    unit: a[5] ?? null,
    min: a[6] ?? null,
    max: a[7] ?? null,
    default: a[8] ?? null,
    effectiveValue: a[9] ?? null,
    source: a[10] ?? null,
    tenantValue: a[11] ?? null,
    environmentValue: a[12] ?? null,
    overrideModeId: a[13] ?? null,
    restartRequired: a[14] ?? null,
    secret: a[15] ?? null,
    isSet: a[16] ?? null,
    version: a[17] ?? null,
    latestVersion: a[18] ?? null,
    note: a[19] ?? null,
    editable: a[20] ?? null,
    ceiling: a[21] ?? null,
  }
}

function d_Jube_Dto_Repository_Case_CaseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    diaryDate: a[1] ?? null,
    caseWorkflowStatusGuid: a[2] ?? null,
    createdDate: a[3] ?? null,
    locked: a[4] ?? null,
    lockedUser: a[5] ?? null,
    lockedDate: a[6] ?? null,
    closedStatusId: a[7] ?? null,
    closedDate: a[8] ?? null,
    closedUser: a[9] ?? null,
    caseKey: a[10] ?? null,
    diary: a[11] ?? null,
    diaryUser: a[12] ?? null,
    rating: a[13] ?? null,
    json: a[14] ?? null,
    caseKeyValue: a[15] ?? null,
    lastClosedStatus: a[16] ?? null,
    payload: a[17] ?? null,
    closedReasonId: a[18] ?? null,
    closedReasonNote: a[19] ?? null,
  }
}

function d_Jube_Dto_Repository_Case_CreateCaseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    caseWorkflowStatusGuid: a[1] ?? null,
    caseKey: a[2] ?? null,
    caseKeyValue: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayComparisonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    first: d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDto(a[0] ?? null),
    second: d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDto(a[1] ?? null),
    commonCases: a[2] ?? null,
    sameRecommendation: a[3] ?? null,
    firstAgreed: a[4] ?? null,
    secondAgreed: a[5] ?? null,
    differences: ((v) => many(v, d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDifferenceDto))(a[6] ?? null),
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDifferenceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseKey: a[1] ?? null,
    caseKeyValue: a[2] ?? null,
    humanOutcomeId: a[3] ?? null,
    firstOutcomeId: a[4] ?? null,
    secondOutcomeId: a[5] ?? null,
    firstResultId: a[6] ?? null,
    secondResultId: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDispositionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    resultId: a[0] ?? null,
    dispositionId: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    statusId: a[1] ?? null,
    agentDefinitionHash: a[2] ?? null,
    modelName: a[3] ?? null,
    fromDate: a[4] ?? null,
    toDate: a[5] ?? null,
    asOfMinutes: a[6] ?? null,
    casesSelected: a[7] ?? null,
    scored: a[8] ?? null,
    unusable: a[9] ?? null,
    agreed: a[10] ?? null,
    missedRisk: a[11] ?? null,
    overEscalation: a[12] ?? null,
    inconclusive: a[13] ?? null,
    agreementRate: a[14] ?? null,
    error: a[15] ?? null,
    createdDate: a[16] ?? null,
    createdUser: a[17] ?? null,
    prompt: a[18] ?? null,
    builtInPrompt: a[19] ?? null,
    maximumCases: a[20] ?? null,
    caseWorkflowGuid: a[21] ?? null,
    startedDate: a[22] ?? null,
    completedDate: a[23] ?? null,
    audited: a[24] ?? null,
    awaitingAudit: a[25] ?? null,
    recommendations: ((v) => many(v, d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayRecommendationDto))(a[26] ?? null),
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayNoteRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    resultId: a[0] ?? null,
    note: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayRecommendationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    recommendationId: a[0] ?? null,
    cases: a[1] ?? null,
    value: a[2] ?? null,
    threshold: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    fromDate: a[0] ?? null,
    toDate: a[1] ?? null,
    maximumCases: a[2] ?? null,
    asOfMinutes: a[3] ?? null,
    caseWorkflowGuid: a[4] ?? null,
    prompt: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    caseWorkflowName: a[2] ?? null,
    caseKey: a[3] ?? null,
    caseKeyValue: a[4] ?? null,
    humanOutcomeId: a[5] ?? null,
    recommendedOutcomeId: a[6] ?? null,
    verdictId: a[7] ?? null,
    asOfDate: a[8] ?? null,
    rationale: a[9] ?? null,
    evidence: a[10] ?? null,
    dispositionId: a[11] ?? null,
    dispositionUser: a[12] ?? null,
    dispositionDate: a[13] ?? null,
    notes: a[14] ?? null,
    caseCreatedDate: a[15] ?? null,
    closedDate: a[16] ?? null,
    closedUser: a[17] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayResultNoteDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    note: a[1] ?? null,
    createdUser: a[2] ?? null,
    createdDate: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayResultsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    replay: d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDto(a[0] ?? null),
    results: ((v) => many(v, d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayResultDto))(a[1] ?? null),
    withheld: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentRun_CaseAgentRunDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    accept: a[1] ?? null,
    reason: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAgentRun_CaseAgentRunDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    recommendedOutcomeId: a[1] ?? null,
    rationale: a[2] ?? null,
    evidence: a[3] ?? null,
    stateId: a[4] ?? null,
    overrideReason: a[5] ?? null,
    decidedUser: a[6] ?? null,
    decidedDate: a[7] ?? null,
    createdDate: a[8] ?? null,
    modelName: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    caseId: a[1] ?? null,
    likelihoodId: a[2] ?? null,
    reason: a[3] ?? null,
    computedLikelihoodProbability: a[4] ?? null,
    createdUser: a[5] ?? null,
    createdDate: a[6] ?? null,
    withdrawnDate: a[7] ?? null,
    mine: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    current: d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentDto(a[0] ?? null),
    history: ((v) => many(v, d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentWithdrawDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestCreateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    kind: a[1] ?? null,
    payloadJson: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestDetailDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    request: d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestDto(a[0] ?? null),
    definitionKey: a[1] ?? null,
    versionNumber: a[2] ?? null,
    diagramXml: a[3] ?? null,
    activities: ((v) => many(v, d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceActivityDto))(a[4] ?? null),
    engineReachable: a[5] ?? null,
    reviewers: ((v) => many(v, d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestReviewerDto))(a[6] ?? null),
    definitionName: a[7] ?? null,
    stepName: a[8] ?? null,
    waitingOnKind: a[9] ?? null,
    waitingOnName: a[10] ?? null,
    waitingSince: a[11] ?? null,
    approversKnown: a[12] ?? null,
    approverCount: a[13] ?? null,
    approvers: a[14] ?? null,
    requesterIsOnlyApprover: a[15] ?? null,
    viewerCanApprove: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    kind: a[2] ?? null,
    state: a[3] ?? null,
    payloadJson: a[4] ?? null,
    requester: a[5] ?? null,
    processInstanceId: a[6] ?? null,
    decidedUser: a[7] ?? null,
    decidedDate: a[8] ?? null,
    decisionReason: a[9] ?? null,
    errorCode: a[10] ?? null,
    createdDate: a[11] ?? null,
    expiresDate: a[12] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestReviewerDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    user: a[0] ?? null,
    date: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestSearchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    stateId: a[1] ?? null,
    kindId: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestWaitingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    caseKeyValue: a[2] ?? null,
    kind: a[3] ?? null,
    requester: a[4] ?? null,
    createdDate: a[5] ?? null,
    expiresDate: a[6] ?? null,
    definitionKey: a[7] ?? null,
    definitionName: a[8] ?? null,
    stepName: a[9] ?? null,
    waitingOnKind: a[10] ?? null,
    waitingOnName: a[11] ?? null,
    waitingSince: a[12] ?? null,
    approversKnown: a[13] ?? null,
    approverCount: a[14] ?? null,
    requesterIsOnlyApprover: a[15] ?? null,
    hasIncident: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestWithdrawDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    reason: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseFile_CaseFileDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    caseKey: a[2] ?? null,
    createdUser: a[3] ?? null,
    caseKeyValue: a[4] ?? null,
    caseId: a[5] ?? null,
    caseNoteId: a[6] ?? null,
    caseResearchId: a[7] ?? null,
    deletedDate: a[8] ?? null,
    deletedUser: a[9] ?? null,
    deleted: a[10] ?? null,
    name: a[11] ?? null,
    extension: a[12] ?? null,
    contentType: a[13] ?? null,
    size: a[14] ?? null,
    hash: a[15] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseFile_CaseFileUploadRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseKey: a[0] ?? null,
    caseKeyValue: a[1] ?? null,
    caseId: a[2] ?? null,
    caseNoteId: a[3] ?? null,
    caseResearchId: a[4] ?? null,
    fileName: a[5] ?? null,
    contentType: a[6] ?? null,
    content: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseLink_CaseLinkDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    otherCaseId: a[0] ?? null,
    caseKey: a[1] ?? null,
    caseKeyValue: a[2] ?? null,
    closedStatusId: a[3] ?? null,
    reason: a[4] ?? null,
    createdUser: a[5] ?? null,
    createdDate: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseLink_CaseLinkRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    otherCaseId: a[1] ?? null,
    reason: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseNote_CaseNoteDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    note: a[1] ?? null,
    actionId: a[2] ?? null,
    priorityId: a[3] ?? null,
    createdDate: a[4] ?? null,
    caseKey: a[5] ?? null,
    createdUser: a[6] ?? null,
    caseKeyValue: a[7] ?? null,
    caseId: a[8] ?? null,
    isFinding: a[9] ?? null,
    sourceId: a[10] ?? null,
    kindId: a[11] ?? null,
    version: a[12] ?? null,
    files: ((v) => many(v, d_Jube_Dto_Repository_CaseFile_CaseFileDto))(a[13] ?? null),
    payload: a[14] ?? null,
    fixedUser: a[15] ?? null,
    fixedDate: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseNote_CaseNoteFindingRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    isFinding: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseNote_CaseNoteNarrativeFixRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    fixed: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseNote_CaseNoteNarrativeRefreshRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseNote_CaseNoteNarrativeRefreshStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    available: a[0] ?? null,
    queued: a[1] ?? null,
    outcome: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseQaReview_CaseQaReviewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    analystVerdictId: a[1] ?? null,
    agentVerdictId: a[2] ?? null,
    comment: a[3] ?? null,
    reviewerUser: a[4] ?? null,
    createdDate: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseQaReview_CaseQaReviewStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    eligible: a[0] ?? null,
    hasRecommendation: a[1] ?? null,
    reviews: ((v) => many(v, d_Jube_Dto_Repository_CaseQaReview_CaseQaReviewDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportApprovalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    reportVersion: a[0] ?? null,
    decisionId: a[1] ?? null,
    note: a[2] ?? null,
    createdUser: a[3] ?? null,
    createdDate: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    note: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    caseId: a[1] ?? null,
    profileName: a[2] ?? null,
    profileVersion: a[3] ?? null,
    reportCode: a[4] ?? null,
    stateId: a[5] ?? null,
    currentVersion: a[6] ?? null,
    fiuReference: a[7] ?? null,
    createdUser: a[8] ?? null,
    createdDate: a[9] ?? null,
    submittedUser: a[10] ?? null,
    submittedDate: a[11] ?? null,
    fieldsJson: a[12] ?? null,
    versions: ((v) => many(v, d_Jube_Dto_Repository_CaseReport_CaseReportVersionDto))(a[13] ?? null),
    approvals: ((v) => many(v, d_Jube_Dto_Repository_CaseReport_CaseReportApprovalDto))(a[14] ?? null),
    feedback: ((v) => many(v, d_Jube_Dto_Repository_CaseReport_CaseReportFeedbackDto))(a[15] ?? null),
    issues: ((v) => many(v, d_Jube_Dto_Repository_CaseReport_CaseReportIssueDto))(a[16] ?? null),
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportFeedbackDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    reportVersion: a[0] ?? null,
    kindId: a[1] ?? null,
    message: a[2] ?? null,
    fieldPath: a[3] ?? null,
    receivedDate: a[4] ?? null,
    recordedUser: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportFeedbackRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    kindId: a[1] ?? null,
    message: a[2] ?? null,
    fieldPath: a[3] ?? null,
    receivedDate: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportIssueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    stage: a[0] ?? null,
    code: a[1] ?? null,
    message: a[2] ?? null,
    path: a[3] ?? null,
    line: a[4] ?? null,
    position: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportProfileDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    version: a[1] ?? null,
    description: a[2] ?? null,
    templateXml: a[3] ?? null,
    schemaDocuments: a[4] ?? null,
    codeLists: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportProfileResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    version: a[1] ?? null,
    issues: ((v) => many(v, d_Jube_Dto_Repository_CaseReport_CaseReportIssueDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportProfileSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    version: a[1] ?? null,
    description: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportSaveDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    fieldsJson: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportStartDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    profileName: a[1] ?? null,
    reportCode: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportSubmissionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    fiuReference: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseReport_CaseReportVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    supersedesVersion: a[1] ?? null,
    payloadSha256: a[2] ?? null,
    hasXml: a[3] ?? null,
    createdUser: a[4] ?? null,
    createdDate: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseResearch_CaseResearchByCaseKeyValueRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    value: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseResearch_CaseResearchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    caseKey: a[2] ?? null,
    caseKeyValue: a[3] ?? null,
    topic: a[4] ?? null,
    findings: a[5] ?? null,
    sourceId: a[6] ?? null,
    sources: ((v) => many(v, d_Jube_Dto_Repository_CaseResearch_CaseResearchSourceDto))(a[7] ?? null),
    files: ((v) => many(v, d_Jube_Dto_Repository_CaseFile_CaseFileDto))(a[8] ?? null),
    createdUser: a[9] ?? null,
    createdDate: a[10] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseResearch_CaseResearchSourceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    title: a[1] ?? null,
    url: a[2] ?? null,
    retrievedDate: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSearchFilter_CaseSearchFilterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    caseWorkflowGuid: a[1] ?? null,
    name: a[2] ?? null,
    filterJson: a[3] ?? null,
    selectJson: a[4] ?? null,
    sharedRoleRegistryGuid: a[5] ?? null,
    mine: a[6] ?? null,
    createdUser: a[7] ?? null,
    createdDate: a[8] ?? null,
    updatedUser: a[9] ?? null,
    updatedDate: a[10] ?? null,
    version: a[11] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionApprovalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    suppressionVersion: a[1] ?? null,
    decisionId: a[2] ?? null,
    note: a[3] ?? null,
    createdUser: a[4] ?? null,
    createdDate: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionAwaitingRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    limit: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionCountsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    countInCase: a[0] ?? null,
    firstSeenDate: a[1] ?? null,
    lastSeenDate: a[2] ?? null,
    widerCountStateId: a[3] ?? null,
    widerTransactions: a[4] ?? null,
    widerKeys: a[5] ?? null,
    widerCapped: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    note: a[1] ?? null,
    expiryDate: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    caseKey: a[2] ?? null,
    caseKeyValue: a[3] ?? null,
    overrideKey: a[4] ?? null,
    overrideKeyValue: a[5] ?? null,
    pathId: a[6] ?? null,
    reason: a[7] ?? null,
    expiryDate: a[8] ?? null,
    stateId: a[9] ?? null,
    standingId: a[10] ?? null,
    sourceId: a[11] ?? null,
    version: a[12] ?? null,
    approvalsRequired: a[13] ?? null,
    approvalsRecorded: a[14] ?? null,
    canDecide: a[15] ?? null,
    canRetract: a[16] ?? null,
    canResubmit: a[17] ?? null,
    then: d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionCountsDto(a[18] ?? null),
    now: d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionCountsDto(a[19] ?? null),
    targets: ((v) => many(v, d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTargetDto))(a[20] ?? null),
    transactions: ((v) => many(v, d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTransactionDto))(a[21] ?? null),
    approvals: ((v) => many(v, d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionApprovalDto))(a[22] ?? null),
    createdUser: a[23] ?? null,
    createdDate: a[24] ?? null,
    decidedUser: a[25] ?? null,
    decidedDate: a[26] ?? null,
    canApprove: a[27] ?? null,
    decideBlockId: a[28] ?? null,
    applyBlockId: a[29] ?? null,
    applyBlockPermissionId: a[30] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    pathId: a[1] ?? null,
    overrideKey: a[2] ?? null,
    overrideKeyValue: a[3] ?? null,
    reason: a[4] ?? null,
    expiryDate: a[5] ?? null,
    targets: ((v) => many(v, d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTargetRequestDto))(a[6] ?? null),
    archiveIds: a[7] ?? null,
    merge: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTargetDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    entityAnalysisModelName: a[2] ?? null,
    ruleName: a[3] ?? null,
    overrideKindId: a[4] ?? null,
    appliedOverrideId: a[5] ?? null,
    appliedDate: a[6] ?? null,
    standingId: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTargetRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelGuid: a[0] ?? null,
    ruleName: a[1] ?? null,
    overrideKindId: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTransactionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    archiveId: a[1] ?? null,
    referenceDate: a[2] ?? null,
    laneKey: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    stateId: a[1] ?? null,
    reason: a[2] ?? null,
    expiryDate: a[3] ?? null,
    updatedUser: a[4] ?? null,
    updatedDate: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseTag_CaseTagDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    name: a[2] ?? null,
    createdUser: a[3] ?? null,
    createdDate: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseTag_CaseTagMergeRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    tags: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflow_CaseWorkflowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    enableVisualisation: a[5] ?? null,
    visualisationRegistryGuid: a[6] ?? null,
    enableGraph: a[7] ?? null,
    graphRegistryGuid: a[8] ?? null,
    valueField: a[9] ?? null,
    typologySeverityId: a[10] ?? null,
    firstViewTargetMinutes: a[11] ?? null,
    ownershipTargetMinutes: a[12] ?? null,
    resolutionTargetMinutes: a[13] ?? null,
    riskKappa: a[14] ?? null,
    riskRho: a[15] ?? null,
    riskPriorStrength: a[16] ?? null,
    riskBaseRatePrior: a[17] ?? null,
    riskDeadlineLaneDays: a[18] ?? null,
    riskKeyHistoryHalfLifeDays: a[19] ?? null,
    riskImpactWeights: a[20] ?? null,
    riskMoneyBands: a[21] ?? null,
    riskQaSampleRate: a[22] ?? null,
    dailyGoal: a[23] ?? null,
    enableNarrative: a[24] ?? null,
    guid: a[25] ?? null,
    id: a[26] ?? null,
    createdDate: a[27] ?? null,
    createdUser: a[28] ?? null,
    updatedUser: a[29] ?? null,
    updatedDate: a[30] ?? null,
    version: a[31] ?? null,
    deletedUser: a[32] ?? null,
    deletedDate: a[33] ?? null,
    firstViewTargetInterval: a[34] ?? null,
    firstViewTargetValue: a[35] ?? null,
    ownershipTargetInterval: a[36] ?? null,
    ownershipTargetValue: a[37] ?? null,
    resolutionTargetInterval: a[38] ?? null,
    resolutionTargetValue: a[39] ?? null,
    riskDeadlineLaneInterval: a[40] ?? null,
    riskDeadlineLaneValue: a[41] ?? null,
    riskKeyHistoryHalfLifeInterval: a[42] ?? null,
    riskKeyHistoryHalfLifeValue: a[43] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowAction_CaseWorkflowActionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    enableHttpEndpoint: a[5] ?? null,
    httpEndpoint: a[6] ?? null,
    httpEndpointTypeId: a[7] ?? null,
    enableNotification: a[8] ?? null,
    notificationTypeId: a[9] ?? null,
    notificationDestination: a[10] ?? null,
    notificationSubject: a[11] ?? null,
    notificationBody: a[12] ?? null,
    sql: a[13] ?? null,
    guid: a[14] ?? null,
    id: a[15] ?? null,
    createdDate: a[16] ?? null,
    createdUser: a[17] ?? null,
    updatedUser: a[18] ?? null,
    updatedDate: a[19] ?? null,
    version: a[20] ?? null,
    deletedUser: a[21] ?? null,
    deletedDate: a[22] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowActionRole_CaseWorkflowActionRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowActionGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowChecklist_CaseWorkflowChecklistDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowStatusId: a[0] ?? null,
    caseWorkflowStatusGuid: a[1] ?? null,
    name: a[2] ?? null,
    priority: a[3] ?? null,
    active: a[4] ?? null,
    guid: a[5] ?? null,
    id: a[6] ?? null,
    createdDate: a[7] ?? null,
    createdUser: a[8] ?? null,
    updatedUser: a[9] ?? null,
    updatedDate: a[10] ?? null,
    version: a[11] ?? null,
    deletedUser: a[12] ?? null,
    deletedDate: a[13] ?? null,
    description: a[14] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowChecklistItem_CaseWorkflowChecklistItemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    caseWorkflowChecklistGuid: a[1] ?? null,
    name: a[2] ?? null,
    priority: a[3] ?? null,
    active: a[4] ?? null,
    enableShow: a[5] ?? null,
    showSql: a[6] ?? null,
    enableValidation: a[7] ?? null,
    validateSql: a[8] ?? null,
    validateMessage: a[9] ?? null,
    slaMinutes: a[10] ?? null,
    guid: a[11] ?? null,
    id: a[12] ?? null,
    createdDate: a[13] ?? null,
    createdUser: a[14] ?? null,
    updatedUser: a[15] ?? null,
    updatedDate: a[16] ?? null,
    version: a[17] ?? null,
    deletedUser: a[18] ?? null,
    deletedDate: a[19] ?? null,
    description: a[20] ?? null,
    slaInterval: a[21] ?? null,
    slaValue: a[22] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowChecklistItem_CaseWorkflowChecklistItemTestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    conditionId: a[1] ?? null,
    caseKey: a[2] ?? null,
    caseKeyValue: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowChecklistItem_CaseWorkflowChecklistItemTestResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    passed: a[0] ?? null,
    code: a[1] ?? null,
    message: a[2] ?? null,
    milliseconds: a[3] ?? null,
    caseId: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowDisplay_CaseWorkflowDisplayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    html: a[5] ?? null,
    enableHttpEndpoint: a[6] ?? null,
    httpEndpoint: a[7] ?? null,
    httpEndpointTypeId: a[8] ?? null,
    enableNotification: a[9] ?? null,
    notificationType: a[10] ?? null,
    notificationDestination: a[11] ?? null,
    notificationSubject: a[12] ?? null,
    notificationBody: a[13] ?? null,
    sql: a[14] ?? null,
    guid: a[15] ?? null,
    id: a[16] ?? null,
    createdDate: a[17] ?? null,
    createdUser: a[18] ?? null,
    updatedUser: a[19] ?? null,
    updatedDate: a[20] ?? null,
    version: a[21] ?? null,
    deletedUser: a[22] ?? null,
    deletedDate: a[23] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowDisplayRole_CaseWorkflowDisplayRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowDisplayGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFilter_CaseWorkflowFilterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    selectJson: a[5] ?? null,
    filterJson: a[6] ?? null,
    filterTokens: a[7] ?? null,
    enableHttpEndpoint: a[8] ?? null,
    httpEndpoint: a[9] ?? null,
    httpEndpointTypeId: a[10] ?? null,
    enableNotification: a[11] ?? null,
    notificationType: a[12] ?? null,
    notificationDestination: a[13] ?? null,
    notificationSubject: a[14] ?? null,
    notificationBody: a[15] ?? null,
    guid: a[16] ?? null,
    id: a[17] ?? null,
    createdDate: a[18] ?? null,
    createdUser: a[19] ?? null,
    updatedUser: a[20] ?? null,
    updatedDate: a[21] ?? null,
    version: a[22] ?? null,
    deletedUser: a[23] ?? null,
    deletedDate: a[24] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFilterRole_CaseWorkflowFilterRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowFilterGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowForm_CaseWorkflowFormDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    html: a[5] ?? null,
    enableHttpEndpoint: a[6] ?? null,
    httpEndpoint: a[7] ?? null,
    httpEndpointTypeId: a[8] ?? null,
    enableNotification: a[9] ?? null,
    notificationTypeId: a[10] ?? null,
    notificationDestination: a[11] ?? null,
    notificationSubject: a[12] ?? null,
    notificationBody: a[13] ?? null,
    sql: a[14] ?? null,
    guid: a[15] ?? null,
    id: a[16] ?? null,
    createdDate: a[17] ?? null,
    createdUser: a[18] ?? null,
    updatedUser: a[19] ?? null,
    updatedDate: a[20] ?? null,
    version: a[21] ?? null,
    deletedUser: a[22] ?? null,
    deletedDate: a[23] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFormEntry_CaseWorkflowFormEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    payload: a[1] ?? null,
    createdDate: a[2] ?? null,
    createdUser: a[3] ?? null,
    caseKey: a[4] ?? null,
    caseId: a[5] ?? null,
    caseWorkflowFormId: a[6] ?? null,
    caseKeyValue: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFormEntryValue_CaseWorkflowFormEntryValueDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    value: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFormRole_CaseWorkflowFormRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowFormGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFormValidator_CaseWorkflowFormValidatorDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    caseWorkflowFormGuid: a[1] ?? null,
    name: a[2] ?? null,
    active: a[3] ?? null,
    fieldName: a[4] ?? null,
    kindId: a[5] ?? null,
    argument1: a[6] ?? null,
    argument2: a[7] ?? null,
    sql: a[8] ?? null,
    message: a[9] ?? null,
    guid: a[10] ?? null,
    id: a[11] ?? null,
    createdDate: a[12] ?? null,
    createdUser: a[13] ?? null,
    updatedUser: a[14] ?? null,
    updatedDate: a[15] ?? null,
    version: a[16] ?? null,
    deletedUser: a[17] ?? null,
    deletedDate: a[18] ?? null,
    description: a[19] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFormValidator_CaseWorkflowFormValidatorTestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseKey: a[1] ?? null,
    values: a[2] ?? null,
    caseKeyValue: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowFormValidator_CaseWorkflowFormValidatorTestResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    passed: a[0] ?? null,
    code: a[1] ?? null,
    message: a[2] ?? null,
    milliseconds: a[3] ?? null,
    caseId: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowMacro_CaseWorkflowMacroDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    imageLocation: a[6] ?? null,
    enableHttpEndpoint: a[7] ?? null,
    httpEndpoint: a[8] ?? null,
    httpEndpointTypeId: a[9] ?? null,
    enableNotification: a[10] ?? null,
    notificationTypeId: a[11] ?? null,
    notificationDestination: a[12] ?? null,
    notificationSubject: a[13] ?? null,
    notificationBody: a[14] ?? null,
    sql: a[15] ?? null,
    guid: a[16] ?? null,
    id: a[17] ?? null,
    createdDate: a[18] ?? null,
    createdUser: a[19] ?? null,
    updatedUser: a[20] ?? null,
    updatedDate: a[21] ?? null,
    version: a[22] ?? null,
    deletedUser: a[23] ?? null,
    deletedDate: a[24] ?? null,
    successMessage: a[25] ?? null,
    failureMessage: a[26] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowMacroRole_CaseWorkflowMacroRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowMacroGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowPriority_CaseWorkflowPriorityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowRole_CaseWorkflowRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowStatus_CaseWorkflowStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    name: a[1] ?? null,
    active: a[2] ?? null,
    locked: a[3] ?? null,
    priority: a[4] ?? null,
    outcomeId: a[5] ?? null,
    maxDwellMinutes: a[6] ?? null,
    escalationTriggerId: a[7] ?? null,
    escalationThreshold: a[8] ?? null,
    escalationTargetCaseWorkflowStatusGuid: a[9] ?? null,
    escalationReleaseLock: a[10] ?? null,
    foreColor: a[11] ?? null,
    backColor: a[12] ?? null,
    enableHttpEndpoint: a[13] ?? null,
    httpEndpoint: a[14] ?? null,
    httpEndpointTypeId: a[15] ?? null,
    enableNotification: a[16] ?? null,
    notificationTypeId: a[17] ?? null,
    notificationDestination: a[18] ?? null,
    notificationSubject: a[19] ?? null,
    notificationBody: a[20] ?? null,
    sql: a[21] ?? null,
    guid: a[22] ?? null,
    id: a[23] ?? null,
    createdDate: a[24] ?? null,
    createdUser: a[25] ?? null,
    updatedUser: a[26] ?? null,
    updatedDate: a[27] ?? null,
    version: a[28] ?? null,
    deletedUser: a[29] ?? null,
    deletedDate: a[30] ?? null,
    description: a[31] ?? null,
    maxDwellInterval: a[32] ?? null,
    maxDwellValue: a[33] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowStatusRole_CaseWorkflowStatusRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowStatusGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    name: a[1] ?? null,
    active: a[2] ?? null,
    locked: a[3] ?? null,
    sourceGuid: a[4] ?? null,
    displayName: a[5] ?? null,
    sourceKindId: a[6] ?? null,
    roleId: a[7] ?? null,
    segment: a[8] ?? null,
    boldLineMatched: a[9] ?? null,
    boldLineFormatForeColor: a[10] ?? null,
    boldLineFormatBackColor: a[11] ?? null,
    conditionalRegularExpressionFormatting: a[12] ?? null,
    regularExpression: a[13] ?? null,
    conditionalFormatForeColor: a[14] ?? null,
    foreRowColorScope: a[15] ?? null,
    conditionalFormatBackColor: a[16] ?? null,
    backRowColorScope: a[17] ?? null,
    guid: a[18] ?? null,
    id: a[19] ?? null,
    createdDate: a[20] ?? null,
    createdUser: a[21] ?? null,
    updatedUser: a[22] ?? null,
    updatedDate: a[23] ?? null,
    version: a[24] ?? null,
    deletedUser: a[25] ?? null,
    deletedDate: a[26] ?? null,
    description: a[27] ?? null,
    sourceMemberId: a[28] ?? null,
    compositionKindId: a[29] ?? null,
    composition: a[30] ?? null,
    legacyXPath: a[31] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    name: a[1] ?? null,
    label: a[2] ?? null,
    kindId: a[3] ?? null,
    dataTypeId: a[4] ?? null,
    archiveKey: a[5] ?? null,
    memberId: a[6] ?? null,
    id: a[7] ?? null,
    group: a[8] ?? null,
    path: a[9] ?? null,
    entity: a[10] ?? null,
    memberName: a[11] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rowCount: a[0] ?? null,
    members: ((v) => many(v, d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewMemberDto))(a[1] ?? null),
    result: d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewMemberDto(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewMemberDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    memberId: a[1] ?? null,
    memberName: a[2] ?? null,
    path: a[3] ?? null,
    dataTypeId: a[4] ?? null,
    coverage: a[5] ?? null,
    samples: a[6] ?? null,
    masked: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowId: a[0] ?? null,
    sourceGuid: a[1] ?? null,
    sourceMemberId: a[2] ?? null,
    limit: a[3] ?? null,
    compositionKindId: a[4] ?? null,
    composition: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_CaseWorkflowXPathRole_CaseWorkflowXPathRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseWorkflowXPathGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_DefaultProvision_DefaultProvisionAreaRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    areaId: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_DefaultProvision_DefaultProvisionResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    areaId: a[0] ?? null,
    copied: a[1] ?? null,
    replaced: a[2] ?? null,
    kept: a[3] ?? null,
    renamed: a[4] ?? null,
    skipped: a[5] ?? null,
    keptNames: a[6] ?? null,
    renamedNames: a[7] ?? null,
    skippedNames: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_DefaultProvision_DefaultProvisionStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    areaId: a[0] ?? null,
    provisioned: a[1] ?? null,
    provisionedDate: a[2] ?? null,
    provisionedUser: a[3] ?? null,
    resetDate: a[4] ?? null,
    resetUser: a[5] ?? null,
    templateCount: a[6] ?? null,
    pristineCount: a[7] ?? null,
    editedCount: a[8] ?? null,
    missingCount: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_DynamicSqlQueryLog_DynamicSqlQueryLogDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    createdUser: a[2] ?? null,
    outcome: a[3] ?? null,
    rowCount: a[4] ?? null,
    durationMs: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityAnalysisModelGraphRecall_EntityAnalysisModelGraphRecallDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    requestXPathName: a[5] ?? null,
    nodeKey: a[6] ?? null,
    counterpartName: a[7] ?? null,
    graphRegistryGuid: a[8] ?? null,
    responsePayload: a[9] ?? null,
    reportTable: a[10] ?? null,
    id: a[11] ?? null,
    createdDate: a[12] ?? null,
    createdUser: a[13] ?? null,
    updatedUser: a[14] ?? null,
    updatedDate: a[15] ?? null,
    version: a[16] ?? null,
    deletedUser: a[17] ?? null,
    deletedDate: a[18] ?? null,
    description: a[19] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityAnalysisModelGraphRecall_EntityAnalysisModelGraphRecallFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    label: a[1] ?? null,
    reportTable: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityAnalysisModelReleaseHook_EntityAnalysisModelReleaseHookDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    name: a[1] ?? null,
    active: a[2] ?? null,
    locked: a[3] ?? null,
    sourceField: a[4] ?? null,
    sourceValue: a[5] ?? null,
    releaseUrl: a[6] ?? null,
    refuseUrl: a[7] ?? null,
    httpEndpointTypeId: a[8] ?? null,
    body: a[9] ?? null,
    headerName: a[10] ?? null,
    credentialVariable: a[11] ?? null,
    guid: a[12] ?? null,
    id: a[13] ?? null,
    createdDate: a[14] ?? null,
    createdUser: a[15] ?? null,
    updatedUser: a[16] ?? null,
    updatedDate: a[17] ?? null,
    version: a[18] ?? null,
    deletedUser: a[19] ?? null,
    deletedDate: a[20] ?? null,
    description: a[21] ?? null,
    enableNotification: a[22] ?? null,
    notificationTypeId: a[23] ?? null,
    notificationDestination: a[24] ?? null,
    releaseNotificationSubject: a[25] ?? null,
    releaseNotificationBody: a[26] ?? null,
    refuseNotificationSubject: a[27] ?? null,
    refuseNotificationBody: a[28] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityAnalysisModelRole_EntityAnalysisModelRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityAnalysisModelGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityAnalysisModelSvirfd_EntityAnalysisModelSvirfdDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityAnalysisModelId: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    requestXPathName: a[5] ?? null,
    responsePayload: a[6] ?? null,
    reportTable: a[7] ?? null,
    id: a[8] ?? null,
    createdDate: a[9] ?? null,
    createdUser: a[10] ?? null,
    updatedUser: a[11] ?? null,
    updatedDate: a[12] ?? null,
    version: a[13] ?? null,
    deletedUser: a[14] ?? null,
    deletedDate: a[15] ?? null,
    narrative: a[16] ?? null,
    description: a[17] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityAnalysisModelSvirfd_EntityAnalysisModelSvirfdFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    label: a[1] ?? null,
    ip: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityAnalysisModelSynchronisationSchedule_EntityAnalysisModelSynchronisationScheduleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    scheduleDate: a[1] ?? null,
    entityAnalysisModelId: a[2] ?? null,
    tenantRegistryId: a[3] ?? null,
    createdUser: a[4] ?? null,
    createdDate: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingByKeyRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    keyName: a[0] ?? null,
    keyValue: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    note: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    keyName: a[0] ?? null,
    keyValue: a[1] ?? null,
    version: a[2] ?? null,
    tierId: a[3] ?? null,
    score: a[4] ?? null,
    sourceId: a[5] ?? null,
    reason: a[6] ?? null,
    reviewByDate: a[7] ?? null,
    createdUser: a[8] ?? null,
    createdDate: a[9] ?? null,
    openCaseId: a[10] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingEvidenceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    closedCases: a[0] ?? null,
    confirmedCases: a[1] ?? null,
    confirmedWithinYear: a[2] ?? null,
    newestConfirmedDate: a[3] ?? null,
    openCases: a[4] ?? null,
    distanceToConfirmed: a[5] ?? null,
    sanctionMatches: a[6] ?? null,
    sanctionMatchesNotExempted: a[7] ?? null,
    suggestedTierId: a[8] ?? null,
    factorIds: a[9] ?? null,
    openCaseId: a[10] ?? null,
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingHistoryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    current: d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingDto(a[0] ?? null),
    history: ((v) => many(v, d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingImportDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ratings: ((v) => many(v, d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingDto))(a[0] ?? null),
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingImportResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    written: a[0] ?? null,
    unchanged: a[1] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    keyName: a[1] ?? null,
    keyValue: a[2] ?? null,
    tierId: a[3] ?? null,
    score: a[4] ?? null,
    reviewByDate: a[5] ?? null,
    reason: a[6] ?? null,
    basedOnVersion: a[7] ?? null,
    stateId: a[8] ?? null,
    resultingVersion: a[9] ?? null,
    requestedUser: a[10] ?? null,
    requestedDate: a[11] ?? null,
    decidedUser: a[12] ?? null,
    decidedDate: a[13] ?? null,
    decisionNote: a[14] ?? null,
    suggestedTierId: a[15] ?? null,
    evidence: d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingEvidenceDto(a[16] ?? null),
  }
}

function d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    instance: a[1] ?? null,
    key: a[2] ?? null,
    value: a[3] ?? null,
    sourceId: a[4] ?? null,
    overrideValue: a[5] ?? null,
    reportedDate: a[6] ?? null,
    version: a[7] ?? null,
    updatedDate: a[8] ?? null,
    updatedUser: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: a[0] ?? null,
    reportedDate: a[1] ?? null,
    settingCount: a[2] ?? null,
    overrideCount: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingOverrideRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: a[0] ?? null,
    key: a[1] ?? null,
    overrideValue: a[2] ?? null,
    allInstances: a[3] ?? null,
    version: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: a[0] ?? null,
    key: a[1] ?? null,
    overrideValue: a[2] ?? null,
    version: a[3] ?? null,
    actionId: a[4] ?? null,
    allInstances: a[5] ?? null,
    createdDate: a[6] ?? null,
    createdUser: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_Erasure_ErasureDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    note: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_Erasure_ErasurePreviewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    archiveRows: a[0] ?? null,
    refusalReasonId: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_Erasure_ErasureRequestCreateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    keyName: a[0] ?? null,
    keyValue: a[1] ?? null,
    reason: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_Erasure_ErasureRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    keyName: a[1] ?? null,
    keyValue: a[2] ?? null,
    reason: a[3] ?? null,
    stateId: a[4] ?? null,
    refusalReasonId: a[5] ?? null,
    archiveRowsFound: a[6] ?? null,
    archiveRowsRemoved: a[7] ?? null,
    graphNodesRemoved: a[8] ?? null,
    graphEdgesRemoved: a[9] ?? null,
    casePayloadsNulled: a[10] ?? null,
    requestedUser: a[11] ?? null,
    requestedDate: a[12] ?? null,
    decidedUser: a[13] ?? null,
    decidedDate: a[14] ?? null,
    decisionNote: a[15] ?? null,
    executedDate: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_Erasure_ErasureSubjectDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    keyName: a[0] ?? null,
    keyValue: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_Erasure_ErasureSubjectExportDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    keyName: a[0] ?? null,
    keyValue: a[1] ?? null,
    generatedDate: a[2] ?? null,
    generatedUser: a[3] ?? null,
    truncated: a[4] ?? null,
    transactions: ((v) => many(v, d_Jube_Dto_Repository_Erasure_ErasureSubjectExportTransactionDto))(a[5] ?? null),
  }
}

function d_Jube_Dto_Repository_Erasure_ErasureSubjectExportTransactionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entryGuid: a[0] ?? null,
    modelId: a[1] ?? null,
    referenceDate: a[2] ?? null,
    createdDate: a[3] ?? null,
    json: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ExhaustiveSearchInstancePromotedTrialInstance_ExhaustiveSearchInstancePromotedTrialInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    active: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_FirstResponderInstance_FirstResponderInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    statusId: a[1] ?? null,
    windowFromDate: a[2] ?? null,
    windowToDate: a[3] ?? null,
    checksEvaluated: a[4] ?? null,
    alertCount: a[5] ?? null,
    noteCount: a[6] ?? null,
    sourcesFailed: a[7] ?? null,
    resultsDropped: a[8] ?? null,
    catalogueHash: a[9] ?? null,
    progress: a[10] ?? null,
    error: a[11] ?? null,
    createdUser: a[12] ?? null,
    createdDate: a[13] ?? null,
    startedDate: a[14] ?? null,
    completedDate: a[15] ?? null,
    contrastFromDate: a[16] ?? null,
    contrastToDate: a[17] ?? null,
    newAlertCount: a[18] ?? null,
    thresholdHash: a[19] ?? null,
    cancelRequested: a[20] ?? null,
  }
}

function d_Jube_Dto_Repository_FirstResponderInstance_FirstResponderInstanceRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    windowFromDate: a[0] ?? null,
    windowToDate: a[1] ?? null,
    contrastFromDate: a[2] ?? null,
    contrastToDate: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_FirstResponderInstance_FirstResponderInstanceResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    checkKey: a[1] ?? null,
    title: a[2] ?? null,
    meaning: a[3] ?? null,
    familyId: a[4] ?? null,
    severityId: a[5] ?? null,
    subject: a[6] ?? null,
    value: a[7] ?? null,
    threshold: a[8] ?? null,
    comparisonId: a[9] ?? null,
    thresholdSourceId: a[10] ?? null,
    unit: a[11] ?? null,
    sampleCount: a[12] ?? null,
    baselineMean: a[13] ?? null,
    baselineStandardDeviation: a[14] ?? null,
    createdDate: a[15] ?? null,
    contrastValue: a[16] ?? null,
    contrastMatched: a[17] ?? null,
  }
}

function d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdChangeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    overrideValue: a[0] ?? null,
    active: a[1] ?? null,
    changeNote: a[2] ?? null,
    expectedVersion: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdListDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    overrideCount: a[0] ?? null,
    mutedCount: a[1] ?? null,
    thresholds: ((v) => many(v, d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdViewDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdRevertDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    changeNote: a[1] ?? null,
    expectedVersion: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    version: a[0] ?? null,
    actionId: a[1] ?? null,
    overrideValue: a[2] ?? null,
    active: a[3] ?? null,
    revertedFromVersion: a[4] ?? null,
    changeNote: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdViewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    familyId: a[1] ?? null,
    severityId: a[2] ?? null,
    title: a[3] ?? null,
    meaning: a[4] ?? null,
    unit: a[5] ?? null,
    comparisonId: a[6] ?? null,
    default: a[7] ?? null,
    overrideValue: a[8] ?? null,
    effectiveValue: a[9] ?? null,
    sourceId: a[10] ?? null,
    active: a[11] ?? null,
    isSet: a[12] ?? null,
    valueEditable: a[13] ?? null,
    orphaned: a[14] ?? null,
    min: a[15] ?? null,
    max: a[16] ?? null,
    version: a[17] ?? null,
    updatedUser: a[18] ?? null,
    updatedDate: a[19] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistry_GraphRegistryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    active: a[1] ?? null,
    locked: a[2] ?? null,
    contextKindId: a[3] ?? null,
    defaultLayoutId: a[4] ?? null,
    defaultHops: a[5] ?? null,
    defaultWindowDays: a[6] ?? null,
    renderCap: a[7] ?? null,
    hubPolicyId: a[8] ?? null,
    guid: a[9] ?? null,
    id: a[10] ?? null,
    createdDate: a[11] ?? null,
    createdUser: a[12] ?? null,
    updatedUser: a[13] ?? null,
    updatedDate: a[14] ?? null,
    version: a[15] ?? null,
    deletedUser: a[16] ?? null,
    deletedDate: a[17] ?? null,
    description: a[18] ?? null,
    defaultWindowInterval: a[19] ?? null,
    defaultWindowValue: a[20] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    graphRegistryId: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    kindId: a[5] ?? null,
    fromKey: a[6] ?? null,
    toKey: a[7] ?? null,
    fromNodeKey: a[8] ?? null,
    toNodeKey: a[9] ?? null,
    amountKey: a[10] ?? null,
    minimumAmount: a[11] ?? null,
    halfLifeDays: a[12] ?? null,
    kindPrior: a[13] ?? null,
    hubThreshold: a[14] ?? null,
    hard: a[15] ?? null,
    restricted: a[16] ?? null,
    id: a[17] ?? null,
    createdDate: a[18] ?? null,
    createdUser: a[19] ?? null,
    updatedUser: a[20] ?? null,
    updatedDate: a[21] ?? null,
    version: a[22] ?? null,
    deletedUser: a[23] ?? null,
    deletedDate: a[24] ?? null,
    iconName: a[25] ?? null,
    fromNodeIcon: a[26] ?? null,
    toNodeIcon: a[27] ?? null,
    description: a[28] ?? null,
    entityAnalysisModelGuid: a[29] ?? null,
    entityAnalysisModelName: a[30] ?? null,
    toSameAsFrom: a[31] ?? null,
    joinNodes: a[32] ?? null,
    halfLifeInterval: a[33] ?? null,
    halfLifeValue: a[34] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeFieldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    label: a[1] ?? null,
    reportTable: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeIconDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    label: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    label: a[1] ?? null,
    models: a[2] ?? null,
    unflaggedModels: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    name: a[1] ?? null,
    archiveKeyFields: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    label: a[1] ?? null,
    fields: a[2] ?? null,
    models: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_GraphRegistryRole_GraphRegistryRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    graphRegistryGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ModelApprovalProcess_ModelApprovalProcessDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityGuid: a[1] ?? null,
    definitionKey: a[2] ?? null,
    enabled: a[3] ?? null,
    requiredApprovers: a[4] ?? null,
    allowOutside: a[5] ?? null,
    definitionName: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_PermissionSpecification_PermissionSpecificationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_PlatformHold_PlatformHoldDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    held: a[0] ?? null,
    reason: a[1] ?? null,
    version: a[2] ?? null,
    updatedDate: a[3] ?? null,
    updatedUser: a[4] ?? null,
    nodes: ((v) => many(v, d_Jube_Dto_Repository_PlatformHold_PlatformHoldNodeDto))(a[5] ?? null),
  }
}

function d_Jube_Dto_Repository_PlatformHold_PlatformHoldNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: a[0] ?? null,
    reportedDate: a[1] ?? null,
    appliedVersion: a[2] ?? null,
    held: a[3] ?? null,
    invokeInFlight: a[4] ?? null,
    jobsRunning: a[5] ?? null,
    requestsInFlight: a[6] ?? null,
    quiesced: a[7] ?? null,
    stopped: a[8] ?? null,
    notResponding: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_PlatformHold_PlatformHoldRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    held: a[0] ?? null,
    reason: a[1] ?? null,
    version: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_PlatformHold_PlatformHoldStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    held: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_PlatformHold_PlatformHoldVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    held: a[0] ?? null,
    reason: a[1] ?? null,
    version: a[2] ?? null,
    createdDate: a[3] ?? null,
    createdUser: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationDiffChangeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    property: a[0] ?? null,
    before: a[1] ?? null,
    after: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationDiffDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    diffKindId: a[1] ?? null,
    left: d_Jube_Dto_Repository_Preservation_PreservationDiffSideDto(a[2] ?? null),
    right: d_Jube_Dto_Repository_Preservation_PreservationDiffSideDto(a[3] ?? null),
    identical: a[4] ?? null,
    added: a[5] ?? null,
    removed: a[6] ?? null,
    changed: a[7] ?? null,
    unchanged: a[8] ?? null,
    referencesIgnored: a[9] ?? null,
    truncated: a[10] ?? null,
    sections: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationDiffSectionDto))(a[11] ?? null),
    entries: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationDiffEntryDto))(a[12] ?? null),
    largeSectionsNotCompared: a[13] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationDiffEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    section: a[0] ?? null,
    path: a[1] ?? null,
    kindId: a[2] ?? null,
    changes: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationDiffChangeDto))(a[3] ?? null),
    nestedCount: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationDiffRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    leftSnapshotId: a[0] ?? null,
    rightSnapshotId: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationDiffSectionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    added: a[1] ?? null,
    removed: a[2] ?? null,
    changed: a[3] ?? null,
    unchanged: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationDiffSideDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    snapshotId: a[0] ?? null,
    label: a[1] ?? null,
    createdDate: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationImportExportOptionsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    password: a[0] ?? null,
    exhaustive: a[1] ?? null,
    lists: a[2] ?? null,
    dictionaries: a[3] ?? null,
    visualisations: a[4] ?? null,
    roles: a[5] ?? null,
    advancedAnalytics: a[6] ?? null,
    exhaustiveTrainingDetail: a[7] ?? null,
    datasetUploadContent: a[8] ?? null,
    exhaustiveDatasetRows: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationImportPreviewDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    diff: d_Jube_Dto_Repository_Preservation_PreservationDiffDto(a[0] ?? null),
    packageVersion: a[1] ?? null,
    packageGuid: a[2] ?? null,
    warnings: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationImportWarningDto))(a[3] ?? null),
    blockers: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationImportWarningDto))(a[4] ?? null),
    orphanedUsers: d_Jube_Dto_Repository_Preservation_PreservationOrphanedUsersDto(a[5] ?? null),
    optionsRecorded: a[6] ?? null,
    options: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationImportRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    password: a[0] ?? null,
    fileName: a[1] ?? null,
    package: a[2] ?? null,
    skipInvalidProcessDefinitions: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationImportResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    skippedProcessDefinitions: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationSkippedProcessDefinitionDto))(a[0] ?? null),
    warnings: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationImportWarningDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationImportWarningDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    message: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationOrphanedUsersDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    count: a[0] ?? null,
    names: a[1] ?? null,
    importerStaysActive: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationRefusalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    message: a[0] ?? null,
    definitionKey: a[1] ?? null,
    codes: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationSkippedProcessDefinitionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    definitionKey: a[0] ?? null,
    versionNumber: a[1] ?? null,
    codes: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sections: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationSummarySectionDto))(a[0] ?? null),
    totalBytes: a[1] ?? null,
    minimumPasswordLength: a[2] ?? null,
    maximumExportBytes: a[3] ?? null,
    warnings: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationImportWarningDto))(a[4] ?? null),
  }
}

function d_Jube_Dto_Repository_Preservation_PreservationSummarySectionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    count: a[1] ?? null,
    rows: a[2] ?? null,
    bytes: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_PreservationOperation_PreservationOperationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    preservationOperationKindId: a[1] ?? null,
    statusId: a[2] ?? null,
    packageGuid: a[3] ?? null,
    createdUser: a[4] ?? null,
    createdDate: a[5] ?? null,
    startDate: a[6] ?? null,
    endDate: a[7] ?? null,
    errorMessage: a[8] ?? null,
    refusal: d_Jube_Dto_Repository_Preservation_PreservationRefusalDto(a[9] ?? null),
    preview: d_Jube_Dto_Repository_Preservation_PreservationImportPreviewDto(a[10] ?? null),
    import: d_Jube_Dto_Repository_Preservation_PreservationImportResultDto(a[11] ?? null),
    exportWarnings: ((v) => many(v, d_Jube_Dto_Repository_Preservation_PreservationImportWarningDto))(a[12] ?? null),
    cancelRequested: a[13] ?? null,
  }
}

function d_Jube_Dto_Repository_PreservationOperation_PreservationOperationRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    preservationOperationKindId: a[0] ?? null,
    packageGuid: a[1] ?? null,
    password: a[2] ?? null,
    skipInvalidProcessDefinitions: a[3] ?? null,
    export: d_Jube_Dto_Repository_Preservation_PreservationImportExportOptionsDto(a[4] ?? null),
  }
}

function d_Jube_Dto_Repository_PreservationPackage_PreservationPackageChunkDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sequence: a[0] ?? null,
    content: a[1] ?? null,
    sha256: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_PreservationPackage_PreservationPackageCreateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    fileName: a[0] ?? null,
    sizeBytes: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_PreservationPackage_PreservationPackageDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    preservationPackageSourceId: a[1] ?? null,
    statusId: a[2] ?? null,
    fileName: a[3] ?? null,
    sizeBytes: a[4] ?? null,
    receivedBytes: a[5] ?? null,
    chunkBytes: a[6] ?? null,
    chunkCount: a[7] ?? null,
    receivedChunks: a[8] ?? null,
    expiryDate: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_PreservationSnapshot_PreservationSnapshotDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    snapshotSourceId: a[2] ?? null,
    name: a[3] ?? null,
    exportVersion: a[4] ?? null,
    exportGuid: a[5] ?? null,
    entityAnalysisModelCount: a[6] ?? null,
    bytes: a[7] ?? null,
    inError: a[8] ?? null,
    createdUser: a[9] ?? null,
    createdDate: a[10] ?? null,
    completedDate: a[11] ?? null,
  }
}

function d_Jube_Dto_Repository_PreservationSnapshot_PreservationSnapshotRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    snapshotSourceId: a[1] ?? null,
    lists: a[2] ?? null,
    dictionaries: a[3] ?? null,
    visualisations: a[4] ?? null,
    roles: a[5] ?? null,
    advancedAnalytics: a[6] ?? null,
    exhaustiveTrainingDetail: a[7] ?? null,
    datasetUploadContent: a[8] ?? null,
    exhaustiveDatasetRows: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestBranchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    flowId: a[0] ?? null,
    name: a[1] ?? null,
    fromElementId: a[2] ?? null,
    fromName: a[3] ?? null,
    count: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestCountDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    elementId: a[0] ?? null,
    name: a[1] ?? null,
    count: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    content: a[0] ?? null,
    caseWorkflowGuid: a[1] ?? null,
    caseWorkflowStatusGuid: a[2] ?? null,
    sampleSize: a[3] ?? null,
    from: a[4] ?? null,
    to: a[5] ?? null,
    variables: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[6] ?? null),
    weights: ((v) => many(v, d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestWeightDto))(a[7] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ran: a[0] ?? null,
    findings: ((v) => many(v, d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionGuardFindingDto))(a[1] ?? null),
    sampled: a[2] ?? null,
    completed: a[3] ?? null,
    stopped: a[4] ?? null,
    outcomes: ((v) => many(v, d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestCountDto))(a[5] ?? null),
    branches: ((v) => many(v, d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestBranchDto))(a[6] ?? null),
    neverReached: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunUnreachedDto))(a[7] ?? null),
    stoppedCases: ((v) => many(v, d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestStoppedDto))(a[8] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestStoppedDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    caseKeyValue: a[1] ?? null,
    elementId: a[2] ?? null,
    code: a[3] ?? null,
    message: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestVersionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseWorkflowGuid: a[0] ?? null,
    caseWorkflowStatusGuid: a[1] ?? null,
    sampleSize: a[2] ?? null,
    from: a[3] ?? null,
    to: a[4] ?? null,
    variables: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[5] ?? null),
    weights: ((v) => many(v, d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestWeightDto))(a[6] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestWeightDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    elementId: a[0] ?? null,
    key: a[1] ?? null,
    weight: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestWorkflowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    name: a[1] ?? null,
    statuses: ((v) => many(v, d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestStatusDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessBinding_ProcessBindingChoiceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBinding_ProcessBindingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    entityKind: a[1] ?? null,
    entityGuid: a[2] ?? null,
    entityName: a[3] ?? null,
    definitionKey: a[4] ?? null,
    mode: a[5] ?? null,
    variableMapping: a[6] ?? null,
    reEntrant: a[7] ?? null,
    enabled: a[8] ?? null,
    decisionKindId: a[9] ?? null,
    completionPolicyId: a[10] ?? null,
    expireAfterHours: a[11] ?? null,
    requiredApprovers: a[12] ?? null,
    allowOutside: a[13] ?? null,
    definitionName: a[14] ?? null,
    expireAfterInterval: a[15] ?? null,
    expireAfterValue: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessBinding_ProcessBindingProcessDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    definitionKey: a[0] ?? null,
    name: a[1] ?? null,
    processTypeId: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    caseId: a[1] ?? null,
    processInstanceId: a[2] ?? null,
    stepKey: a[3] ?? null,
    decisionKey: a[4] ?? null,
    definitionVersion: a[5] ?? null,
    inputs: ((v) => many(v, d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogInputDto))(a[6] ?? null),
    outputs: ((v) => many(v, d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogOutputDto))(a[7] ?? null),
    matchedRuleIds: a[8] ?? null,
    evaluatedUser: a[9] ?? null,
    evaluatedDate: a[10] ?? null,
    engineHistoryOutstanding: a[11] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogInputDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    type: a[1] ?? null,
    value: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogOutputDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ruleId: a[0] ?? null,
    name: a[1] ?? null,
    type: a[2] ?? null,
    value: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogSearchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    processInstanceId: a[1] ?? null,
    decisionKey: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionCaseFormDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    formGuid: a[0] ?? null,
    name: a[1] ?? null,
    workflowName: a[2] ?? null,
    fields: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionDecisionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    reason: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    definitionKey: a[1] ?? null,
    kind: a[2] ?? null,
    name: a[3] ?? null,
    latestVersionNumber: a[4] ?? null,
    latestStatus: a[5] ?? null,
    approvedVersionNumber: a[6] ?? null,
    createdUser: a[7] ?? null,
    createdDate: a[8] ?? null,
    processTypeId: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionGuardFindingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    message: a[1] ?? null,
    line: a[2] ?? null,
    column: a[3] ?? null,
    isWarning: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionSubmitRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    runAsUser: a[0] ?? null,
    requiredPermissions: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionUploadRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    name: a[1] ?? null,
    content: a[2] ?? null,
    processTypeId: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionUploadResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    accepted: a[0] ?? null,
    version: d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionVersionDto(a[1] ?? null),
    findings: ((v) => many(v, d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionGuardFindingDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    processDefinitionId: a[1] ?? null,
    definitionKey: a[2] ?? null,
    kind: a[3] ?? null,
    versionNumber: a[4] ?? null,
    status: a[5] ?? null,
    contentHash: a[6] ?? null,
    guardVersion: a[7] ?? null,
    historyTimeToLiveDays: a[8] ?? null,
    topics: a[9] ?? null,
    calledDefinitionKeys: a[10] ?? null,
    decisionKeys: a[11] ?? null,
    runAsUser: a[12] ?? null,
    requiredPermissions: a[13] ?? null,
    submittedUser: a[14] ?? null,
    submittedDate: a[15] ?? null,
    decidedUser: a[16] ?? null,
    decidedDate: a[17] ?? null,
    decisionReason: a[18] ?? null,
    deploymentId: a[19] ?? null,
    engineDefinitionId: a[20] ?? null,
    deployedDate: a[21] ?? null,
    createdUser: a[22] ?? null,
    createdDate: a[23] ?? null,
    content: a[24] ?? null,
    warnings: ((v) => many(v, d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionGuardFindingDto))(a[25] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    elementId: a[0] ?? null,
    name: a[1] ?? null,
    kindId: a[2] ?? null,
    options: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunOptionDto))(a[3] ?? null),
    used: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunOptionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    label: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    value: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunProblemDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    elementId: a[0] ?? null,
    code: a[1] ?? null,
    message: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    content: a[0] ?? null,
    variables: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[1] ?? null),
    choices: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[2] ?? null),
    results: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[3] ?? null),
    failingSteps: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    ran: a[0] ?? null,
    findings: ((v) => many(v, d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionGuardFindingDto))(a[1] ?? null),
    completed: a[2] ?? null,
    outcome: a[3] ?? null,
    outcomeElementId: a[4] ?? null,
    problem: d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunProblemDto(a[5] ?? null),
    steps: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunStepDto))(a[6] ?? null),
    flowsTaken: a[7] ?? null,
    variables: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[8] ?? null),
    decisions: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunDecisionDto))(a[9] ?? null),
    simulated: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunSimulatedDto))(a[10] ?? null),
    unreached: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunUnreachedDto))(a[11] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunSimulatedDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    elementId: a[0] ?? null,
    name: a[1] ?? null,
    kindId: a[2] ?? null,
    target: a[3] ?? null,
    accessId: a[4] ?? null,
    arguments: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[5] ?? null),
    result: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunStepDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    sequence: a[0] ?? null,
    elementId: a[1] ?? null,
    name: a[2] ?? null,
    kind: a[3] ?? null,
    sentence: a[4] ?? null,
    flowId: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunUnreachedDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    elementId: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunVersionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    variables: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[0] ?? null),
    choices: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[1] ?? null),
    results: ((v) => many(v, d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto))(a[2] ?? null),
    failingSteps: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessHook_ProcessHookDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    eventKind: a[2] ?? null,
    scopeId: a[3] ?? null,
    mode: a[4] ?? null,
    definitionKey: a[5] ?? null,
    messageName: a[6] ?? null,
    variableMapping: a[7] ?? null,
    reEntrant: a[8] ?? null,
    enabled: a[9] ?? null,
    dedupePerBusinessKey: a[10] ?? null,
    maxStartsPerMinute: a[11] ?? null,
    maxConcurrentInstances: a[12] ?? null,
    managedByBinding: a[13] ?? null,
    completionPolicy: a[14] ?? null,
    definitionName: a[15] ?? null,
    description: a[16] ?? null,
    allWorkflows: a[17] ?? null,
    appliesTo: a[18] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessHook_ProcessHookEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kind: a[0] ?? null,
    name: a[1] ?? null,
    variables: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceActivityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    activityId: a[0] ?? null,
    name: a[1] ?? null,
    type: a[2] ?? null,
    cancelled: a[3] ?? null,
    startTime: a[4] ?? null,
    endTime: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceCancelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    reason: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceDetailDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instance: d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceDto(a[0] ?? null),
    diagramXml: a[1] ?? null,
    versionNumber: a[2] ?? null,
    activities: ((v) => many(v, d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceActivityDto))(a[3] ?? null),
    incidents: ((v) => many(v, d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceIncidentDto))(a[4] ?? null),
    steps: ((v) => many(v, d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceStepDto))(a[5] ?? null),
    variables: ((v) => many(v, d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceVariableDto))(a[6] ?? null),
    engineReachable: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instanceId: a[0] ?? null,
    definitionKey: a[1] ?? null,
    businessKey: a[2] ?? null,
    startedUser: a[3] ?? null,
    hookId: a[4] ?? null,
    createdDate: a[5] ?? null,
    state: a[6] ?? null,
    endTime: a[7] ?? null,
    definitionName: a[8] ?? null,
    startedVia: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceIncidentDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    type: a[1] ?? null,
    message: a[2] ?? null,
    activityId: a[3] ?? null,
    timestamp: a[4] ?? null,
    open: a[5] ?? null,
    canRetry: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceSearchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    businessKey: a[0] ?? null,
    definitionKey: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceStartRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    definitionKey: a[0] ?? null,
    businessKey: a[1] ?? null,
    requestId: a[2] ?? null,
    variables: a[3] ?? null,
    entry: d_Jube_Dto_Repository_CaseWorkflowFormEntry_CaseWorkflowFormEntryDto(a[4] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceStartResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instanceId: a[0] ?? null,
    definitionKey: a[1] ?? null,
    businessKey: a[2] ?? null,
    alreadyStarted: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceStepDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    topic: a[0] ?? null,
    activityId: a[1] ?? null,
    status: a[2] ?? null,
    attempts: a[3] ?? null,
    errorCode: a[4] ?? null,
    startedDate: a[5] ?? null,
    finishedDate: a[6] ?? null,
    acknowledgedDate: a[7] ?? null,
    correlationId: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceVariableDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    typeId: a[1] ?? null,
    value: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMap_ProcessMapCaseStateDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    caseId: a[0] ?? null,
    running: a[1] ?? null,
    waitingOnMe: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMap_ProcessMapDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    nodes: ((v) => many(v, d_Jube_Dto_Repository_ProcessMap_ProcessMapNodeDto))(a[0] ?? null),
    edges: ((v) => many(v, d_Jube_Dto_Repository_ProcessMap_ProcessMapEdgeDto))(a[1] ?? null),
    hosts: ((v) => many(v, d_Jube_Dto_Repository_ProcessMap_ProcessMapHostDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessMap_ProcessMapEdgeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    from: a[0] ?? null,
    to: a[1] ?? null,
    label: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMap_ProcessMapHostDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    hostKindId: a[0] ?? null,
    hostName: a[1] ?? null,
    workflowName: a[2] ?? null,
    starts: a[3] ?? null,
    processKey: a[4] ?? null,
    enabled: a[5] ?? null,
    running: a[6] ?? null,
    runs24Hours: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMap_ProcessMapNodeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    kindId: a[1] ?? null,
    name: a[2] ?? null,
    detail: a[3] ?? null,
    enabled: a[4] ?? null,
    running: a[5] ?? null,
    runs24Hours: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringBacklogDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    topic: a[0] ?? null,
    waiting: a[1] ?? null,
    locked: a[2] ?? null,
    oldestWaiting: a[3] ?? null,
    oldestWaitingSeconds: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringDecisionLogSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    outstanding: a[0] ?? null,
    exhausted: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringDefinitionSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    definitionKey: a[0] ?? null,
    approvedVersion: a[1] ?? null,
    instancesStarted: a[2] ?? null,
    lastStarted: a[3] ?? null,
    definitionName: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEmissionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    eventKind: a[1] ?? null,
    businessKey: a[2] ?? null,
    status: a[3] ?? null,
    outboxId: a[4] ?? null,
    reasonCode: a[5] ?? null,
    eventJson: a[6] ?? null,
    createdDate: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEmissionSearchDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    statusId: a[0] ?? null,
    problems: a[1] ?? null,
    businessKey: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEmissionSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    recorded: a[0] ?? null,
    failed: a[1] ?? null,
    skipped: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEngineStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    reachable: a[0] ?? null,
    authenticated: a[1] ?? null,
    version: a[2] ?? null,
    roundTripMilliseconds: a[3] ?? null,
    problem: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringLoadDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    activeInstances: a[0] ?? null,
    completedLastDay: a[1] ?? null,
    openIncidents: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringMetricsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    since: a[0] ?? null,
    instancesStarted: a[1] ?? null,
    stepsCompleted: a[2] ?? null,
    stepsModelledError: a[3] ?? null,
    stepsFailed: a[4] ?? null,
    eventsDone: a[5] ?? null,
    eventsDeferred: a[6] ?? null,
    eventsRetried: a[7] ?? null,
    eventsDead: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringOutboxRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    eventKind: a[1] ?? null,
    businessKey: a[2] ?? null,
    status: a[3] ?? null,
    attempts: a[4] ?? null,
    reasonCode: a[5] ?? null,
    createdDate: a[6] ?? null,
    nextAttemptDate: a[7] ?? null,
    hooksMatched: a[8] ?? null,
    hooksFired: a[9] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringOutboxSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    pending: a[0] ?? null,
    processing: a[1] ?? null,
    done: a[2] ?? null,
    dead: a[3] ?? null,
    oldestPendingSeconds: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    engine: d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEngineStatusDto(a[0] ?? null),
    load: d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringLoadDto(a[1] ?? null),
    backlog: ((v) => many(v, d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringBacklogDto))(a[2] ?? null),
    outbox: d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringOutboxSummaryDto(a[3] ?? null),
    steps: d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringStepSummaryDto(a[4] ?? null),
    enabledHooks: a[5] ?? null,
    definitions: ((v) => many(v, d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringDefinitionSummaryDto))(a[6] ?? null),
    metrics: d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringMetricsDto(a[7] ?? null),
    emissions: d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEmissionSummaryDto(a[100] ?? null),
    decisionLog: d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringDecisionLogSummaryDto(a[101] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringStepSummaryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    completed: a[0] ?? null,
    modelledErrors: a[1] ?? null,
    failed: a[2] ?? null,
    running: a[3] ?? null,
    unacknowledged: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessOffer_ProcessOfferCaseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    definitionKey: a[0] ?? null,
    definitionName: a[1] ?? null,
    startFormGuid: a[2] ?? null,
    startFormId: a[3] ?? null,
    startFormName: a[4] ?? null,
    startFormVariables: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessOffer_ProcessOfferDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    definitionKey: a[1] ?? null,
    definitionName: a[2] ?? null,
    sortOrder: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessOffer_ProcessOfferReplaceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entityKind: a[0] ?? null,
    entityGuid: a[1] ?? null,
    definitionKeys: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessSearch_ProcessSearchFacetDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    count: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessSearch_ProcessSearchRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    state: a[0] ?? null,
    definitionKey: a[1] ?? null,
    businessKey: a[2] ?? null,
    caseKeyValue: a[3] ?? null,
    startedUser: a[4] ?? null,
    waitingOn: a[5] ?? null,
    stepKey: a[6] ?? null,
    overdue: a[7] ?? null,
    hasIncident: a[8] ?? null,
    startedFrom: a[9] ?? null,
    startedTo: a[10] ?? null,
    endedFrom: a[11] ?? null,
    endedTo: a[12] ?? null,
    sort: a[13] ?? null,
    descending: a[14] ?? null,
    cursor: a[15] ?? null,
    limit: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessSearch_ProcessSearchResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    rows: ((v) => many(v, d_Jube_Dto_Repository_ProcessSearch_ProcessSearchRowDto))(a[0] ?? null),
    total: a[1] ?? null,
    nextCursor: a[2] ?? null,
    byState: ((v) => many(v, d_Jube_Dto_Repository_ProcessSearch_ProcessSearchFacetDto))(a[3] ?? null),
    byDefinition: ((v) => many(v, d_Jube_Dto_Repository_ProcessSearch_ProcessSearchFacetDto))(a[4] ?? null),
    byStep: ((v) => many(v, d_Jube_Dto_Repository_ProcessSearch_ProcessSearchFacetDto))(a[5] ?? null),
  }
}

function d_Jube_Dto_Repository_ProcessSearch_ProcessSearchRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    instanceId: a[0] ?? null,
    definitionKey: a[1] ?? null,
    definitionName: a[2] ?? null,
    businessKey: a[3] ?? null,
    caseId: a[4] ?? null,
    caseKeyValue: a[5] ?? null,
    stateId: a[6] ?? null,
    stepName: a[7] ?? null,
    waitingOnKindId: a[8] ?? null,
    waitingOnName: a[9] ?? null,
    waitingSince: a[10] ?? null,
    dueDate: a[11] ?? null,
    overdue: a[12] ?? null,
    hasIncident: a[13] ?? null,
    startedUser: a[14] ?? null,
    createdDate: a[15] ?? null,
    endedDate: a[16] ?? null,
    outcome: a[17] ?? null,
    mirroredDate: a[18] ?? null,
    startedVia: a[19] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessSearch_ProcessSearchStatisticsRowDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    definitionKey: a[0] ?? null,
    definitionName: a[1] ?? null,
    stepKey: a[2] ?? null,
    stepName: a[3] ?? null,
    running: a[4] ?? null,
    completedLast24Hours: a[5] ?? null,
    overdue: a[6] ?? null,
    incidents: a[7] ?? null,
    averageMinutesInStep: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTask_ProcessTaskCompleteDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    entry: d_Jube_Dto_Repository_CaseWorkflowFormEntry_CaseWorkflowFormEntryDto(a[0] ?? null),
    outcome: a[1] ?? null,
    reason: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTask_ProcessTaskCompleteResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    alreadyCompleted: a[0] ?? null,
    formEntryId: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTask_ProcessTaskDiagramDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    diagramXml: a[0] ?? null,
    versionNumber: a[1] ?? null,
    activityId: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTask_ProcessTaskDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    taskId: a[0] ?? null,
    name: a[1] ?? null,
    created: a[2] ?? null,
    instanceId: a[3] ?? null,
    definitionKey: a[4] ?? null,
    businessKey: a[5] ?? null,
    caseId: a[6] ?? null,
    caseKey: a[7] ?? null,
    caseKeyValue: a[8] ?? null,
    caseWorkflowFormId: a[9] ?? null,
    formName: a[10] ?? null,
    assignee: a[11] ?? null,
    claimedByMe: a[12] ?? null,
    decisionRequestId: a[13] ?? null,
    decisionKind: a[14] ?? null,
    dueDate: a[15] ?? null,
    overdue: a[16] ?? null,
    offersOutcome: a[17] ?? null,
    subject: a[18] ?? null,
    description: a[19] ?? null,
    outcomes: ((v) => many(v, d_Jube_Dto_Repository_ProcessTask_ProcessTaskOutcomeDto))(a[20] ?? null),
    definitionName: a[21] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTask_ProcessTaskOutcomeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    label: a[1] ?? null,
    needsReason: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTask_ProcessTaskReassignDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    user: a[0] ?? null,
    reason: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTool_ProcessToolDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    group: a[1] ?? null,
    title: a[2] ?? null,
    description: a[3] ?? null,
    kindId: a[4] ?? null,
    requiredPermissions: a[5] ?? null,
    parameters: ((v) => many(v, d_Jube_Dto_Repository_ProcessTool_ProcessToolParameterDto))(a[6] ?? null),
    output: a[7] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTool_ProcessToolParameterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    description: a[1] ?? null,
    jsonType: a[2] ?? null,
    required: a[3] ?? null,
    values: a[4] ?? null,
    multiline: a[5] ?? null,
    placeholder: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTrigger_ProcessTriggerDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    id: a[1] ?? null,
    name: a[2] ?? null,
    summary: a[3] ?? null,
    eventKindId: a[4] ?? null,
    modeId: a[5] ?? null,
    messageName: a[6] ?? null,
    scopeId: a[7] ?? null,
    enabled: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_ProcessTrigger_ProcessTriggerRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    definitionKey: a[0] ?? null,
    eventKindId: a[1] ?? null,
    scopeId: a[2] ?? null,
    modeId: a[3] ?? null,
    messageName: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_RoleRegistry_RoleRegistryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    active: a[1] ?? null,
    locked: a[2] ?? null,
    description: a[3] ?? null,
    guid: a[4] ?? null,
    id: a[5] ?? null,
    createdDate: a[6] ?? null,
    createdUser: a[7] ?? null,
    updatedUser: a[8] ?? null,
    updatedDate: a[9] ?? null,
    version: a[10] ?? null,
    deletedUser: a[11] ?? null,
    deletedDate: a[12] ?? null,
  }
}

function d_Jube_Dto_Repository_RoleRegistryPermission_RoleRegistryPermissionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    roleRegistryId: a[0] ?? null,
    permissionSpecificationId: a[1] ?? null,
    guid: a[2] ?? null,
    active: a[3] ?? null,
    locked: a[4] ?? null,
    id: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
    updatedUser: a[8] ?? null,
    updatedDate: a[9] ?? null,
    version: a[10] ?? null,
    deletedUser: a[11] ?? null,
    deletedDate: a[12] ?? null,
  }
}

function d_Jube_Dto_Repository_SanctionEntryImport_SanctionEntryImportDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    sanctionEntrySourceId: a[1] ?? null,
    statusId: a[2] ?? null,
    fileName: a[3] ?? null,
    startDate: a[4] ?? null,
    endDate: a[5] ?? null,
    totalRows: a[6] ?? null,
    insertedCount: a[7] ?? null,
    revivedCount: a[8] ?? null,
    unchangedCount: a[9] ?? null,
    removedCount: a[10] ?? null,
    rejectedCount: a[11] ?? null,
    error: a[12] ?? null,
    createdUser: a[13] ?? null,
    createdDate: a[14] ?? null,
  }
}

function d_Jube_Dto_Repository_SanctionEntrySource_SanctionEntrySourceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_SanctionExemption_SanctionExemptionDecisionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    note: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_SanctionExemption_SanctionExemptionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    screenedName: a[1] ?? null,
    sanctionEntrySourceId: a[2] ?? null,
    sanctionEntryReference: a[3] ?? null,
    reason: a[4] ?? null,
    expiryDate: a[5] ?? null,
    stateId: a[6] ?? null,
    requestedUser: a[7] ?? null,
    requestedDate: a[8] ?? null,
    decidedUser: a[9] ?? null,
    decidedDate: a[10] ?? null,
    decisionNote: a[11] ?? null,
    retractedUser: a[12] ?? null,
    retractedDate: a[13] ?? null,
  }
}

function d_Jube_Dto_Repository_SanctionExemption_SanctionExemptionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    screenedName: a[0] ?? null,
    sanctionEntrySourceId: a[1] ?? null,
    sanctionEntryReference: a[2] ?? null,
    reason: a[3] ?? null,
    expiryDate: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_SessionCaseJournal_SessionCaseJournalDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    json: a[1] ?? null,
    createdUser: a[2] ?? null,
    createdDate: a[3] ?? null,
    caseWorkflowGuid: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_SessionCaseSearchCompiledSql_SessionCaseSearchCompiledSqlDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    filterJson: a[2] ?? null,
    filterTokens: a[3] ?? null,
    selectJson: a[4] ?? null,
    prepared: a[5] ?? null,
    error: a[6] ?? null,
    caseWorkflowGuid: a[7] ?? null,
    caseWorkflowFilterGuid: a[8] ?? null,
    createdUser: a[9] ?? null,
    createdDate: a[10] ?? null,
    rebuild: a[11] ?? null,
    rebuildDate: a[12] ?? null,
    notFound: a[13] ?? null,
  }
}

function d_Jube_Dto_Repository_TenantRegistry_TenantRegistryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    description: a[0] ?? null,
    name: a[1] ?? null,
    active: a[2] ?? null,
    locked: a[3] ?? null,
    id: a[4] ?? null,
    createdDate: a[5] ?? null,
    createdUser: a[6] ?? null,
    updatedUser: a[7] ?? null,
    updatedDate: a[8] ?? null,
    version: a[9] ?? null,
    deletedUser: a[10] ?? null,
    deletedDate: a[11] ?? null,
    httpAdaptationUrl: a[12] ?? null,
    httpAdaptationTimeoutMilliseconds: a[13] ?? null,
    httpAdaptationValidateSsl: a[14] ?? null,
    svirfdRemoteLookupsEnabled: a[15] ?? null,
    processTaskEmailModeId: a[16] ?? null,
    processTaskEmailLanguageId: a[17] ?? null,
  }
}

function d_Jube_Dto_Repository_UserInTenant_UserInTenantDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    user: a[0] ?? null,
    tenantRegistryId: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_UserNotification_UserNotificationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    guid: a[0] ?? null,
    kindId: a[1] ?? null,
    priorityId: a[2] ?? null,
    caseId: a[3] ?? null,
    argumentsJson: a[4] ?? null,
    createdDate: a[5] ?? null,
    read: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_UserPreference_UserPreferenceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    json: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_UserPreference_UserPreferenceRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    json: a[0] ?? null,
  }
}

function d_Jube_Dto_Repository_UserRegistry_UserRegistryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    roleRegistryGuid: a[1] ?? null,
    email: a[2] ?? null,
    wirePasswordHash: a[3] ?? null,
    passwordLocked: a[4] ?? null,
    id: a[5] ?? null,
    guid: a[6] ?? null,
    createdUser: a[7] ?? null,
    createdDate: a[8] ?? null,
    version: a[9] ?? null,
    inheritedId: a[10] ?? null,
    active: a[11] ?? null,
  }
}

function d_Jube_Dto_Repository_UserRegistry_UserRegistryPasswordResetDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    wirePasswordHash: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_UserRegistry_UserRegistryPasswordResponseDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    password: a[0] ?? null,
    passwordExpiryDate: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_UserRegistryApiKey_UserRegistryApiKeyDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    userRegistryId: a[1] ?? null,
    name: a[2] ?? null,
    description: a[3] ?? null,
    createdDate: a[4] ?? null,
    apiKeyDisplay: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistry_VisualisationRegistryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    active: a[1] ?? null,
    locked: a[2] ?? null,
    contextKindId: a[3] ?? null,
    columns: a[4] ?? null,
    columnWidth: a[5] ?? null,
    rowHeight: a[6] ?? null,
    guid: a[7] ?? null,
    id: a[8] ?? null,
    createdDate: a[9] ?? null,
    createdUser: a[10] ?? null,
    updatedUser: a[11] ?? null,
    updatedDate: a[12] ?? null,
    version: a[13] ?? null,
    deletedUser: a[14] ?? null,
    deletedDate: a[15] ?? null,
    description: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardDisplayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    markupKindId: a[1] ?? null,
    markup: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
    columnSpan: a[3] ?? null,
    rowSpan: a[4] ?? null,
    priority: a[5] ?? null,
    stateId: a[6] ?? null,
    message: a[7] ?? null,
    rowCount: a[8] ?? null,
    truncated: a[9] ?? null,
    executionMilliseconds: a[10] ?? null,
    display: d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardDisplayDto(a[11] ?? null),
    grid: d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardGridDto(a[12] ?? null),
    style: d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardStyleDto(a[13] ?? null),
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardGridColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    ordinal: a[1] ?? null,
    dataTypeId: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardGridDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    columns: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardGridColumnDto))(a[0] ?? null),
    rows: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardParameterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    value: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    parameters: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardParameterDto))(a[0] ?? null),
    contextId: a[1] ?? null,
    themeId: a[2] ?? null,
    styleModeId: a[3] ?? null,
    knownStylesheetVersion: a[4] ?? null,
    width: a[5] ?? null,
    height: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardStyleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    modeId: a[0] ?? null,
    version: a[1] ?? null,
    css: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceChartKindDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    roles: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceChartRoleDto))(a[3] ?? null),
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceChartRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    roleId: a[0] ?? null,
    name: a[1] ?? null,
    description: a[2] ?? null,
    many: a[3] ?? null,
    optional: a[4] ?? null,
    acceptsId: a[5] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    visualisationRegistryId: a[0] ?? null,
    guid: a[1] ?? null,
    name: a[2] ?? null,
    locked: a[3] ?? null,
    includeGrid: a[4] ?? null,
    active: a[5] ?? null,
    description: a[6] ?? null,
    command: a[7] ?? null,
    priority: a[8] ?? null,
    columns: a[9] ?? null,
    rowSpan: a[10] ?? null,
    columnSpan: a[11] ?? null,
    displayKindId: a[12] ?? null,
    templateText: a[13] ?? null,
    mapping: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceMappingEntryDto))(a[14] ?? null),
    id: a[15] ?? null,
    createdDate: a[16] ?? null,
    updatedUser: a[17] ?? null,
    updatedDate: a[18] ?? null,
    createdUser: a[19] ?? null,
    version: a[20] ?? null,
    deletedUser: a[21] ?? null,
    deletedDate: a[22] ?? null,
    columnStart: a[23] ?? null,
    rowStart: a[24] ?? null,
    gridHidden: a[25] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceIntrospectionColumnDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    ordinal: a[1] ?? null,
    dataTypeName: a[2] ?? null,
    dataTypeId: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceIntrospectionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    columns: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceIntrospectionColumnDto))(a[1] ?? null),
    error: a[2] ?? null,
    errorLine: a[3] ?? null,
    errorColumn: a[4] ?? null,
    kinds: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceKindFitDto))(a[5] ?? null),
    resolvedMapping: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceResolvedRoleDto))(a[6] ?? null),
    mappingError: a[7] ?? null,
    templateError: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceIntrospectionRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    visualisationRegistryId: a[0] ?? null,
    command: a[1] ?? null,
    displayKindId: a[2] ?? null,
    mapping: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceMappingEntryDto))(a[3] ?? null),
    templateText: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceKindFitDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    kindId: a[0] ?? null,
    fitsByPosition: a[1] ?? null,
    reason: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceLayoutDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    visualisationRegistryId: a[0] ?? null,
    tiles: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceLayoutTileDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceLayoutTileDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    version: a[1] ?? null,
    columnStart: a[2] ?? null,
    rowStart: a[3] ?? null,
    columnSpan: a[4] ?? null,
    rowSpan: a[5] ?? null,
    priority: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceMappingEntryDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    roleId: a[0] ?? null,
    columns: a[1] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourcePreviewRequestDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    visualisationRegistryId: a[0] ?? null,
    command: a[1] ?? null,
    displayKindId: a[2] ?? null,
    mapping: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceMappingEntryDto))(a[3] ?? null),
    templateText: a[4] ?? null,
    includeGrid: a[5] ?? null,
    card: d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardRequestDto(a[6] ?? null),
    priority: a[7] ?? null,
    columnSpan: a[8] ?? null,
    rowSpan: a[9] ?? null,
    gridHidden: a[10] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceResolvedRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    roleId: a[0] ?? null,
    columns: a[1] ?? null,
    explicit: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceSqlCheckDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    findings: ((v) => many(v, d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceSqlFindingDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceSqlFindingDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    message: a[1] ?? null,
    line: a[2] ?? null,
    column: a[3] ?? null,
    suggestion: a[4] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasourceExecutionLog_VisualisationRegistryDatasourceExecutionLogDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    datasourceName: a[2] ?? null,
    dashboardName: a[3] ?? null,
    createdUser: a[4] ?? null,
    outcome: a[5] ?? null,
    records: a[6] ?? null,
    responseTime: a[7] ?? null,
    error: a[8] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryDatasourceSeries_VisualisationRegistryDatasourceSeriesDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    name: a[1] ?? null,
    dataTypeId: a[2] ?? null,
    ordinal: a[3] ?? null,
    roleId: a[4] ?? null,
    roleOrder: a[5] ?? null,
    gridHidden: a[6] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryParameter_VisualisationRegistryParameterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    visualisationRegistryId: a[0] ?? null,
    name: a[1] ?? null,
    active: a[2] ?? null,
    locked: a[3] ?? null,
    dataTypeId: a[4] ?? null,
    defaultValue: a[5] ?? null,
    required: a[6] ?? null,
    guid: a[7] ?? null,
    id: a[8] ?? null,
    createdUser: a[9] ?? null,
    createdDate: a[10] ?? null,
    updatedUser: a[11] ?? null,
    updatedDate: a[12] ?? null,
    version: a[13] ?? null,
    deletedUser: a[14] ?? null,
    deletedDate: a[15] ?? null,
    description: a[16] ?? null,
  }
}

function d_Jube_Dto_Repository_VisualisationRegistryRole_VisualisationRegistryRoleDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    visualisationRegistryGuid: a[1] ?? null,
    roleRegistryGuid: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarDayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    dayOfWeek: a[0] ?? null,
    start: a[1] ?? null,
    end: a[2] ?? null,
  }
}

function d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    timeZoneId: a[0] ?? null,
    days: ((v) => many(v, d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarDayDto))(a[1] ?? null),
    holidays: ((v) => many(v, d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarHolidayDto))(a[2] ?? null),
    isDefault: a[3] ?? null,
  }
}

function d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarHolidayDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    date: a[0] ?? null,
    name: a[1] ?? null,
  }
}

function d_Jube_Dto_RespCallCounter_RespCallCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    call: a[1] ?? null,
    count: a[2] ?? null,
    totalMicroseconds: a[3] ?? null,
    minMicroseconds: a[4] ?? null,
    maxMicroseconds: a[5] ?? null,
    createdDate: a[6] ?? null,
    instance: a[7] ?? null,
  }
}

function d_Jube_Dto_RespConnectionEvent_RespConnectionEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    eventTypeId: a[2] ?? null,
    eventTypeName: a[3] ?? null,
    endPoint: a[4] ?? null,
    connectionTypeId: a[5] ?? null,
    connectionTypeName: a[6] ?? null,
    failureTypeId: a[7] ?? null,
    failureTypeName: a[8] ?? null,
    origin: a[9] ?? null,
    message: a[10] ?? null,
    exception: a[11] ?? null,
    createdDate: a[12] ?? null,
    instance: a[13] ?? null,
    retryCount: a[14] ?? null,
    backoffMilliseconds: a[15] ?? null,
    transactionsImpacted: a[16] ?? null,
  }
}

function d_Jube_Dto_RespConnectionMultiplexerMetric_RespConnectionMultiplexerMetricDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    clientName: a[3] ?? null,
    timeoutMilliseconds: a[4] ?? null,
    isConnected: a[5] ?? null,
    isConnecting: a[6] ?? null,
    endPointCount: a[7] ?? null,
    connectedEndPointCount: a[8] ?? null,
    totalOperationCount: a[9] ?? null,
    totalOutstanding: a[10] ?? null,
    interactivePendingUnsentItems: a[11] ?? null,
    interactiveSentItemsAwaitingResponse: a[12] ?? null,
    interactiveResponsesAwaitingAsyncCompletion: a[13] ?? null,
    interactiveTotalOutstanding: a[14] ?? null,
    interactiveCompletedAsynchronously: a[15] ?? null,
    interactiveCompletedSynchronously: a[16] ?? null,
    interactiveFailedAsynchronously: a[17] ?? null,
    interactiveNonPreferredEndpointCount: a[18] ?? null,
    interactiveSocketCount: a[19] ?? null,
    interactiveWriterCount: a[20] ?? null,
    subscriptionPendingUnsentItems: a[21] ?? null,
    subscriptionSentItemsAwaitingResponse: a[22] ?? null,
    subscriptionResponsesAwaitingAsyncCompletion: a[23] ?? null,
    subscriptionTotalOutstanding: a[24] ?? null,
    subscriptionCompletedAsynchronously: a[25] ?? null,
    subscriptionCompletedSynchronously: a[26] ?? null,
    subscriptionFailedAsynchronously: a[27] ?? null,
    subscriptionSocketCount: a[28] ?? null,
    subscriptionCount: a[29] ?? null,
    connectionFailedCount: a[30] ?? null,
    connectionRestoredCount: a[31] ?? null,
    errorMessageCount: a[32] ?? null,
    internalErrorCount: a[33] ?? null,
    configurationChangedCount: a[34] ?? null,
    configurationChangedBroadcastCount: a[35] ?? null,
  }
}

function d_Jube_Dto_RespKeyActivity_RespKeyActivityDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    key: a[0] ?? null,
    type: a[1] ?? null,
    idleTimeSeconds: a[2] ?? null,
    frequency: a[3] ?? null,
    timeToLiveSeconds: a[4] ?? null,
  }
}

function d_Jube_Dto_RespMessageQueuePerformanceCounter_RespMessageQueuePerformanceCounterDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    tenantRegistryId: a[2] ?? null,
    entityAnalysisModelName: a[3] ?? null,
    queueId: a[4] ?? null,
    queueName: a[5] ?? null,
    depth: a[6] ?? null,
    enqueued: a[7] ?? null,
    processed: a[8] ?? null,
    requeued: a[9] ?? null,
    deadLettered: a[10] ?? null,
    instance: a[11] ?? null,
  }
}

function d_Jube_Dto_RespMetric_RespMetricDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    connectedClients: a[3] ?? null,
    blockedClients: a[4] ?? null,
    usedMemoryBytes: a[5] ?? null,
    usedMemoryRssBytes: a[6] ?? null,
    maxMemoryBytes: a[7] ?? null,
    instantaneousOpsPerSecond: a[8] ?? null,
    totalCommandsProcessed: a[9] ?? null,
    totalConnectionsReceived: a[10] ?? null,
    keyspaceHits: a[11] ?? null,
    keyspaceMisses: a[12] ?? null,
    hitRatePercent: a[13] ?? null,
    evictedKeys: a[14] ?? null,
    expiredKeys: a[15] ?? null,
    connectedReplicas: a[16] ?? null,
    masterReplicationOffset: a[17] ?? null,
    uptimeSeconds: a[18] ?? null,
    totalKeys: a[19] ?? null,
    memoryFragmentationRatio: a[20] ?? null,
    rdbLastSaveAgeSeconds: a[21] ?? null,
    aofEnabled: a[22] ?? null,
    lastAofRewriteDate: a[23] ?? null,
    lastBgSaveDate: a[24] ?? null,
  }
}

function d_Jube_Dto_RespOrchestratorEvent_RespOrchestratorEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    instance: a[2] ?? null,
    clusterName: a[3] ?? null,
    term: a[4] ?? null,
    eventTypeId: a[5] ?? null,
    eventTypeName: a[6] ?? null,
    nodeEndpoint: a[7] ?? null,
    nodeKey: a[8] ?? null,
    previousValue: a[9] ?? null,
    newValue: a[10] ?? null,
    reasonId: a[11] ?? null,
    reasonName: a[12] ?? null,
    partyId: a[13] ?? null,
    partyName: a[14] ?? null,
    evidenceId: a[15] ?? null,
    evidenceName: a[16] ?? null,
    degradedQuorum: a[17] ?? null,
    candidateOffset: a[18] ?? null,
    lastPrimaryOffset: a[19] ?? null,
    estimatedLossBytes: a[20] ?? null,
    detail: a[21] ?? null,
  }
}

function d_Jube_Dto_RespOrchestratorQuorum_RespOrchestratorQuorumDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    clusterName: a[3] ?? null,
    enabled: a[4] ?? null,
    topologyKindId: a[5] ?? null,
    topologyKindName: a[6] ?? null,
    modeId: a[7] ?? null,
    modeName: a[8] ?? null,
    isLeader: a[9] ?? null,
    leaderInstance: a[10] ?? null,
    term: a[11] ?? null,
    etcdReachable: a[12] ?? null,
    etcdMembersConfigured: a[13] ?? null,
    etcdMembersHealthy: a[14] ?? null,
    etcdQuorumMet: a[15] ?? null,
    observerRoster: a[16] ?? null,
    observersLive: a[17] ?? null,
    observerQuorumRequired: a[18] ?? null,
    observerQuorumBasisId: a[19] ?? null,
    observerQuorumBasisName: a[20] ?? null,
    observerQuorumMet: a[21] ?? null,
    observersReportingPrimaryUnreachable: a[22] ?? null,
    primaryEndpoint: a[23] ?? null,
    primaryReachable: a[24] ?? null,
    evidenceId: a[25] ?? null,
    evidenceName: a[26] ?? null,
    nodesConfigured: a[27] ?? null,
    nodesReachable: a[28] ?? null,
    replicasAttached: a[29] ?? null,
    redundancyId: a[30] ?? null,
    redundancyName: a[31] ?? null,
    maximumReplicaLagBytes: a[32] ?? null,
    candidateEndpoint: a[33] ?? null,
    quorumStateId: a[34] ?? null,
    quorumStateName: a[35] ?? null,
  }
}

function d_Jube_Dto_RespOrchestratorStatus_RespOrchestratorStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    instance: a[2] ?? null,
    clusterName: a[3] ?? null,
    term: a[4] ?? null,
    nodeEndpoint: a[5] ?? null,
    nodeKey: a[6] ?? null,
    roleId: a[7] ?? null,
    roleName: a[8] ?? null,
    reachable: a[9] ?? null,
    generation: a[10] ?? null,
    replicationOffset: a[11] ?? null,
    lagBytes: a[12] ?? null,
    primaryLinkUp: a[13] ?? null,
  }
}

function d_Jube_Dto_RespSentinelEvent_RespSentinelEventDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    channel: a[2] ?? null,
    message: a[3] ?? null,
    createdDate: a[4] ?? null,
    instance: a[5] ?? null,
  }
}

function d_Jube_Dto_RespSentinelStatus_RespSentinelStatusDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    occurredDate: a[1] ?? null,
    entityTypeId: a[2] ?? null,
    entityTypeName: a[3] ?? null,
    name: a[4] ?? null,
    ip: a[5] ?? null,
    port: a[6] ?? null,
    flags: a[7] ?? null,
    masterLinkStatus: a[8] ?? null,
    masterHost: a[9] ?? null,
    masterPort: a[10] ?? null,
    slaveReplOffset: a[11] ?? null,
    replicationLagSeconds: a[12] ?? null,
    numSlaves: a[13] ?? null,
    numOtherSentinels: a[14] ?? null,
    quorum: a[15] ?? null,
    downAfterMilliseconds: a[16] ?? null,
    runId: a[17] ?? null,
    createdDate: a[18] ?? null,
    instance: a[19] ?? null,
  }
}

function d_Jube_Dto_RespSlowOperation_RespSlowOperationDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    respSlowLogId: a[1] ?? null,
    occurredDate: a[2] ?? null,
    durationMicroseconds: a[3] ?? null,
    command: a[4] ?? null,
    commandName: a[5] ?? null,
    keyName: a[6] ?? null,
    clientAddress: a[7] ?? null,
    clientName: a[8] ?? null,
    createdDate: a[9] ?? null,
    instance: a[10] ?? null,
  }
}

function d_Jube_Dto_RuleExecution_BuilderRuleResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    valid: a[0] ?? null,
    ruleText: a[1] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[2] ?? null),
  }
}

function d_Jube_Dto_RuleExecution_InlineScriptExecutionResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    compiled: a[0] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[1] ?? null),
    succeeded: a[2] ?? null,
    properties: ((v) => many(v, d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextValueDto))(a[3] ?? null),
    runtimeError: a[4] ?? null,
    timedOut: a[5] ?? null,
    durationMicroseconds: a[6] ?? null,
    engineBehaviour: a[7] ?? null,
    responseBody: a[8] ?? null,
    responseContentType: a[9] ?? null,
  }
}

function d_Jube_Dto_RuleExecution_RuleExecutionResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    compiled: a[0] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[1] ?? null),
    result: a[2] ?? null,
    resultType: a[3] ?? null,
    runtimeError: a[4] ?? null,
    timedOut: a[5] ?? null,
    durationMicroseconds: a[6] ?? null,
    namesRead: a[7] ?? null,
    unsetNamesRead: a[8] ?? null,
    engineBehaviour: a[9] ?? null,
  }
}

function d_Jube_Dto_SoakProbe_SoakProbeDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    utc: a[0] ?? null,
    machine: a[1] ?? null,
    pid: a[2] ?? null,
    processStartedUtc: a[3] ?? null,
    liveBytes: a[4] ?? null,
    gen2Bytes: a[5] ?? null,
    lohBytes: a[6] ?? null,
    pohBytes: a[7] ?? null,
    fragmentedBytes: a[8] ?? null,
    committedBytes: a[9] ?? null,
    workingSetBytes: a[10] ?? null,
    privateBytes: a[11] ?? null,
    threadCount: a[12] ?? null,
    timerCount: a[13] ?? null,
    openHandles: a[14] ?? null,
    finalizationPending: a[15] ?? null,
    pinnedObjects: a[16] ?? null,
    gen2Collections: a[17] ?? null,
    retainedBytes: a[18] ?? null,
  }
}

function d_Jube_Dto_SoakProbe_SoakProbeRetainDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    retained: a[0] ?? null,
    retainedBytes: a[1] ?? null,
  }
}

function d_Jube_Dto_UserLogin_UserLoginDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    createdUser: a[2] ?? null,
    failed: a[3] ?? null,
    authenticationTypeId: a[4] ?? null,
    authenticationScheme: a[5] ?? null,
    failureTypeId: a[6] ?? null,
    failureReason: a[7] ?? null,
    failureMessage: a[8] ?? null,
    remoteIp: a[9] ?? null,
    localIp: a[10] ?? null,
    userAgent: a[11] ?? null,
  }
}

function d_Jube_Dto_UserLogout_UserLogoutDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    createdUser: a[2] ?? null,
    tenantRegistryId: a[3] ?? null,
    reasonId: a[4] ?? null,
    reason: a[5] ?? null,
    outcomeId: a[6] ?? null,
    outcome: a[7] ?? null,
    remoteIp: a[8] ?? null,
    localIp: a[9] ?? null,
    userAgent: a[10] ?? null,
    sessionStartDate: a[11] ?? null,
    sessionSeconds: a[12] ?? null,
    cutByUser: a[13] ?? null,
    message: a[14] ?? null,
  }
}

function d_Jube_Dto_Validation_ValidationErrorDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    propertyName: a[0] ?? null,
    errorCode: a[1] ?? null,
    message: a[2] ?? null,
    line: a[3] ?? null,
    start: a[4] ?? null,
    length: a[5] ?? null,
  }
}

function d_Jube_Dto_Validation_ValidationResultDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    isValid: a[0] ?? null,
    errors: ((v) => many(v, d_Jube_Dto_Validation_ValidationErrorDto))(a[1] ?? null),
  }
}

function d_Jube_Dto_WafAttack_WafAttackDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    createdDate: a[1] ?? null,
    transport: a[2] ?? null,
    route: a[3] ?? null,
    method: a[4] ?? null,
    remoteIp: a[5] ?? null,
    userName: a[6] ?? null,
    signatureName: a[7] ?? null,
    category: a[8] ?? null,
    matchedField: a[9] ?? null,
    matchedValue: a[10] ?? null,
    action: a[11] ?? null,
    correlationId: a[12] ?? null,
    instance: a[13] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticCalibrationInfo(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    applied: a[0] ?? null,
    slope: a[1] ?? null,
    intercept: a[2] ?? null,
    rowsUsed: a[3] ?? null,
    reason: a[4] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticCoefficient(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    kind: a[1] ?? null,
    estimate: a[2] ?? null,
    standardError: a[3] ?? null,
    waldZ: a[4] ?? null,
    pValue: a[5] ?? null,
    oddsRatio: a[6] ?? null,
    oddsRatioLower95: a[7] ?? null,
    oddsRatioUpper95: a[8] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticFitInfo(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    converged: a[0] ?? null,
    iterations: a[1] ?? null,
    maximumIterations: a[2] ?? null,
    maximumGradient: a[3] ?? null,
    penalised: a[4] ?? null,
    ridgeLambda: a[5] ?? null,
    predictorCount: a[6] ?? null,
    eventsPerVariable: a[7] ?? null,
    standardErrorBasis: a[8] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticPriors(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    trainingPositiveRate: a[0] ?? null,
    effectivePrior: a[1] ?? null,
    baseRate: a[2] ?? null,
    baseRateSource: a[3] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticReliabilityBin(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    lower: a[0] ?? null,
    upper: a[1] ?? null,
    count: a[2] ?? null,
    meanPredicted: a[3] ?? null,
    observedRate: a[4] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticSplitMetrics(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    split: a[0] ?? null,
    rows: a[1] ?? null,
    positives: a[2] ?? null,
    rocAuc: a[3] ?? null,
    rocAucStandardError: a[4] ?? null,
    rocAucLower95: a[5] ?? null,
    rocAucUpper95: a[6] ?? null,
    averagePrecision: a[7] ?? null,
    logLoss: a[8] ?? null,
    brierScore: a[9] ?? null,
    expectedCalibrationError: a[10] ?? null,
    reliabilityBins: ((v) => many(v, d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticReliabilityBin))(a[11] ?? null),
    threshold: a[12] ?? null,
    thresholdSource: a[13] ?? null,
    truePositives: a[14] ?? null,
    falsePositives: a[15] ?? null,
    trueNegatives: a[16] ?? null,
    falseNegatives: a[17] ?? null,
    precision: a[18] ?? null,
    recall: a[19] ?? null,
    f1: a[20] ?? null,
    matthewsCorrelation: a[21] ?? null,
    expectedCostAtThreshold: a[22] ?? null,
    calibrationSlope: a[23] ?? null,
    calibrationIntercept: a[24] ?? null,
    meanPredictedProbability: a[25] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticSplitSizes(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    train: a[0] ?? null,
    validation: a[1] ?? null,
    test: a[2] ?? null,
    trainPositives: a[3] ?? null,
    validationPositives: a[4] ?? null,
    testPositives: a[5] ?? null,
  }
}

function d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticWarning(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    code: a[0] ?? null,
    message: a[1] ?? null,
  }
}

function d_Jube_Service_Charts_Models_ExhaustiveStatisticsChartGridItem(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    variableId: a[0] ?? null,
    svg: a[1] ?? null,
  }
}

function d_Jube_Service_Query_CaseAnalytics_CaseAnalyticsDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    from: a[0] ?? null,
    to: a[1] ?? null,
    generatedAt: a[2] ?? null,
    truncated: a[3] ?? null,
    casesAnalysed: a[4] ?? null,
    statusNames: a[5] ?? null,
    headline: d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsHeadlineDto(a[6] ?? null),
    cycleTimes: d_Jube_CaseRisk_Analytics_Models_CycleTimeReport(a[7] ?? null),
    flow: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_FlowDay))(a[8] ?? null),
    statusDwell: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_StatusDwell))(a[9] ?? null),
    aging: d_Jube_CaseRisk_Analytics_Models_AgingReport(a[10] ?? null),
    rules: ((v) => many(v, d_Jube_CaseRisk_Analytics_Models_RuleEffectiveness))(a[11] ?? null),
    ranking: d_Jube_CaseRisk_Analytics_Models_RankingQualityReport(a[12] ?? null),
    qaSample: d_Jube_CaseRisk_Analytics_Models_QaSampleReport(a[13] ?? null),
    serviceLevels: d_Jube_CaseRisk_Analytics_Models_SlaReport(a[14] ?? null),
    rhythm: d_Jube_CaseRisk_Analytics_Models_RhythmReport(a[15] ?? null),
    workload: d_Jube_CaseRisk_Analytics_Models_WorkloadReport(a[16] ?? null),
    myDay: d_Jube_CaseRisk_Analytics_Models_MyDayReport(a[17] ?? null),
    checklistSla: d_Jube_CaseRisk_Analytics_Models_ChecklistSlaReport(a[18] ?? null),
    handoffs: d_Jube_CaseRisk_Analytics_Models_HandoffReport(a[19] ?? null),
  }
}

function d_Jube_Service_Repository_AskJoobyAnalyticsInstance_Models_AskJoobyAnalyticsInstanceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    entityAnalysisModelId: a[1] ?? null,
    responsePayload: a[2] ?? null,
    reportTable: a[3] ?? null,
    active: a[4] ?? null,
    guid: a[5] ?? null,
    id: a[6] ?? null,
    createdUser: a[7] ?? null,
    createdDate: a[8] ?? null,
    updatedUser: a[9] ?? null,
    updatedDate: a[10] ?? null,
    version: a[11] ?? null,
    deletedUser: a[12] ?? null,
    deletedDate: a[13] ?? null,
    description: a[14] ?? null,
    monitoringThreshold: a[15] ?? null,
  }
}

function d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AdvancedAnalyticsMetricComparisonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    name: a[0] ?? null,
    valueA: a[1] ?? null,
    valueB: a[2] ?? null,
    difference: a[3] ?? null,
  }
}

function d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AdvancedAnalyticsPromotionEvidenceDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    versionId: a[0] ?? null,
    versionNumber: a[1] ?? null,
    trainedModelId: a[2] ?? null,
    modelName: a[3] ?? null,
    isActiveVersion: a[4] ?? null,
    instanceAllocated: a[5] ?? null,
    allocatedEntityAnalysisModelId: a[6] ?? null,
    producingRunId: a[7] ?? null,
    seed: a[8] ?? null,
    hasHeldOutTestSet: a[9] ?? null,
    splitSizes: d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticSplitSizes(a[10] ?? null),
    testMetrics: d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticSplitMetrics(a[11] ?? null),
    trainMetrics: d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticSplitMetrics(a[12] ?? null),
    calibration: d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticCalibrationInfo(a[13] ?? null),
    fit: d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticFitInfo(a[14] ?? null),
    priors: d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticPriors(a[15] ?? null),
    coefficients: ((v) => many(v, d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticCoefficient))(a[16] ?? null),
    warnings: ((v) => many(v, d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticWarning))(a[17] ?? null),
  }
}

function d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AdvancedAnalyticsVersionComparisonDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    versionA: d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AskJoobyAnalyticsModelVersionDto(a[0] ?? null),
    versionB: d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AskJoobyAnalyticsModelVersionDto(a[1] ?? null),
    sameSeed: a[2] ?? null,
    sameSplitSizes: a[3] ?? null,
    sameVariables: a[4] ?? null,
    metrics: ((v) => many(v, d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AdvancedAnalyticsMetricComparisonDto))(a[5] ?? null),
    warningsOnlyInA: a[6] ?? null,
    warningsOnlyInB: a[7] ?? null,
  }
}

function d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AskJoobyAnalyticsModelVersionDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    trainedModelId: a[2] ?? null,
    versionNumber: a[3] ?? null,
    isActive: a[4] ?? null,
    producingRunId: a[5] ?? null,
    createdUser: a[6] ?? null,
    createdDate: a[7] ?? null,
    testRows: a[8] ?? null,
    testRocAuc: a[9] ?? null,
    testAveragePrecision: a[10] ?? null,
    testLogLoss: a[11] ?? null,
    testBrierScore: a[12] ?? null,
    testExpectedCalibrationError: a[13] ?? null,
    warningCodes: a[14] ?? null,
    transformedVariableCount: a[15] ?? null,
    evidence: a[16] ?? null,
  }
}

function d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AskJoobyAnalyticsTrainedModelDto(value: unknown): unknown {
  if (value == null) return value
  const a = value as unknown[]
  return {
    id: a[0] ?? null,
    guid: a[1] ?? null,
    askJoobyAnalyticsInstanceId: a[2] ?? null,
    name: a[3] ?? null,
    kind: a[4] ?? null,
    source: a[5] ?? null,
    active: a[6] ?? null,
    activeVersionId: a[7] ?? null,
    activeVersionNumber: a[8] ?? null,
    correlationKey: a[9] ?? null,
    createdUser: a[10] ?? null,
    createdDate: a[11] ?? null,
    updatedDate: a[12] ?? null,
    version: a[13] ?? null,
    versions: ((v) => many(v, d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AskJoobyAnalyticsModelVersionDto))(a[14] ?? null),
  }
}

export const decoders: Record<string, Decoder> = {
  'Jube.App.Endpoints.ExhaustiveSearchInstanceSetActiveRequest': d_Jube_App_Endpoints_ExhaustiveSearchInstanceSetActiveRequest,
  'Jube.App.Endpoints.ExhaustiveSearchInstanceSetMonitoringThresholdRequest': d_Jube_App_Endpoints_ExhaustiveSearchInstanceSetMonitoringThresholdRequest,
  'Jube.App.Endpoints.Models.MeResponse': d_Jube_App_Endpoints_Models_MeResponse,
  'Jube.CaseRisk.Analytics.DistributionStats': d_Jube_CaseRisk_Analytics_DistributionStats,
  'Jube.CaseRisk.Analytics.Models.AgedCase': d_Jube_CaseRisk_Analytics_Models_AgedCase,
  'Jube.CaseRisk.Analytics.Models.AgingBucket': d_Jube_CaseRisk_Analytics_Models_AgingBucket,
  'Jube.CaseRisk.Analytics.Models.AgingReport': d_Jube_CaseRisk_Analytics_Models_AgingReport,
  'Jube.CaseRisk.Analytics.Models.CalibrationBin': d_Jube_CaseRisk_Analytics_Models_CalibrationBin,
  'Jube.CaseRisk.Analytics.Models.ChecklistSlaItem': d_Jube_CaseRisk_Analytics_Models_ChecklistSlaItem,
  'Jube.CaseRisk.Analytics.Models.ChecklistSlaReport': d_Jube_CaseRisk_Analytics_Models_ChecklistSlaReport,
  'Jube.CaseRisk.Analytics.Models.CycleTimeReport': d_Jube_CaseRisk_Analytics_Models_CycleTimeReport,
  'Jube.CaseRisk.Analytics.Models.FlowDay': d_Jube_CaseRisk_Analytics_Models_FlowDay,
  'Jube.CaseRisk.Analytics.Models.GainsPoint': d_Jube_CaseRisk_Analytics_Models_GainsPoint,
  'Jube.CaseRisk.Analytics.Models.HandoffBucket': d_Jube_CaseRisk_Analytics_Models_HandoffBucket,
  'Jube.CaseRisk.Analytics.Models.HandoffCase': d_Jube_CaseRisk_Analytics_Models_HandoffCase,
  'Jube.CaseRisk.Analytics.Models.HandoffReport': d_Jube_CaseRisk_Analytics_Models_HandoffReport,
  'Jube.CaseRisk.Analytics.Models.HistogramBucket': d_Jube_CaseRisk_Analytics_Models_HistogramBucket,
  'Jube.CaseRisk.Analytics.Models.MyDay': d_Jube_CaseRisk_Analytics_Models_MyDay,
  'Jube.CaseRisk.Analytics.Models.MyDayReport': d_Jube_CaseRisk_Analytics_Models_MyDayReport,
  'Jube.CaseRisk.Analytics.Models.PersonWorkload': d_Jube_CaseRisk_Analytics_Models_PersonWorkload,
  'Jube.CaseRisk.Analytics.Models.QaSampleReport': d_Jube_CaseRisk_Analytics_Models_QaSampleReport,
  'Jube.CaseRisk.Analytics.Models.RankingQualityReport': d_Jube_CaseRisk_Analytics_Models_RankingQualityReport,
  'Jube.CaseRisk.Analytics.Models.RhythmReport': d_Jube_CaseRisk_Analytics_Models_RhythmReport,
  'Jube.CaseRisk.Analytics.Models.RuleEffectiveness': d_Jube_CaseRisk_Analytics_Models_RuleEffectiveness,
  'Jube.CaseRisk.Analytics.Models.SlaDimensionSummary': d_Jube_CaseRisk_Analytics_Models_SlaDimensionSummary,
  'Jube.CaseRisk.Analytics.Models.SlaReport': d_Jube_CaseRisk_Analytics_Models_SlaReport,
  'Jube.CaseRisk.Analytics.Models.SlaWatch': d_Jube_CaseRisk_Analytics_Models_SlaWatch,
  'Jube.CaseRisk.Analytics.Models.SlaWeek': d_Jube_CaseRisk_Analytics_Models_SlaWeek,
  'Jube.CaseRisk.Analytics.Models.StatusDwell': d_Jube_CaseRisk_Analytics_Models_StatusDwell,
  'Jube.CaseRisk.Analytics.Models.TeamWorkload': d_Jube_CaseRisk_Analytics_Models_TeamWorkload,
  'Jube.CaseRisk.Analytics.Models.WorkloadReport': d_Jube_CaseRisk_Analytics_Models_WorkloadReport,
  'Jube.Data.Query.DynamicResultsSchema.DynamicResultsSchemaDto': d_Jube_Data_Query_DynamicResultsSchema_DynamicResultsSchemaDto,
  'Jube.Data.Query.GetAskJoobyStartupStatsQuery.GetAskJoobyStartupStatsQueryDto': d_Jube_Data_Query_GetAskJoobyStartupStatsQuery_GetAskJoobyStartupStatsQueryDto,
  'Jube.Dto.ApplicationLogEntry.ApplicationLogEntryDto': d_Jube_Dto_ApplicationLogEntry_ApplicationLogEntryDto,
  'Jube.Dto.ArchiverStagePerformanceCounter.ArchiverStagePerformanceCounterDto': d_Jube_Dto_ArchiverStagePerformanceCounter_ArchiverStagePerformanceCounterDto,
  'Jube.Dto.ArchiverWarning.ArchiverWarningDto': d_Jube_Dto_ArchiverWarning_ArchiverWarningDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyApprovalDecisionRequestDto': d_Jube_Dto_AskJoobyConversation_AskJoobyApprovalDecisionRequestDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyConversationDto': d_Jube_Dto_AskJoobyConversation_AskJoobyConversationDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyConversationEntryDto': d_Jube_Dto_AskJoobyConversation_AskJoobyConversationEntryDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyConversationPageDto': d_Jube_Dto_AskJoobyConversation_AskJoobyConversationPageDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyFeedbackRequestDto': d_Jube_Dto_AskJoobyConversation_AskJoobyFeedbackRequestDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyFileDto': d_Jube_Dto_AskJoobyConversation_AskJoobyFileDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyFileUploadRequestDto': d_Jube_Dto_AskJoobyConversation_AskJoobyFileUploadRequestDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyGuidanceRequestDto': d_Jube_Dto_AskJoobyConversation_AskJoobyGuidanceRequestDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyMessageAttachmentDto': d_Jube_Dto_AskJoobyConversation_AskJoobyMessageAttachmentDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyPendingApprovalDto': d_Jube_Dto_AskJoobyConversation_AskJoobyPendingApprovalDto,
  'Jube.Dto.AskJoobyConversation.AskJoobySendMessageRequestDto': d_Jube_Dto_AskJoobyConversation_AskJoobySendMessageRequestDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyStartConversationRequestDto': d_Jube_Dto_AskJoobyConversation_AskJoobyStartConversationRequestDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyStreamItemDto': d_Jube_Dto_AskJoobyConversation_AskJoobyStreamItemDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyTurnHealthDto': d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyTurnHealthMeasureDto': d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthMeasureDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyTurnHealthMeterDto': d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthMeterDto,
  'Jube.Dto.AskJoobyConversation.AskJoobyTurnHealthReasonDto': d_Jube_Dto_AskJoobyConversation_AskJoobyTurnHealthReasonDto,
  'Jube.Dto.AskJoobyMemory.AskJoobyMemoryDto': d_Jube_Dto_AskJoobyMemory_AskJoobyMemoryDto,
  'Jube.Dto.AskJoobyRagChunk.AskJoobyRagChunkDto': d_Jube_Dto_AskJoobyRagChunk_AskJoobyRagChunkDto,
  'Jube.Dto.Authentication.AuthenticationMethodsDto': d_Jube_Dto_Authentication_AuthenticationMethodsDto,
  'Jube.Dto.Authentication.AuthenticationRequestDto': d_Jube_Dto_Authentication_AuthenticationRequestDto,
  'Jube.Dto.Authentication.AuthenticationResponseDto': d_Jube_Dto_Authentication_AuthenticationResponseDto,
  'Jube.Dto.Authentication.AuthenticationSchemaRequestDto': d_Jube_Dto_Authentication_AuthenticationSchemaRequestDto,
  'Jube.Dto.Authentication.ChangePasswordRequestDto': d_Jube_Dto_Authentication_ChangePasswordRequestDto,
  'Jube.Dto.Authentication.PasswordSchemeDto': d_Jube_Dto_Authentication_PasswordSchemeDto,
  'Jube.Dto.Authentication.TotpEnrolmentCodeDto': d_Jube_Dto_Authentication_TotpEnrolmentCodeDto,
  'Jube.Dto.Authentication.TotpEnrolmentConfirmRequestDto': d_Jube_Dto_Authentication_TotpEnrolmentConfirmRequestDto,
  'Jube.Dto.Authentication.TotpEnrolmentDto': d_Jube_Dto_Authentication_TotpEnrolmentDto,
  'Jube.Dto.BackgroundJobPerformanceCounter.BackgroundJobPerformanceCounterDto': d_Jube_Dto_BackgroundJobPerformanceCounter_BackgroundJobPerformanceCounterDto,
  'Jube.Dto.BackgroundQueuePerformanceCounter.BackgroundQueuePerformanceCounterDto': d_Jube_Dto_BackgroundQueuePerformanceCounter_BackgroundQueuePerformanceCounterDto,
  'Jube.Dto.CachePayloadLatestRemovalBatch.CachePayloadLatestRemovalBatchDto': d_Jube_Dto_CachePayloadLatestRemovalBatch_CachePayloadLatestRemovalBatchDto,
  'Jube.Dto.CachePayloadRemovalBatch.CachePayloadRemovalBatchDto': d_Jube_Dto_CachePayloadRemovalBatch_CachePayloadRemovalBatchDto,
  'Jube.Dto.CacheTtlCounterEntryRemovalBatch.CacheTtlCounterEntryRemovalBatchDto': d_Jube_Dto_CacheTtlCounterEntryRemovalBatch_CacheTtlCounterEntryRemovalBatchDto,
  'Jube.Dto.CaptureQueueHealth.CaptureQueueHealthDto': d_Jube_Dto_CaptureQueueHealth_CaptureQueueHealthDto,
  'Jube.Dto.CaseCreationStagePerformanceCounter.CaseCreationStagePerformanceCounterDto': d_Jube_Dto_CaseCreationStagePerformanceCounter_CaseCreationStagePerformanceCounterDto,
  'Jube.Dto.CaseCreationWarning.CaseCreationWarningDto': d_Jube_Dto_CaseCreationWarning_CaseCreationWarningDto,
  'Jube.Dto.ContainerLogEntry.ContainerLogEntryDto': d_Jube_Dto_ContainerLogEntry_ContainerLogEntryDto,
  'Jube.Dto.DockerContainerMetric.DockerContainerMetricDto': d_Jube_Dto_DockerContainerMetric_DockerContainerMetricDto,
  'Jube.Dto.DockerEvent.DockerEventDto': d_Jube_Dto_DockerEvent_DockerEventDto,
  'Jube.Dto.DockerHostMetric.DockerHostMetricDto': d_Jube_Dto_DockerHostMetric_DockerHostMetricDto,
  'Jube.Dto.DotNetRuntimeMetric.DotNetRuntimeMetricDto': d_Jube_Dto_DotNetRuntimeMetric_DotNetRuntimeMetricDto,
  'Jube.Dto.DynamicSqlPerformanceCounter.DynamicSqlPerformanceCounterDto': d_Jube_Dto_DynamicSqlPerformanceCounter_DynamicSqlPerformanceCounterDto,
  'Jube.Dto.EntityAnalysisAsynchronousQueueBalance.EntityAnalysisAsynchronousQueueBalanceDto': d_Jube_Dto_EntityAnalysisAsynchronousQueueBalance_EntityAnalysisAsynchronousQueueBalanceDto,
  'Jube.Dto.EntityAnalysisInlineScript.EntityAnalysisInlineScriptDto': d_Jube_Dto_EntityAnalysisInlineScript_EntityAnalysisInlineScriptDto,
  'Jube.Dto.EntityAnalysisModel.EntityAnalysisModelApprovalRequirementDto': d_Jube_Dto_EntityAnalysisModel_EntityAnalysisModelApprovalRequirementDto,
  'Jube.Dto.EntityAnalysisModel.EntityAnalysisModelDto': d_Jube_Dto_EntityAnalysisModel_EntityAnalysisModelDto,
  'Jube.Dto.EntityAnalysisModelAbstractionCalculation.EntityAnalysisModelAbstractionCalculationDto': d_Jube_Dto_EntityAnalysisModelAbstractionCalculation_EntityAnalysisModelAbstractionCalculationDto,
  'Jube.Dto.EntityAnalysisModelAbstractionRule.EntityAnalysisModelAbstractionRuleDto': d_Jube_Dto_EntityAnalysisModelAbstractionRule_EntityAnalysisModelAbstractionRuleDto,
  'Jube.Dto.EntityAnalysisModelActivationRule.EntityAnalysisModelActivationRuleDto': d_Jube_Dto_EntityAnalysisModelActivationRule_EntityAnalysisModelActivationRuleDto,
  'Jube.Dto.EntityAnalysisModelActivationRule.ShadowVariantRequestDto': d_Jube_Dto_EntityAnalysisModelActivationRule_ShadowVariantRequestDto,
  'Jube.Dto.EntityAnalysisModelActivationRule.ShadowVariantResultDto': d_Jube_Dto_EntityAnalysisModelActivationRule_ShadowVariantResultDto,
  'Jube.Dto.EntityAnalysisModelActivationRuleOverride.EntityAnalysisModelActivationRuleOverrideDto': d_Jube_Dto_EntityAnalysisModelActivationRuleOverride_EntityAnalysisModelActivationRuleOverrideDto,
  'Jube.Dto.EntityAnalysisModelAsynchronousQueueBalance.EntityAnalysisModelAsynchronousQueueBalanceDto': d_Jube_Dto_EntityAnalysisModelAsynchronousQueueBalance_EntityAnalysisModelAsynchronousQueueBalanceDto,
  'Jube.Dto.EntityAnalysisModelDictionary.EntityAnalysisModelDictionaryDto': d_Jube_Dto_EntityAnalysisModelDictionary_EntityAnalysisModelDictionaryDto,
  'Jube.Dto.EntityAnalysisModelDictionaryKvp.EntityAnalysisModelDictionaryKvpCsvUploadResultDto': d_Jube_Dto_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictionaryKvpCsvUploadResultDto,
  'Jube.Dto.EntityAnalysisModelDictionaryKvp.EntityAnalysisModelDictionaryKvpDto': d_Jube_Dto_EntityAnalysisModelDictionaryKvp_EntityAnalysisModelDictionaryKvpDto,
  'Jube.Dto.EntityAnalysisModelGatewayRule.EntityAnalysisModelGatewayRuleDto': d_Jube_Dto_EntityAnalysisModelGatewayRule_EntityAnalysisModelGatewayRuleDto,
  'Jube.Dto.EntityAnalysisModelHttpAdaptation.EntityAnalysisModelHttpAdaptationDto': d_Jube_Dto_EntityAnalysisModelHttpAdaptation_EntityAnalysisModelHttpAdaptationDto,
  'Jube.Dto.EntityAnalysisModelInlineFunction.EntityAnalysisModelInlineFunctionDto': d_Jube_Dto_EntityAnalysisModelInlineFunction_EntityAnalysisModelInlineFunctionDto,
  'Jube.Dto.EntityAnalysisModelInlineScript.EntityAnalysisModelInlineScriptDto': d_Jube_Dto_EntityAnalysisModelInlineScript_EntityAnalysisModelInlineScriptDto,
  'Jube.Dto.EntityAnalysisModelList.EntityAnalysisModelListDto': d_Jube_Dto_EntityAnalysisModelList_EntityAnalysisModelListDto,
  'Jube.Dto.EntityAnalysisModelListValue.EntityAnalysisModelListValueCsvUploadResultDto': d_Jube_Dto_EntityAnalysisModelListValue_EntityAnalysisModelListValueCsvUploadResultDto,
  'Jube.Dto.EntityAnalysisModelListValue.EntityAnalysisModelListValueDto': d_Jube_Dto_EntityAnalysisModelListValue_EntityAnalysisModelListValueDto,
  'Jube.Dto.EntityAnalysisModelOverride.EntityAnalysisModelOverrideDto': d_Jube_Dto_EntityAnalysisModelOverride_EntityAnalysisModelOverrideDto,
  'Jube.Dto.EntityAnalysisModelProcessingCounter.EntityAnalysisModelProcessingCounterDto': d_Jube_Dto_EntityAnalysisModelProcessingCounter_EntityAnalysisModelProcessingCounterDto,
  'Jube.Dto.EntityAnalysisModelReprocessingRule.EntityAnalysisModelReprocessingRuleDto': d_Jube_Dto_EntityAnalysisModelReprocessingRule_EntityAnalysisModelReprocessingRuleDto,
  'Jube.Dto.EntityAnalysisModelReprocessingRuleInstance.EntityAnalysisModelReprocessingRuleInstanceDto': d_Jube_Dto_EntityAnalysisModelReprocessingRuleInstance_EntityAnalysisModelReprocessingRuleInstanceDto,
  'Jube.Dto.EntityAnalysisModelRequestXPath.EntityAnalysisModelRequestXPathDto': d_Jube_Dto_EntityAnalysisModelRequestXPath_EntityAnalysisModelRequestXPathDto,
  'Jube.Dto.EntityAnalysisModelResponseElevationRange.EntityAnalysisModelResponseElevationRangeDto': d_Jube_Dto_EntityAnalysisModelResponseElevationRange_EntityAnalysisModelResponseElevationRangeDto,
  'Jube.Dto.EntityAnalysisModelResponseTimePipelineCounter.EntityAnalysisModelResponseTimePipelineCounterDto': d_Jube_Dto_EntityAnalysisModelResponseTimePipelineCounter_EntityAnalysisModelResponseTimePipelineCounterDto,
  'Jube.Dto.EntityAnalysisModelSanction.EntityAnalysisModelSanctionDto': d_Jube_Dto_EntityAnalysisModelSanction_EntityAnalysisModelSanctionDto,
  'Jube.Dto.EntityAnalysisModelStagePerformanceCounter.EntityAnalysisModelStagePerformanceCounterDto': d_Jube_Dto_EntityAnalysisModelStagePerformanceCounter_EntityAnalysisModelStagePerformanceCounterDto,
  'Jube.Dto.EntityAnalysisModelTag.EntityAnalysisModelTagDto': d_Jube_Dto_EntityAnalysisModelTag_EntityAnalysisModelTagDto,
  'Jube.Dto.EntityAnalysisModelTaskPerformanceCounter.EntityAnalysisModelTaskPerformanceCounterDto': d_Jube_Dto_EntityAnalysisModelTaskPerformanceCounter_EntityAnalysisModelTaskPerformanceCounterDto,
  'Jube.Dto.EntityAnalysisModelTtlCounter.EntityAnalysisModelTtlCounterDto': d_Jube_Dto_EntityAnalysisModelTtlCounter_EntityAnalysisModelTtlCounterDto,
  'Jube.Dto.EntityApproval.EntityApprovalActionRequestDto': d_Jube_Dto_EntityApproval_EntityApprovalActionRequestDto,
  'Jube.Dto.EntityApproval.EntityApprovalBulkDto': d_Jube_Dto_EntityApproval_EntityApprovalBulkDto,
  'Jube.Dto.EntityApproval.EntityApprovalBulkResultDto': d_Jube_Dto_EntityApproval_EntityApprovalBulkResultDto,
  'Jube.Dto.EntityApproval.EntityApprovalChangeDto': d_Jube_Dto_EntityApproval_EntityApprovalChangeDto,
  'Jube.Dto.EntityApproval.EntityApprovalChangeLineDto': d_Jube_Dto_EntityApproval_EntityApprovalChangeLineDto,
  'Jube.Dto.EntityApproval.EntityApprovalChangesDto': d_Jube_Dto_EntityApproval_EntityApprovalChangesDto,
  'Jube.Dto.EntityApproval.EntityApprovalDecisionDto': d_Jube_Dto_EntityApproval_EntityApprovalDecisionDto,
  'Jube.Dto.EntityApproval.EntityApprovalDto': d_Jube_Dto_EntityApproval_EntityApprovalDto,
  'Jube.Dto.EntityApproval.EntityApprovalOverrideScopeDto': d_Jube_Dto_EntityApproval_EntityApprovalOverrideScopeDto,
  'Jube.Dto.EntityApproval.EntityApprovalProcessStartedDto': d_Jube_Dto_EntityApproval_EntityApprovalProcessStartedDto,
  'Jube.Dto.EntityApproval.EntityApprovalStatusDto': d_Jube_Dto_EntityApproval_EntityApprovalStatusDto,
  'Jube.Dto.EntityApproval.PendingApprovalDto': d_Jube_Dto_EntityApproval_PendingApprovalDto,
  'Jube.Dto.EtcdClusterEvent.EtcdClusterEventDto': d_Jube_Dto_EtcdClusterEvent_EtcdClusterEventDto,
  'Jube.Dto.EtcdMemberStatus.EtcdMemberStatusDto': d_Jube_Dto_EtcdMemberStatus_EtcdMemberStatusDto,
  'Jube.Dto.ExhaustiveInstanceDataset.DatasetDistinctValueDto': d_Jube_Dto_ExhaustiveInstanceDataset_DatasetDistinctValueDto,
  'Jube.Dto.ExhaustiveInstanceDataset.ExhaustiveInstanceDatasetColumnDto': d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetColumnDto,
  'Jube.Dto.ExhaustiveInstanceDataset.ExhaustiveInstanceDatasetDto': d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetDto,
  'Jube.Dto.ExhaustiveInstanceDataset.ExhaustiveInstanceDatasetMappingColumnDto': d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetMappingColumnDto,
  'Jube.Dto.ExhaustiveInstanceDataset.ExhaustiveInstanceDatasetMappingDto': d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetMappingDto,
  'Jube.Dto.ExhaustiveInstanceDataset.ExhaustiveInstanceDatasetUploadDto': d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetUploadDto,
  'Jube.Dto.ExhaustiveInstanceDataset.ExhaustiveInstanceDatasetUploadErrorDto': d_Jube_Dto_ExhaustiveInstanceDataset_ExhaustiveInstanceDatasetUploadErrorDto,
  'Jube.Dto.ExhaustiveSearchInstance.ExhaustiveSearchInstanceDto': d_Jube_Dto_ExhaustiveSearchInstance_ExhaustiveSearchInstanceDto,
  'Jube.Dto.Filter.FilterCountGroupDto': d_Jube_Dto_Filter_FilterCountGroupDto,
  'Jube.Dto.Filter.FilterCountResultDto': d_Jube_Dto_Filter_FilterCountResultDto,
  'Jube.Dto.Filter.FilterFieldDto': d_Jube_Dto_Filter_FilterFieldDto,
  'Jube.Dto.HaProxyReachabilityProbe.HaProxyReachabilityProbeDto': d_Jube_Dto_HaProxyReachabilityProbe_HaProxyReachabilityProbeDto,
  'Jube.Dto.HaProxyServerStatus.HaProxyServerStatusDto': d_Jube_Dto_HaProxyServerStatus_HaProxyServerStatusDto,
  'Jube.Dto.HashCacheAssemblyInstanceJournal.HashCacheAssemblyInstanceJournalDto': d_Jube_Dto_HashCacheAssemblyInstanceJournal_HashCacheAssemblyInstanceJournalDto,
  'Jube.Dto.Hold.ResponseHold': d_Jube_Dto_Hold_ResponseHold,
  'Jube.Dto.Hold.ResponseHoldDecision': d_Jube_Dto_Hold_ResponseHoldDecision,
  'Jube.Dto.Hold.ResponseHoldLeg': d_Jube_Dto_Hold_ResponseHoldLeg,
  'Jube.Dto.HttpProcessingCounter.HttpProcessingCounterDto': d_Jube_Dto_HttpProcessingCounter_HttpProcessingCounterDto,
  'Jube.Dto.Invoke.AdvancedAnalyticsRecallContributionDto': d_Jube_Dto_Invoke_AdvancedAnalyticsRecallContributionDto,
  'Jube.Dto.Invoke.AdvancedAnalyticsRecallDto': d_Jube_Dto_Invoke_AdvancedAnalyticsRecallDto,
  'Jube.Dto.Invoke.ExhaustiveBatchRecallResultDto': d_Jube_Dto_Invoke_ExhaustiveBatchRecallResultDto,
  'Jube.Dto.Invoke.ExhaustiveBatchRecallRowDto': d_Jube_Dto_Invoke_ExhaustiveBatchRecallRowDto,
  'Jube.Dto.Invoke.ExhaustiveRecallDto': d_Jube_Dto_Invoke_ExhaustiveRecallDto,
  'Jube.Dto.Invoke.ExhaustiveRecallVariableRelevanceDto': d_Jube_Dto_Invoke_ExhaustiveRecallVariableRelevanceDto,
  'Jube.Dto.Invoke.SanctionAggregationDto': d_Jube_Dto_Invoke_SanctionAggregationDto,
  'Jube.Dto.Invoke.SanctionAggregationsDto': d_Jube_Dto_Invoke_SanctionAggregationsDto,
  'Jube.Dto.Invoke.SanctionEntryDto': d_Jube_Dto_Invoke_SanctionEntryDto,
  'Jube.Dto.Invoke.SanctionSearchRequestDto': d_Jube_Dto_Invoke_SanctionSearchRequestDto,
  'Jube.Dto.Invoke.SanctionSearchResponseDto': d_Jube_Dto_Invoke_SanctionSearchResponseDto,
  'Jube.Dto.Invoke.SanctionSourceAggregationDto': d_Jube_Dto_Invoke_SanctionSourceAggregationDto,
  'Jube.Dto.LocalCacheInstanceKey.LocalCacheInstanceKeyDto': d_Jube_Dto_LocalCacheInstanceKey_LocalCacheInstanceKeyDto,
  'Jube.Dto.LocalCacheInstanceLru.LocalCacheInstanceLruDto': d_Jube_Dto_LocalCacheInstanceLru_LocalCacheInstanceLruDto,
  'Jube.Dto.ModelInvokeWarning.ModelInvokeWarningDto': d_Jube_Dto_ModelInvokeWarning_ModelInvokeWarningDto,
  'Jube.Dto.OpenTelemetryExclude.OpenTelemetryExcludeDto': d_Jube_Dto_OpenTelemetryExclude_OpenTelemetryExcludeDto,
  'Jube.Dto.OpenTelemetryLogCounter.OpenTelemetryLogCounterDto': d_Jube_Dto_OpenTelemetryLogCounter_OpenTelemetryLogCounterDto,
  'Jube.Dto.OpenTelemetryMetric.OpenTelemetryMetricDto': d_Jube_Dto_OpenTelemetryMetric_OpenTelemetryMetricDto,
  'Jube.Dto.OtlpDispatchCounter.OtlpDispatchCounterDto': d_Jube_Dto_OtlpDispatchCounter_OtlpDispatchCounterDto,
  'Jube.Dto.OverlayNetworkTaskDrift.OverlayNetworkTaskDriftDto': d_Jube_Dto_OverlayNetworkTaskDrift_OverlayNetworkTaskDriftDto,
  'Jube.Dto.PatroniClusterEvent.PatroniClusterEventDto': d_Jube_Dto_PatroniClusterEvent_PatroniClusterEventDto,
  'Jube.Dto.PatroniMemberStatus.PatroniMemberStatusDto': d_Jube_Dto_PatroniMemberStatus_PatroniMemberStatusDto,
  'Jube.Dto.Payload.BacktestChartRequest': d_Jube_Dto_Payload_BacktestChartRequest,
  'Jube.Dto.Payload.ColumnStatistics': d_Jube_Dto_Payload_ColumnStatistics,
  'Jube.Dto.Payload.HistogramBucket': d_Jube_Dto_Payload_HistogramBucket,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.ApplicationLogEntry.ApplicationLogEntryDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ApplicationLogEntry_ApplicationLogEntryDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.ArchiverStagePerformanceCounter.ArchiverStagePerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ArchiverStagePerformanceCounter_ArchiverStagePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.ArchiverWarning.ArchiverWarningDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ArchiverWarning_ArchiverWarningDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.BackgroundJobPerformanceCounter.BackgroundJobPerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_BackgroundJobPerformanceCounter_BackgroundJobPerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.BackgroundQueuePerformanceCounter.BackgroundQueuePerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_BackgroundQueuePerformanceCounter_BackgroundQueuePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.CachePayloadLatestRemovalBatch.CachePayloadLatestRemovalBatchDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CachePayloadLatestRemovalBatch_CachePayloadLatestRemovalBatchDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.CachePayloadRemovalBatch.CachePayloadRemovalBatchDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CachePayloadRemovalBatch_CachePayloadRemovalBatchDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.CacheTtlCounterEntryRemovalBatch.CacheTtlCounterEntryRemovalBatchDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CacheTtlCounterEntryRemovalBatch_CacheTtlCounterEntryRemovalBatchDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.CaptureQueueHealth.CaptureQueueHealthDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CaptureQueueHealth_CaptureQueueHealthDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.CaseCreationStagePerformanceCounter.CaseCreationStagePerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CaseCreationStagePerformanceCounter_CaseCreationStagePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.CaseCreationWarning.CaseCreationWarningDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_CaseCreationWarning_CaseCreationWarningDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.ContainerLogEntry.ContainerLogEntryDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ContainerLogEntry_ContainerLogEntryDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.DockerContainerMetric.DockerContainerMetricDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DockerContainerMetric_DockerContainerMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.DockerEvent.DockerEventDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DockerEvent_DockerEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.DockerHostMetric.DockerHostMetricDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DockerHostMetric_DockerHostMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.DotNetRuntimeMetric.DotNetRuntimeMetricDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DotNetRuntimeMetric_DotNetRuntimeMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.DynamicSqlPerformanceCounter.DynamicSqlPerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_DynamicSqlPerformanceCounter_DynamicSqlPerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EntityAnalysisAsynchronousQueueBalance.EntityAnalysisAsynchronousQueueBalanceDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisAsynchronousQueueBalance_EntityAnalysisAsynchronousQueueBalanceDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EntityAnalysisModelAsynchronousQueueBalance.EntityAnalysisModelAsynchronousQueueBalanceDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelAsynchronousQueueBalance_EntityAnalysisModelAsynchronousQueueBalanceDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EntityAnalysisModelProcessingCounter.EntityAnalysisModelProcessingCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelProcessingCounter_EntityAnalysisModelProcessingCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EntityAnalysisModelResponseTimePipelineCounter.EntityAnalysisModelResponseTimePipelineCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelResponseTimePipelineCounter_EntityAnalysisModelResponseTimePipelineCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EntityAnalysisModelStagePerformanceCounter.EntityAnalysisModelStagePerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelStagePerformanceCounter_EntityAnalysisModelStagePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EntityAnalysisModelTaskPerformanceCounter.EntityAnalysisModelTaskPerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EntityAnalysisModelTaskPerformanceCounter_EntityAnalysisModelTaskPerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EtcdClusterEvent.EtcdClusterEventDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EtcdClusterEvent_EtcdClusterEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.EtcdMemberStatus.EtcdMemberStatusDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_EtcdMemberStatus_EtcdMemberStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.HaProxyReachabilityProbe.HaProxyReachabilityProbeDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HaProxyReachabilityProbe_HaProxyReachabilityProbeDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.HaProxyServerStatus.HaProxyServerStatusDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HaProxyServerStatus_HaProxyServerStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.HashCacheAssemblyInstanceJournal.HashCacheAssemblyInstanceJournalDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HashCacheAssemblyInstanceJournal_HashCacheAssemblyInstanceJournalDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.HttpProcessingCounter.HttpProcessingCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_HttpProcessingCounter_HttpProcessingCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.LocalCacheInstanceKey.LocalCacheInstanceKeyDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_LocalCacheInstanceKey_LocalCacheInstanceKeyDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.LocalCacheInstanceLru.LocalCacheInstanceLruDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_LocalCacheInstanceLru_LocalCacheInstanceLruDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.ModelInvokeWarning.ModelInvokeWarningDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_ModelInvokeWarning_ModelInvokeWarningDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.OpenTelemetryMetric.OpenTelemetryMetricDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_OpenTelemetryMetric_OpenTelemetryMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.OtlpDispatchCounter.OtlpDispatchCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_OtlpDispatchCounter_OtlpDispatchCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.OverlayNetworkTaskDrift.OverlayNetworkTaskDriftDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_OverlayNetworkTaskDrift_OverlayNetworkTaskDriftDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PatroniClusterEvent.PatroniClusterEventDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PatroniClusterEvent_PatroniClusterEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PatroniMemberStatus.PatroniMemberStatusDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PatroniMemberStatus_PatroniMemberStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PostgresActivity.PostgresActivityDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresActivity_PostgresActivityDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PostgresIndexStatistics.PostgresIndexStatisticsDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresIndexStatistics_PostgresIndexStatisticsDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PostgresLogEntry.PostgresLogEntryDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresLogEntry_PostgresLogEntryDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PostgresMetric.PostgresMetricDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresMetric_PostgresMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PostgresReplicationStatus.PostgresReplicationStatusDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresReplicationStatus_PostgresReplicationStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PostgresStatementStatistics.PostgresStatementStatisticsDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresStatementStatistics_PostgresStatementStatisticsDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.PostgresTableStatistics.PostgresTableStatisticsDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_PostgresTableStatistics_PostgresTableStatisticsDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.Repository.DynamicSqlQueryLog.DynamicSqlQueryLogDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_Repository_DynamicSqlQueryLog_DynamicSqlQueryLogDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.Repository.VisualisationRegistryDatasourceExecutionLog.VisualisationRegistryDatasourceExecutionLogDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_Repository_VisualisationRegistryDatasourceExecutionLog_VisualisationRegistryDatasourceExecutionLogDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespCallCounter.RespCallCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespCallCounter_RespCallCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespConnectionEvent.RespConnectionEventDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespConnectionEvent_RespConnectionEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespConnectionMultiplexerMetric.RespConnectionMultiplexerMetricDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespConnectionMultiplexerMetric_RespConnectionMultiplexerMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespMessageQueuePerformanceCounter.RespMessageQueuePerformanceCounterDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespMessageQueuePerformanceCounter_RespMessageQueuePerformanceCounterDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespMetric.RespMetricDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespMetric_RespMetricDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespOrchestratorEvent.RespOrchestratorEventDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespOrchestratorEvent_RespOrchestratorEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespOrchestratorQuorum.RespOrchestratorQuorumDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespOrchestratorQuorum_RespOrchestratorQuorumDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespOrchestratorStatus.RespOrchestratorStatusDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespOrchestratorStatus_RespOrchestratorStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespSentinelEvent.RespSentinelEventDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespSentinelEvent_RespSentinelEventDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespSentinelStatus.RespSentinelStatusDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespSentinelStatus_RespSentinelStatusDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.RespSlowOperation.RespSlowOperationDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_RespSlowOperation_RespSlowOperationDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.UserLogin.UserLoginDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_UserLogin_UserLoginDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.UserLogout.UserLogoutDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_UserLogout_UserLogoutDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadResult`1[[Jube.Dto.WafAttack.WafAttackDto, Jube.Dto, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]': d_Jube_Dto_Payload_PayloadResult_1__Jube_Dto_WafAttack_WafAttackDto__Jube_Dto__Version_1_0_0_0__Culture_neutral__PublicKeyToken_null__,
  'Jube.Dto.Payload.PayloadStatistics': d_Jube_Dto_Payload_PayloadStatistics,
  'Jube.Dto.Payload.StatisticsChartRequest': d_Jube_Dto_Payload_StatisticsChartRequest,
  'Jube.Dto.Payload.WatcherSummaryChartRequest': d_Jube_Dto_Payload_WatcherSummaryChartRequest,
  'Jube.Dto.Payload.WatcherSummaryRule': d_Jube_Dto_Payload_WatcherSummaryRule,
  'Jube.Dto.PostgresActivity.PostgresActivityDto': d_Jube_Dto_PostgresActivity_PostgresActivityDto,
  'Jube.Dto.PostgresIndexStatistics.PostgresIndexStatisticsDto': d_Jube_Dto_PostgresIndexStatistics_PostgresIndexStatisticsDto,
  'Jube.Dto.PostgresLock.PostgresLockDto': d_Jube_Dto_PostgresLock_PostgresLockDto,
  'Jube.Dto.PostgresLogEntry.PostgresLogEntryDto': d_Jube_Dto_PostgresLogEntry_PostgresLogEntryDto,
  'Jube.Dto.PostgresMetric.PostgresMetricDto': d_Jube_Dto_PostgresMetric_PostgresMetricDto,
  'Jube.Dto.PostgresReplicationStatus.PostgresReplicationStatusDto': d_Jube_Dto_PostgresReplicationStatus_PostgresReplicationStatusDto,
  'Jube.Dto.PostgresStatementStatistics.PostgresStatementStatisticsDto': d_Jube_Dto_PostgresStatementStatistics_PostgresStatementStatisticsDto,
  'Jube.Dto.PostgresTableStatistics.PostgresTableStatisticsDto': d_Jube_Dto_PostgresTableStatistics_PostgresTableStatisticsDto,
  'Jube.Dto.Preservation.PreservationSnapshotDto': d_Jube_Dto_Preservation_PreservationSnapshotDto,
  'Jube.Dto.Query.AdvancedAnalyticsNarrative.AdvancedAnalyticsNarrativeDto': d_Jube_Dto_Query_AdvancedAnalyticsNarrative_AdvancedAnalyticsNarrativeDto,
  'Jube.Dto.Query.AskJoobyConversationSearch.AskJoobyConversationSearchDetailDto': d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchDetailDto,
  'Jube.Dto.Query.AskJoobyConversationSearch.AskJoobyConversationSearchListDto': d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchListDto,
  'Jube.Dto.Query.AskJoobyConversationSearch.AskJoobyConversationSearchRequestDto': d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchRequestDto,
  'Jube.Dto.Query.AskJoobyConversationSearch.AskJoobyConversationSearchRowDto': d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchRowDto,
  'Jube.Dto.Query.AskJoobyConversationSearch.AskJoobyConversationSearchTurnDto': d_Jube_Dto_Query_AskJoobyConversationSearch_AskJoobyConversationSearchTurnDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorControlResultDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorControlResultDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorDetailDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorDetailDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorEventDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorEventDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorGuardRejectionDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorGuardRejectionDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorHealthFindingDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorHealthFindingDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorModelCallDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorModelCallDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorNodeDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorNodeDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorPathDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorPathItemDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathItemDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorPathMarkerDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathMarkerDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorPathRevisionDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathRevisionDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorPathStepDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorPathStepDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorRowDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorRowDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorSteerDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorSteerDto,
  'Jube.Dto.Query.AskJoobyRunMonitor.AskJoobyRunMonitorToolCallDto': d_Jube_Dto_Query_AskJoobyRunMonitor_AskJoobyRunMonitorToolCallDto,
  'Jube.Dto.Query.CaseAnalytics.CaseAnalyticsChartRequestDto': d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsChartRequestDto,
  'Jube.Dto.Query.CaseAnalytics.CaseAnalyticsHeadlineDto': d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsHeadlineDto,
  'Jube.Dto.Query.CaseAnalytics.CaseAnalyticsRequestDto': d_Jube_Dto_Query_CaseAnalytics_CaseAnalyticsRequestDto,
  'Jube.Dto.Query.CaseBulk.CaseBulkCloseDto': d_Jube_Dto_Query_CaseBulk_CaseBulkCloseDto,
  'Jube.Dto.Query.CaseBulk.CaseBulkItemDto': d_Jube_Dto_Query_CaseBulk_CaseBulkItemDto,
  'Jube.Dto.Query.CaseBulk.CaseBulkReassignDto': d_Jube_Dto_Query_CaseBulk_CaseBulkReassignDto,
  'Jube.Dto.Query.CaseBulk.CaseBulkResultDto': d_Jube_Dto_Query_CaseBulk_CaseBulkResultDto,
  'Jube.Dto.Query.CaseByCaseKeyValue.CaseByCaseKeyValueDto': d_Jube_Dto_Query_CaseByCaseKeyValue_CaseByCaseKeyValueDto,
  'Jube.Dto.Query.CaseById.CaseByIdActivationDto': d_Jube_Dto_Query_CaseById_CaseByIdActivationDto,
  'Jube.Dto.Query.CaseById.CaseByIdDto': d_Jube_Dto_Query_CaseById_CaseByIdDto,
  'Jube.Dto.Query.CaseById.CaseByIdFieldEntryDto': d_Jube_Dto_Query_CaseById_CaseByIdFieldEntryDto,
  'Jube.Dto.Query.CaseBySessionCaseSearchCompile.CaseBySessionCaseSearchCompileActivationDto': d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileActivationDto,
  'Jube.Dto.Query.CaseBySessionCaseSearchCompile.CaseBySessionCaseSearchCompileDto': d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileDto,
  'Jube.Dto.Query.CaseBySessionCaseSearchCompile.CaseBySessionCaseSearchCompileFieldEntryDto': d_Jube_Dto_Query_CaseBySessionCaseSearchCompile_CaseBySessionCaseSearchCompileFieldEntryDto,
  'Jube.Dto.Query.CaseChecklist.CaseChecklistDto': d_Jube_Dto_Query_CaseChecklist_CaseChecklistDto,
  'Jube.Dto.Query.CaseChecklist.CaseChecklistGroupDto': d_Jube_Dto_Query_CaseChecklist_CaseChecklistGroupDto,
  'Jube.Dto.Query.CaseChecklist.CaseChecklistHistoryEntryDto': d_Jube_Dto_Query_CaseChecklist_CaseChecklistHistoryEntryDto,
  'Jube.Dto.Query.CaseChecklist.CaseChecklistItemDto': d_Jube_Dto_Query_CaseChecklist_CaseChecklistItemDto,
  'Jube.Dto.Query.CaseChecklist.CaseChecklistOpenStepDto': d_Jube_Dto_Query_CaseChecklist_CaseChecklistOpenStepDto,
  'Jube.Dto.Query.CaseChecklist.CaseChecklistOverrideDto': d_Jube_Dto_Query_CaseChecklist_CaseChecklistOverrideDto,
  'Jube.Dto.Query.CaseChecklist.CaseChecklistOverrideRequestDto': d_Jube_Dto_Query_CaseChecklist_CaseChecklistOverrideRequestDto,
  'Jube.Dto.Query.CaseDiary.CaseDiaryClearDto': d_Jube_Dto_Query_CaseDiary_CaseDiaryClearDto,
  'Jube.Dto.Query.CaseDiary.CaseDiarySetDto': d_Jube_Dto_Query_CaseDiary_CaseDiarySetDto,
  'Jube.Dto.Query.CaseEventByCaseKeyValue.CaseEventByCaseKeyValueDto': d_Jube_Dto_Query_CaseEventByCaseKeyValue_CaseEventByCaseKeyValueDto,
  'Jube.Dto.Query.CaseHold.CaseHoldDecisionDto': d_Jube_Dto_Query_CaseHold_CaseHoldDecisionDto,
  'Jube.Dto.Query.CaseHold.CaseHoldDecisionResultDto': d_Jube_Dto_Query_CaseHold_CaseHoldDecisionResultDto,
  'Jube.Dto.Query.CaseHold.CaseHoldDto': d_Jube_Dto_Query_CaseHold_CaseHoldDto,
  'Jube.Dto.Query.CaseJournal.CaseJournalDto': d_Jube_Dto_Query_CaseJournal_CaseJournalDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalActivationCardDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationCardDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalActivationDriverDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationDriverDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalActivationPathDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationPathDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalActivationsDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationsDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalActivationsMetaDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalActivationsMetaDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAdaptationDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAdaptationModelDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationModelDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAdaptationResultDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAdaptationResultDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAnalyticsDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAnalyticsFieldDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsFieldDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAnalyticsMetaDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsMetaDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAnalyticsRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAnalyticsRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAroundDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAroundGroupDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundGroupDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalAroundRowDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalAroundRowDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalBoxSummary': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalBoxSummary,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalBurst': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalBurst,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalCalibrationBandDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCalibrationBandDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalCalibrationDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCalibrationDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalChartRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalChartRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalColumnDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalColumnDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalContributionDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalContributionDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalContributionItemDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalContributionItemDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalCorrelationPair': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCorrelationPair,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalCorrelationReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCorrelationReport,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalCounterpartyEntry': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCounterpartyEntry,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalCounterpartyProfile': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalCounterpartyProfile,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalDistributionBin': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDistributionBin,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalDistributionReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDistributionReport,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalDormancy': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDormancy,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalDriftReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDriftReport,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalDrillKeyDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDrillKeyDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalFieldDrift': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldDrift,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalFieldNorm': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldNorm,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalFieldSummary': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalFieldSummary,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalGapBin': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalGapBin,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalGapReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalGapReport,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalJourneyNodeDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalJourneyNodeDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalLensDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalLensDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalLocationDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalLocationDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalMetaDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalMetaDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalNewValue': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNewValue,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalNotableReason': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableReason,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalNotableReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableReport,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalNotableRow': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNotableRow,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalNoveltyField': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNoveltyField,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalNoveltyReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalNoveltyReport,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalPayloadDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPayloadDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalPeerComparison': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPeerComparison,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalPeersDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPeersDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalPinRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPinRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalPinsDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalPinsDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalProgressionPoint': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionPoint,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalProgressionReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionReport,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalProgressionSeries': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalProgressionSeries,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalReplayDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalReplayDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalReplayRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalReplayRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalReplaysDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalReplaysDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalSummary': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalSummary,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalSvirfdDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalSvirfdDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalSvirfdRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalSvirfdRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagJobDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagJobPreviewDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobPreviewDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagJobPreviewRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobPreviewRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagJobRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagJobRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagOptionsDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagOptionsDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagRestoreRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagRestoreRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTagSetDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTagSetDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTrackDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTrackDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTrackMetaDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTrackMetaDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTrackRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTrackRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTransactionActivationDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionActivationDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTransactionChartRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionChartRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTransactionDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTransactionKeyDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionKeyDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTransactionRequestDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionRequestDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTransactionValueDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTransactionValueDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTravelLegDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTravelLegDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalTravelSummaryDto': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalTravelSummaryDto,
  'Jube.Dto.Query.CaseKeyJournal.CaseKeyJournalVelocityReport': d_Jube_Dto_Query_CaseKeyJournal_CaseKeyJournalVelocityReport,
  'Jube.Dto.Query.CaseNoteByCaseKeyValue.CaseNoteByCaseKeyValueDto': d_Jube_Dto_Query_CaseNoteByCaseKeyValue_CaseNoteByCaseKeyValueDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchAttentionDto': d_Jube_Dto_Query_CaseSearch_CaseSearchAttentionDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchAttentionReasonDto': d_Jube_Dto_Query_CaseSearch_CaseSearchAttentionReasonDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchColumnDto': d_Jube_Dto_Query_CaseSearch_CaseSearchColumnDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchCountDto': d_Jube_Dto_Query_CaseSearch_CaseSearchCountDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchPageDto': d_Jube_Dto_Query_CaseSearch_CaseSearchPageDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchRequestDto': d_Jube_Dto_Query_CaseSearch_CaseSearchRequestDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchRiskMatrixCellDto': d_Jube_Dto_Query_CaseSearch_CaseSearchRiskMatrixCellDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchRiskMatrixChartRequestDto': d_Jube_Dto_Query_CaseSearch_CaseSearchRiskMatrixChartRequestDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchRiskMatrixDto': d_Jube_Dto_Query_CaseSearch_CaseSearchRiskMatrixDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchRiskSnapshotDto': d_Jube_Dto_Query_CaseSearch_CaseSearchRiskSnapshotDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchRowDto': d_Jube_Dto_Query_CaseSearch_CaseSearchRowDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchServiceLevelDto': d_Jube_Dto_Query_CaseSearch_CaseSearchServiceLevelDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchServiceLevelMeasureDto': d_Jube_Dto_Query_CaseSearch_CaseSearchServiceLevelMeasureDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchSkimDto': d_Jube_Dto_Query_CaseSearch_CaseSearchSkimDto,
  'Jube.Dto.Query.CaseSearch.CaseSearchWorkflowChoiceDto': d_Jube_Dto_Query_CaseSearch_CaseSearchWorkflowChoiceDto,
  'Jube.Dto.Query.CaseSimilarity.CaseSimilarityDto': d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityDto,
  'Jube.Dto.Query.CaseSimilarity.CaseSimilarityNeighbourDto': d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityNeighbourDto,
  'Jube.Dto.Query.CaseSimilarity.CaseSimilarityReasonDto': d_Jube_Dto_Query_CaseSimilarity_CaseSimilarityReasonDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryChecklistSummaryDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryChecklistSummaryDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryContributionDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryContributionDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryDeltaDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryDeltaDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryEventSummaryDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryEventSummaryDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryImpactComponentsDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryImpactComponentsDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryKeyHistoryDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryKeyHistoryDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryNarrativeSummaryDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryNarrativeSummaryDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryNoteSummaryDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryNoteSummaryDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryRiskHistoryItemDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryRiskHistoryItemDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryStayDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryStayDto,
  'Jube.Dto.Query.CaseSummary.CaseSummaryWaterfallRequestDto': d_Jube_Dto_Query_CaseSummary_CaseSummaryWaterfallRequestDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionAnalystWorkloadDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionAnalystWorkloadDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionBreakLockDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionBreakLockDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionLegalHoldDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionLegalHoldDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionLegalHoldStateDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionLegalHoldStateDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionReassignDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionReassignDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionStuckLockDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionStuckLockDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionStuckLocksRequestDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionStuckLocksRequestDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionTakeOverDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionTakeOverDto,
  'Jube.Dto.Query.CaseSupervision.CaseSupervisionTakeOverResultDto': d_Jube_Dto_Query_CaseSupervision_CaseSupervisionTakeOverResultDto,
  'Jube.Dto.Query.CaseSuppressionCandidates.CaseSuppressionCandidatesInForceDto': d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesInForceDto,
  'Jube.Dto.Query.CaseSuppressionCandidates.CaseSuppressionCandidatesKeyDto': d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesKeyDto,
  'Jube.Dto.Query.CaseSuppressionCandidates.CaseSuppressionCandidatesLaneCountDto': d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesLaneCountDto,
  'Jube.Dto.Query.CaseSuppressionCandidates.CaseSuppressionCandidatesReasonDraftDto': d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesReasonDraftDto,
  'Jube.Dto.Query.CaseSuppressionCandidates.CaseSuppressionCandidatesRequestDto': d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesRequestDto,
  'Jube.Dto.Query.CaseSuppressionCandidates.CaseSuppressionCandidatesTransactionDto': d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesTransactionDto,
  'Jube.Dto.Query.CaseSuppressionCandidates.CaseSuppressionCandidatesValueDto': d_Jube_Dto_Query_CaseSuppressionCandidates_CaseSuppressionCandidatesValueDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionDispatchDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionDispatchDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionDispatchesDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionDispatchesDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionFormEntriesRenderDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormEntriesRenderDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionFormEntryValueDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormEntryValueDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionFormEntryViewDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormEntryViewDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionFormFieldDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormFieldDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionFormRenderDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormRenderDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionFormRenderResultDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionFormRenderResultDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionSqlColumnDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionSqlColumnDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionSqlTestDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionSqlTestDto,
  'Jube.Dto.Query.CaseWorkflowDisplayExecution.CaseWorkflowDisplayExecutionSqlTestResultDto': d_Jube_Dto_Query_CaseWorkflowDisplayExecution_CaseWorkflowDisplayExecutionSqlTestResultDto,
  'Jube.Dto.Query.CaseWorkflowFormEntryByCaseKeyValue.CaseWorkflowFormEntryByCaseKeyValueDto': d_Jube_Dto_Query_CaseWorkflowFormEntryByCaseKeyValue_CaseWorkflowFormEntryByCaseKeyValueDto,
  'Jube.Dto.Query.CaseWorkflowMacroExecution.CaseWorkflowMacroExecutionDto': d_Jube_Dto_Query_CaseWorkflowMacroExecution_CaseWorkflowMacroExecutionDto,
  'Jube.Dto.Query.CaseWorkflowRiskSummary.CaseWorkflowRiskSummaryDto': d_Jube_Dto_Query_CaseWorkflowRiskSummary_CaseWorkflowRiskSummaryDto,
  'Jube.Dto.Query.CaseWorkflowRiskSummary.CaseWorkflowRiskSummarySettingDto': d_Jube_Dto_Query_CaseWorkflowRiskSummary_CaseWorkflowRiskSummarySettingDto,
  'Jube.Dto.Query.Completions.CompletionsDto': d_Jube_Dto_Query_Completions_CompletionsDto,
  'Jube.Dto.Query.EntityAnalysisModelActivationRuleOverrideQuery.EntityAnalysisModelActivationRuleOverrideQueryDto': d_Jube_Dto_Query_EntityAnalysisModelActivationRuleOverrideQuery_EntityAnalysisModelActivationRuleOverrideQueryDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestExplainRequestDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestExplainRequestDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestExplanationDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestExplanationDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestFieldsDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestFieldsDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestInstanceDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestInstanceDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestRequestDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestRequestDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestResultDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestResultDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestSampleDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSampleDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestSubmitRequestDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSubmitRequestDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestSubmitResultDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestSubmitResultDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestTagCountDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTagCountDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestTuneRequestDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTuneRequestDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestTuneResultDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTuneResultDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestTuneVariantDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestTuneVariantDto,
  'Jube.Dto.Query.EntityAnalysisModelBacktest.EntityAnalysisModelBacktestValueDto': d_Jube_Dto_Query_EntityAnalysisModelBacktest_EntityAnalysisModelBacktestValueDto,
  'Jube.Dto.Query.EntityAnalysisModelDependency.EntityAnalysisModelDependencyDto': d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyDto,
  'Jube.Dto.Query.EntityAnalysisModelDependency.EntityAnalysisModelDependencyEntityDto': d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyEntityDto,
  'Jube.Dto.Query.EntityAnalysisModelDependency.EntityAnalysisModelDependencyImpactDto': d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyImpactDto,
  'Jube.Dto.Query.EntityAnalysisModelDependency.EntityAnalysisModelDependencyIssuesDto': d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyIssuesDto,
  'Jube.Dto.Query.EntityAnalysisModelDependency.EntityAnalysisModelDependencyListDto': d_Jube_Dto_Query_EntityAnalysisModelDependency_EntityAnalysisModelDependencyListDto,
  'Jube.Dto.Query.EntityAnalysisModelHistorySimulation.EntityAnalysisModelHistorySimulationAbstractionResultDto': d_Jube_Dto_Query_EntityAnalysisModelHistorySimulation_EntityAnalysisModelHistorySimulationAbstractionResultDto,
  'Jube.Dto.Query.EntityAnalysisModelHistorySimulation.EntityAnalysisModelHistorySimulationTtlCounterValueResultDto': d_Jube_Dto_Query_EntityAnalysisModelHistorySimulation_EntityAnalysisModelHistorySimulationTtlCounterValueResultDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityCheckDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityCheckDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityEngineInstanceStateDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineInstanceStateDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityEngineLoadedCountDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineLoadedCountDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityEngineLoadedEntityDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineLoadedEntityDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityEngineNodeDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineNodeDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityEngineStateDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityEngineStateDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityGraphDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityGraphEdgeDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphEdgeDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityGraphNodeDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityGraphNodeDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityModelDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityModelDto,
  'Jube.Dto.Query.EntityAnalysisModelIntegrity.EntityAnalysisModelIntegrityReportDto': d_Jube_Dto_Query_EntityAnalysisModelIntegrity_EntityAnalysisModelIntegrityReportDto,
  'Jube.Dto.Query.EntityAnalysisModelInvocationContext.EntityAnalysisModelInvocationContextDto': d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextDto,
  'Jube.Dto.Query.EntityAnalysisModelInvocationContext.EntityAnalysisModelInvocationContextFromArchiveDto': d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextFromArchiveDto,
  'Jube.Dto.Query.EntityAnalysisModelInvocationContext.EntityAnalysisModelInvocationContextFromRequestJsonDto': d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextFromRequestJsonDto,
  'Jube.Dto.Query.EntityAnalysisModelInvocationContext.EntityAnalysisModelInvocationContextOverlayDto': d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextOverlayDto,
  'Jube.Dto.Query.EntityAnalysisModelInvocationContext.EntityAnalysisModelInvocationContextStageDto': d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextStageDto,
  'Jube.Dto.Query.EntityAnalysisModelInvocationContext.EntityAnalysisModelInvocationContextValueDto': d_Jube_Dto_Query_EntityAnalysisModelInvocationContext_EntityAnalysisModelInvocationContextValueDto,
  'Jube.Dto.Query.EntityAnalysisModelInvokeExample.EntityAnalysisModelInvokeExampleDto': d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleDto,
  'Jube.Dto.Query.EntityAnalysisModelInvokeExample.EntityAnalysisModelInvokeExampleRelayHeaderDto': d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleRelayHeaderDto,
  'Jube.Dto.Query.EntityAnalysisModelInvokeExample.EntityAnalysisModelInvokeExampleRelayRequestDto': d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleRelayRequestDto,
  'Jube.Dto.Query.EntityAnalysisModelInvokeExample.EntityAnalysisModelInvokeExampleRelayResponseDto': d_Jube_Dto_Query_EntityAnalysisModelInvokeExample_EntityAnalysisModelInvokeExampleRelayResponseDto,
  'Jube.Dto.Query.EntityAnalysisModelNumericRequestXPathNames.EntityAnalysisModelNumericRequestXPathNamesDto': d_Jube_Dto_Query_EntityAnalysisModelNumericRequestXPathNames_EntityAnalysisModelNumericRequestXPathNamesDto,
  'Jube.Dto.Query.EntityAnalysisModelOverrideQuery.EntityAnalysisModelOverrideQueryDto': d_Jube_Dto_Query_EntityAnalysisModelOverrideQuery_EntityAnalysisModelOverrideQueryDto,
  'Jube.Dto.Query.EntityAnalysisModelOverrideQuery.EntityAnalysisModelOverrideQueryKeyDto': d_Jube_Dto_Query_EntityAnalysisModelOverrideQuery_EntityAnalysisModelOverrideQueryKeyDto,
  'Jube.Dto.Query.EntityAnalysisModelOverrideQuery.EntityAnalysisModelOverrideQueryValueDto': d_Jube_Dto_Query_EntityAnalysisModelOverrideQuery_EntityAnalysisModelOverrideQueryValueDto,
  'Jube.Dto.Query.EntityAnalysisModelSample.EntityAnalysisModelSampleOptionsDto': d_Jube_Dto_Query_EntityAnalysisModelSample_EntityAnalysisModelSampleOptionsDto,
  'Jube.Dto.Query.EntityAnalysisModelSynchronisationNodeStatusEntries.EntityAnalysisModelSynchronisationNodeStatusEntriesDto': d_Jube_Dto_Query_EntityAnalysisModelSynchronisationNodeStatusEntries_EntityAnalysisModelSynchronisationNodeStatusEntriesDto,
  'Jube.Dto.Query.EntityAnalysisModelTimeWindow.EntityAnalysisModelTimeWindowDto': d_Jube_Dto_Query_EntityAnalysisModelTimeWindow_EntityAnalysisModelTimeWindowDto,
  'Jube.Dto.Query.EntityAnalysisModelTimeWindow.EntityAnalysisModelTimeWindowIntervalDto': d_Jube_Dto_Query_EntityAnalysisModelTimeWindow_EntityAnalysisModelTimeWindowIntervalDto,
  'Jube.Dto.Query.EntityAnalysisModelTimeWindow.EntityAnalysisModelTimeWindowKindDto': d_Jube_Dto_Query_EntityAnalysisModelTimeWindow_EntityAnalysisModelTimeWindowKindDto,
  'Jube.Dto.Query.EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataType.EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeDto': d_Jube_Dto_Query_EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataType_EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeDto,
  'Jube.Dto.Query.ExhaustiveNarrative.ExhaustiveNarrativeDto': d_Jube_Dto_Query_ExhaustiveNarrative_ExhaustiveNarrativeDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceConfusion.ExhaustiveSearchInstancePromotedTrialInstanceConfusionDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceConfusion_ExhaustiveSearchInstancePromotedTrialInstanceConfusionDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogram.ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogram_ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceLearningCurve.ExhaustiveSearchInstancePromotedTrialInstanceLearningCurveDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceLearningCurve_ExhaustiveSearchInstancePromotedTrialInstanceLearningCurveDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstancePredictedActual.ExhaustiveSearchInstancePromotedTrialInstancePredictedActualDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstancePredictedActual_ExhaustiveSearchInstancePromotedTrialInstancePredictedActualDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceQuery.ExhaustiveSearchInstancePromotedTrialInstanceQueryDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceQuery_ExhaustiveSearchInstancePromotedTrialInstanceQueryDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceRoc.ExhaustiveSearchInstancePromotedTrialInstanceRocDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceRoc_ExhaustiveSearchInstancePromotedTrialInstanceRocDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription.ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription.ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionHistogramValueDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescription_ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionHistogramValueDto,
  'Jube.Dto.Query.ExhaustiveSearchInstancePromotionHistory.ExhaustiveSearchInstancePromotionHistoryDto': d_Jube_Dto_Query_ExhaustiveSearchInstancePromotionHistory_ExhaustiveSearchInstancePromotionHistoryDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceTrialInstanceListQuery.ExhaustiveSearchInstanceTrialInstanceListQueryDetailDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceListQuery_ExhaustiveSearchInstanceTrialInstanceListQueryDetailDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceTrialInstanceListQuery.ExhaustiveSearchInstanceTrialInstanceListQueryDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceListQuery_ExhaustiveSearchInstanceTrialInstanceListQueryDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceTrialInstanceVariable.ExhaustiveSearchInstanceTrialInstanceVariableDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceVariable_ExhaustiveSearchInstanceTrialInstanceVariableDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceTrialInstanceVariableVariance.ExhaustiveSearchInstanceTrialInstanceVariableVarianceDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceTrialInstanceVariableVariance_ExhaustiveSearchInstanceTrialInstanceVariableVarianceDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceVariable.ExhaustiveSearchInstanceVariableDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceVariableDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceVariable.ExhaustiveSearchInstanceVariableHistogramValueDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceVariableHistogramValueDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceVariable.ExhaustiveSearchInstanceVariableReallocateDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceVariable_ExhaustiveSearchInstanceVariableReallocateDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceVariableStatistics.ExhaustiveSearchInstanceVariableStatisticsBinDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsBinDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceVariableStatistics.ExhaustiveSearchInstanceVariableStatisticsDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsDto,
  'Jube.Dto.Query.ExhaustiveSearchInstanceVariableStatistics.ExhaustiveSearchInstanceVariableStatisticsSummaryDto': d_Jube_Dto_Query_ExhaustiveSearchInstanceVariableStatistics_ExhaustiveSearchInstanceVariableStatisticsSummaryDto,
  'Jube.Dto.Query.FormModel.FormModelApprovalDto': d_Jube_Dto_Query_FormModel_FormModelApprovalDto,
  'Jube.Dto.Query.FormModel.FormModelChildDto': d_Jube_Dto_Query_FormModel_FormModelChildDto,
  'Jube.Dto.Query.FormModel.FormModelConditionDto': d_Jube_Dto_Query_FormModel_FormModelConditionDto,
  'Jube.Dto.Query.FormModel.FormModelDto': d_Jube_Dto_Query_FormModel_FormModelDto,
  'Jube.Dto.Query.FormModel.FormModelEditorDto': d_Jube_Dto_Query_FormModel_FormModelEditorDto,
  'Jube.Dto.Query.FormModel.FormModelFieldDto': d_Jube_Dto_Query_FormModel_FormModelFieldDto,
  'Jube.Dto.Query.FormModel.FormModelGroupDto': d_Jube_Dto_Query_FormModel_FormModelGroupDto,
  'Jube.Dto.Query.FormModel.FormModelKeysDto': d_Jube_Dto_Query_FormModel_FormModelKeysDto,
  'Jube.Dto.Query.FormModel.FormModelListColumnDto': d_Jube_Dto_Query_FormModel_FormModelListColumnDto,
  'Jube.Dto.Query.FormModel.FormModelLookupDto': d_Jube_Dto_Query_FormModel_FormModelLookupDto,
  'Jube.Dto.Query.FormModel.FormModelOptionDto': d_Jube_Dto_Query_FormModel_FormModelOptionDto,
  'Jube.Dto.Query.FormModel.FormModelParameterDto': d_Jube_Dto_Query_FormModel_FormModelParameterDto,
  'Jube.Dto.Query.FormModel.FormModelParameterSetDto': d_Jube_Dto_Query_FormModel_FormModelParameterSetDto,
  'Jube.Dto.Query.FormModel.FormModelRolesDto': d_Jube_Dto_Query_FormModel_FormModelRolesDto,
  'Jube.Dto.Query.FormModel.FormModelValueFieldDto': d_Jube_Dto_Query_FormModel_FormModelValueFieldDto,
  'Jube.Dto.Query.FormModel.FormModelValuesDto': d_Jube_Dto_Query_FormModel_FormModelValuesDto,
  'Jube.Dto.Query.Graph.GraphAnchorDto': d_Jube_Dto_Query_Graph_GraphAnchorDto,
  'Jube.Dto.Query.Graph.GraphCaptureRequestDto': d_Jube_Dto_Query_Graph_GraphCaptureRequestDto,
  'Jube.Dto.Query.Graph.GraphCaptureResultDto': d_Jube_Dto_Query_Graph_GraphCaptureResultDto,
  'Jube.Dto.Query.Graph.GraphComboDto': d_Jube_Dto_Query_Graph_GraphComboDto,
  'Jube.Dto.Query.Graph.GraphCommunityDto': d_Jube_Dto_Query_Graph_GraphCommunityDto,
  'Jube.Dto.Query.Graph.GraphCommunityListRequestDto': d_Jube_Dto_Query_Graph_GraphCommunityListRequestDto,
  'Jube.Dto.Query.Graph.GraphEdgeDefinitionDto': d_Jube_Dto_Query_Graph_GraphEdgeDefinitionDto,
  'Jube.Dto.Query.Graph.GraphEdgeDto': d_Jube_Dto_Query_Graph_GraphEdgeDto,
  'Jube.Dto.Query.Graph.GraphEdgeTransactionDto': d_Jube_Dto_Query_Graph_GraphEdgeTransactionDto,
  'Jube.Dto.Query.Graph.GraphEdgeTransactionsDto': d_Jube_Dto_Query_Graph_GraphEdgeTransactionsDto,
  'Jube.Dto.Query.Graph.GraphEdgeTransactionsRequestDto': d_Jube_Dto_Query_Graph_GraphEdgeTransactionsRequestDto,
  'Jube.Dto.Query.Graph.GraphEntityMatchDecideDto': d_Jube_Dto_Query_Graph_GraphEntityMatchDecideDto,
  'Jube.Dto.Query.Graph.GraphEntityMatchDto': d_Jube_Dto_Query_Graph_GraphEntityMatchDto,
  'Jube.Dto.Query.Graph.GraphEntityMatchListRequestDto': d_Jube_Dto_Query_Graph_GraphEntityMatchListRequestDto,
  'Jube.Dto.Query.Graph.GraphExplodeDto': d_Jube_Dto_Query_Graph_GraphExplodeDto,
  'Jube.Dto.Query.Graph.GraphExplodeLaneDto': d_Jube_Dto_Query_Graph_GraphExplodeLaneDto,
  'Jube.Dto.Query.Graph.GraphExplodeRequestDto': d_Jube_Dto_Query_Graph_GraphExplodeRequestDto,
  'Jube.Dto.Query.Graph.GraphExplorationDto': d_Jube_Dto_Query_Graph_GraphExplorationDto,
  'Jube.Dto.Query.Graph.GraphFlowDto': d_Jube_Dto_Query_Graph_GraphFlowDto,
  'Jube.Dto.Query.Graph.GraphFlowRequestDto': d_Jube_Dto_Query_Graph_GraphFlowRequestDto,
  'Jube.Dto.Query.Graph.GraphFlowTrancheDto': d_Jube_Dto_Query_Graph_GraphFlowTrancheDto,
  'Jube.Dto.Query.Graph.GraphHubOverrideRequestDto': d_Jube_Dto_Query_Graph_GraphHubOverrideRequestDto,
  'Jube.Dto.Query.Graph.GraphNeighbourhoodDto': d_Jube_Dto_Query_Graph_GraphNeighbourhoodDto,
  'Jube.Dto.Query.Graph.GraphNeighbourhoodRequestDto': d_Jube_Dto_Query_Graph_GraphNeighbourhoodRequestDto,
  'Jube.Dto.Query.Graph.GraphNodeCasesDto': d_Jube_Dto_Query_Graph_GraphNodeCasesDto,
  'Jube.Dto.Query.Graph.GraphNodeDefinitionCountDto': d_Jube_Dto_Query_Graph_GraphNodeDefinitionCountDto,
  'Jube.Dto.Query.Graph.GraphNodeDto': d_Jube_Dto_Query_Graph_GraphNodeDto,
  'Jube.Dto.Query.Graph.GraphNodeFactsDto': d_Jube_Dto_Query_Graph_GraphNodeFactsDto,
  'Jube.Dto.Query.Graph.GraphNodeRequestDto': d_Jube_Dto_Query_Graph_GraphNodeRequestDto,
  'Jube.Dto.Query.Graph.GraphNodeTagDto': d_Jube_Dto_Query_Graph_GraphNodeTagDto,
  'Jube.Dto.Query.Graph.GraphPathDto': d_Jube_Dto_Query_Graph_GraphPathDto,
  'Jube.Dto.Query.Graph.GraphPathsDto': d_Jube_Dto_Query_Graph_GraphPathsDto,
  'Jube.Dto.Query.Graph.GraphPathsRequestDto': d_Jube_Dto_Query_Graph_GraphPathsRequestDto,
  'Jube.Dto.Query.Graph.GraphPatternDecideRequestDto': d_Jube_Dto_Query_Graph_GraphPatternDecideRequestDto,
  'Jube.Dto.Query.Graph.GraphPatternDto': d_Jube_Dto_Query_Graph_GraphPatternDto,
  'Jube.Dto.Query.Graph.GraphPatternListRequestDto': d_Jube_Dto_Query_Graph_GraphPatternListRequestDto,
  'Jube.Dto.Query.Graph.GraphPatternMemberDto': d_Jube_Dto_Query_Graph_GraphPatternMemberDto,
  'Jube.Dto.Query.Graph.GraphRenderRequestDto': d_Jube_Dto_Query_Graph_GraphRenderRequestDto,
  'Jube.Dto.Query.Graph.GraphRenderResultDto': d_Jube_Dto_Query_Graph_GraphRenderResultDto,
  'Jube.Dto.Query.Graph.GraphTimeStripRequestDto': d_Jube_Dto_Query_Graph_GraphTimeStripRequestDto,
  'Jube.Dto.Query.GridModel.GridModelColumnDto': d_Jube_Dto_Query_GridModel_GridModelColumnDto,
  'Jube.Dto.Query.GridModel.GridModelDto': d_Jube_Dto_Query_GridModel_GridModelDto,
  'Jube.Dto.Query.GridModel.GridModelFilterDto': d_Jube_Dto_Query_GridModel_GridModelFilterDto,
  'Jube.Dto.Query.Health.HealthCheckDto': d_Jube_Dto_Query_Health_HealthCheckDto,
  'Jube.Dto.Query.Health.HealthDto': d_Jube_Dto_Query_Health_HealthDto,
  'Jube.Dto.Query.Health.HealthRequestDto': d_Jube_Dto_Query_Health_HealthRequestDto,
  'Jube.Dto.Query.Icons.IconsDto': d_Jube_Dto_Query_Icons_IconsDto,
  'Jube.Dto.Query.InboundQueue.InboundQueueDeadDto': d_Jube_Dto_Query_InboundQueue_InboundQueueDeadDto,
  'Jube.Dto.Query.InboundQueue.InboundQueueDepthDto': d_Jube_Dto_Query_InboundQueue_InboundQueueDepthDto,
  'Jube.Dto.Query.ModelGovernance.ModelGovernanceDriftObservationDto': d_Jube_Dto_Query_ModelGovernance_ModelGovernanceDriftObservationDto,
  'Jube.Dto.Query.ModelGovernance.ModelGovernanceHistoryDto': d_Jube_Dto_Query_ModelGovernance_ModelGovernanceHistoryDto,
  'Jube.Dto.Query.ModelGovernance.ModelGovernanceInventoryRowDto': d_Jube_Dto_Query_ModelGovernance_ModelGovernanceInventoryRowDto,
  'Jube.Dto.Query.ModelGovernance.ModelGovernanceRecordDto': d_Jube_Dto_Query_ModelGovernance_ModelGovernanceRecordDto,
  'Jube.Dto.Query.ModelGovernance.ModelGovernanceSignalAnalysisDto': d_Jube_Dto_Query_ModelGovernance_ModelGovernanceSignalAnalysisDto,
  'Jube.Dto.Query.ModelGovernance.ModelGovernanceSignalChartRequestDto': d_Jube_Dto_Query_ModelGovernance_ModelGovernanceSignalChartRequestDto,
  'Jube.Dto.Query.ModelGovernance.ModelGovernanceSignalRowDto': d_Jube_Dto_Query_ModelGovernance_ModelGovernanceSignalRowDto,
  'Jube.Dto.Query.Parser.ParserParseRuleErrorSpanDto': d_Jube_Dto_Query_Parser_ParserParseRuleErrorSpanDto,
  'Jube.Dto.Query.Parser.ParserParseRuleRequestDto': d_Jube_Dto_Query_Parser_ParserParseRuleRequestDto,
  'Jube.Dto.Query.Parser.ParserParseRuleResultDto': d_Jube_Dto_Query_Parser_ParserParseRuleResultDto,
  'Jube.Dto.Query.PaymentHold.PaymentHoldDto': d_Jube_Dto_Query_PaymentHold_PaymentHoldDto,
  'Jube.Dto.Query.PaymentHold.PaymentHoldPageDto': d_Jube_Dto_Query_PaymentHold_PaymentHoldPageDto,
  'Jube.Dto.Query.PaymentHold.PaymentHoldRangeDto': d_Jube_Dto_Query_PaymentHold_PaymentHoldRangeDto,
  'Jube.Dto.Query.PaymentHold.PaymentHoldRequestActionDto': d_Jube_Dto_Query_PaymentHold_PaymentHoldRequestActionDto,
  'Jube.Dto.Query.PaymentHold.PaymentHoldRequestCreateDto': d_Jube_Dto_Query_PaymentHold_PaymentHoldRequestCreateDto,
  'Jube.Dto.Query.PaymentHold.PaymentHoldRequestDto': d_Jube_Dto_Query_PaymentHold_PaymentHoldRequestDto,
  'Jube.Dto.Query.PaymentHold.PaymentHoldResultDto': d_Jube_Dto_Query_PaymentHold_PaymentHoldResultDto,
  'Jube.Dto.Query.QueryBuilder.QueryBuilderOperatorArgumentDto': d_Jube_Dto_Query_QueryBuilder_QueryBuilderOperatorArgumentDto,
  'Jube.Dto.Query.QueryBuilder.QueryBuilderOperatorDto': d_Jube_Dto_Query_QueryBuilder_QueryBuilderOperatorDto,
  'Jube.Dto.Query.RuleVocabulary.RuleVocabularyWordDto': d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordDto,
  'Jube.Dto.Query.RuleVocabulary.RuleVocabularyWordOverloadDto': d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordOverloadDto,
  'Jube.Dto.Query.RuleVocabulary.RuleVocabularyWordPageDto': d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordPageDto,
  'Jube.Dto.Query.RuleVocabulary.RuleVocabularyWordParameterDto': d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordParameterDto,
  'Jube.Dto.Query.RuleVocabulary.RuleVocabularyWordSummaryDto': d_Jube_Dto_Query_RuleVocabulary_RuleVocabularyWordSummaryDto,
  'Jube.Dto.Query.Svirfd.SvirfdDriftItemDto': d_Jube_Dto_Query_Svirfd_SvirfdDriftItemDto,
  'Jube.Dto.Query.Svirfd.SvirfdLookupDto': d_Jube_Dto_Query_Svirfd_SvirfdLookupDto,
  'Jube.Dto.Query.Svirfd.SvirfdNarrativeGroupDto': d_Jube_Dto_Query_Svirfd_SvirfdNarrativeGroupDto,
  'Jube.Dto.Query.Svirfd.SvirfdStatusDto': d_Jube_Dto_Query_Svirfd_SvirfdStatusDto,
  'Jube.Dto.Query.TreeChildren.TreeChildrenCasesWorkflowDto': d_Jube_Dto_Query_TreeChildren_TreeChildrenCasesWorkflowDto,
  'Jube.Dto.Query.TreeChildren.TreeChildrenEntityAnalysisModelDto': d_Jube_Dto_Query_TreeChildren_TreeChildrenEntityAnalysisModelDto,
  'Jube.Dto.Query.TreeChildren.TreeChildrenRoleRegistryDto': d_Jube_Dto_Query_TreeChildren_TreeChildrenRoleRegistryDto,
  'Jube.Dto.Query.TreeChildren.TreeChildrenVisualisationRegistryDto': d_Jube_Dto_Query_TreeChildren_TreeChildrenVisualisationRegistryDto,
  'Jube.Dto.Query.VisualisationDashboard.VisualisationDashboardDto': d_Jube_Dto_Query_VisualisationDashboard_VisualisationDashboardDto,
  'Jube.Dto.Query.VisualisationRegistrySummary.VisualisationRegistrySummaryDto': d_Jube_Dto_Query_VisualisationRegistrySummary_VisualisationRegistrySummaryDto,
  'Jube.Dto.Query.WireSchema.WireSchemaDto': d_Jube_Dto_Query_WireSchema_WireSchemaDto,
  'Jube.Dto.Query.WireSchema.WireSchemaFieldDto': d_Jube_Dto_Query_WireSchema_WireSchemaFieldDto,
  'Jube.Dto.Query.WireSchema.WireSchemaRouteDto': d_Jube_Dto_Query_WireSchema_WireSchemaRouteDto,
  'Jube.Dto.Query.WireSchema.WireSchemaTypeDto': d_Jube_Dto_Query_WireSchema_WireSchemaTypeDto,
  'Jube.Dto.Repository.ActivationWatcher.ActivationWatcherDto': d_Jube_Dto_Repository_ActivationWatcher_ActivationWatcherDto,
  'Jube.Dto.Repository.Archive.ArchiveTagDto': d_Jube_Dto_Repository_Archive_ArchiveTagDto,
  'Jube.Dto.Repository.ArchiveKeyReindex.ArchiveKeyReindexDto': d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexDto,
  'Jube.Dto.Repository.ArchiveKeyReindex.ArchiveKeyReindexFieldRequestDto': d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexFieldRequestDto,
  'Jube.Dto.Repository.ArchiveKeyReindex.ArchiveKeyReindexFieldStatusDto': d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexFieldStatusDto,
  'Jube.Dto.Repository.ArchiveKeyReindex.ArchiveKeyReindexModelSummaryDto': d_Jube_Dto_Repository_ArchiveKeyReindex_ArchiveKeyReindexModelSummaryDto,
  'Jube.Dto.Repository.ArchiveKeyStatistics.ArchiveKeyStatisticsDto': d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsDto,
  'Jube.Dto.Repository.ArchiveKeyStatistics.ArchiveKeyStatisticsFieldCountersDto': d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsFieldCountersDto,
  'Jube.Dto.Repository.ArchiveKeyStatistics.ArchiveKeyStatisticsFindingDto': d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsFindingDto,
  'Jube.Dto.Repository.ArchiveKeyStatistics.ArchiveKeyStatisticsIndexStatisticsDto': d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsIndexStatisticsDto,
  'Jube.Dto.Repository.ArchiveKeyStatistics.ArchiveKeyStatisticsKeyEstimateDto': d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsKeyEstimateDto,
  'Jube.Dto.Repository.ArchiveKeyStatistics.ArchiveKeyStatisticsTableStatisticsDto': d_Jube_Dto_Repository_ArchiveKeyStatistics_ArchiveKeyStatisticsTableStatisticsDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceAskResultDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceAskResultDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceCompareRequestDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceCompareRequestDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceComparisonDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceComparisonDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceComparisonRowDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceComparisonRowDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceErrorCountDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceErrorCountDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceLoadResultDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceLoadResultDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceProbeOutcomeDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceProbeOutcomeDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceProbeResultDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceProbeResultDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceRecommendationCellDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRecommendationCellDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceRequestDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRequestDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceRoleVerdictDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceRoleVerdictDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceSummaryDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceSummaryDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceSummaryRowDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceSummaryRowDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceViabilityComponentDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceViabilityComponentDto,
  'Jube.Dto.Repository.AskJoobyBenchmarkInstance.AskJoobyBenchmarkInstanceViabilityDto': d_Jube_Dto_Repository_AskJoobyBenchmarkInstance_AskJoobyBenchmarkInstanceViabilityDto,
  'Jube.Dto.Repository.AskJoobyModelProfile.AskJoobyModelProfileDto': d_Jube_Dto_Repository_AskJoobyModelProfile_AskJoobyModelProfileDto,
  'Jube.Dto.Repository.AskJoobyModelProfile.AskJoobyModelProfileKeyDto': d_Jube_Dto_Repository_AskJoobyModelProfile_AskJoobyModelProfileKeyDto,
  'Jube.Dto.Repository.AskJoobyPromptAddition.AskJoobyPromptAdditionChangeDto': d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionChangeDto,
  'Jube.Dto.Repository.AskJoobyPromptAddition.AskJoobyPromptAdditionListDto': d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionListDto,
  'Jube.Dto.Repository.AskJoobyPromptAddition.AskJoobyPromptAdditionRemoveDto': d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionRemoveDto,
  'Jube.Dto.Repository.AskJoobyPromptAddition.AskJoobyPromptAdditionRevertDto': d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionRevertDto,
  'Jube.Dto.Repository.AskJoobyPromptAddition.AskJoobyPromptAdditionVersionDto': d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionVersionDto,
  'Jube.Dto.Repository.AskJoobyPromptAddition.AskJoobyPromptAdditionViewDto': d_Jube_Dto_Repository_AskJoobyPromptAddition_AskJoobyPromptAdditionViewDto,
  'Jube.Dto.Repository.AskJoobySetting.AskJoobySettingChangeDto': d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingChangeDto,
  'Jube.Dto.Repository.AskJoobySetting.AskJoobySettingListDto': d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingListDto,
  'Jube.Dto.Repository.AskJoobySetting.AskJoobySettingRevertDto': d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingRevertDto,
  'Jube.Dto.Repository.AskJoobySetting.AskJoobySettingVersionDto': d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingVersionDto,
  'Jube.Dto.Repository.AskJoobySetting.AskJoobySettingViewDto': d_Jube_Dto_Repository_AskJoobySetting_AskJoobySettingViewDto,
  'Jube.Dto.Repository.Case.CaseDto': d_Jube_Dto_Repository_Case_CaseDto,
  'Jube.Dto.Repository.Case.CreateCaseDto': d_Jube_Dto_Repository_Case_CreateCaseDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayComparisonDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayComparisonDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayDifferenceDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDifferenceDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayDispositionRequestDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDispositionRequestDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayNoteRequestDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayNoteRequestDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayRecommendationDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayRecommendationDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayRequestDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayRequestDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayResultDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayResultDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayResultNoteDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayResultNoteDto,
  'Jube.Dto.Repository.CaseAgentReplay.CaseAgentReplayResultsDto': d_Jube_Dto_Repository_CaseAgentReplay_CaseAgentReplayResultsDto,
  'Jube.Dto.Repository.CaseAgentRun.CaseAgentRunDecisionDto': d_Jube_Dto_Repository_CaseAgentRun_CaseAgentRunDecisionDto,
  'Jube.Dto.Repository.CaseAgentRun.CaseAgentRunDto': d_Jube_Dto_Repository_CaseAgentRun_CaseAgentRunDto,
  'Jube.Dto.Repository.CaseAnalystAssessment.CaseAnalystAssessmentDto': d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentDto,
  'Jube.Dto.Repository.CaseAnalystAssessment.CaseAnalystAssessmentStateDto': d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentStateDto,
  'Jube.Dto.Repository.CaseAnalystAssessment.CaseAnalystAssessmentWithdrawDto': d_Jube_Dto_Repository_CaseAnalystAssessment_CaseAnalystAssessmentWithdrawDto,
  'Jube.Dto.Repository.CaseDecisionRequest.CaseDecisionRequestCreateDto': d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestCreateDto,
  'Jube.Dto.Repository.CaseDecisionRequest.CaseDecisionRequestDetailDto': d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestDetailDto,
  'Jube.Dto.Repository.CaseDecisionRequest.CaseDecisionRequestDto': d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestDto,
  'Jube.Dto.Repository.CaseDecisionRequest.CaseDecisionRequestReviewerDto': d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestReviewerDto,
  'Jube.Dto.Repository.CaseDecisionRequest.CaseDecisionRequestSearchDto': d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestSearchDto,
  'Jube.Dto.Repository.CaseDecisionRequest.CaseDecisionRequestWaitingDto': d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestWaitingDto,
  'Jube.Dto.Repository.CaseDecisionRequest.CaseDecisionRequestWithdrawDto': d_Jube_Dto_Repository_CaseDecisionRequest_CaseDecisionRequestWithdrawDto,
  'Jube.Dto.Repository.CaseFile.CaseFileDto': d_Jube_Dto_Repository_CaseFile_CaseFileDto,
  'Jube.Dto.Repository.CaseFile.CaseFileUploadRequestDto': d_Jube_Dto_Repository_CaseFile_CaseFileUploadRequestDto,
  'Jube.Dto.Repository.CaseLink.CaseLinkDto': d_Jube_Dto_Repository_CaseLink_CaseLinkDto,
  'Jube.Dto.Repository.CaseLink.CaseLinkRequestDto': d_Jube_Dto_Repository_CaseLink_CaseLinkRequestDto,
  'Jube.Dto.Repository.CaseNote.CaseNoteDto': d_Jube_Dto_Repository_CaseNote_CaseNoteDto,
  'Jube.Dto.Repository.CaseNote.CaseNoteFindingRequestDto': d_Jube_Dto_Repository_CaseNote_CaseNoteFindingRequestDto,
  'Jube.Dto.Repository.CaseNote.CaseNoteNarrativeFixRequestDto': d_Jube_Dto_Repository_CaseNote_CaseNoteNarrativeFixRequestDto,
  'Jube.Dto.Repository.CaseNote.CaseNoteNarrativeRefreshRequestDto': d_Jube_Dto_Repository_CaseNote_CaseNoteNarrativeRefreshRequestDto,
  'Jube.Dto.Repository.CaseNote.CaseNoteNarrativeRefreshStateDto': d_Jube_Dto_Repository_CaseNote_CaseNoteNarrativeRefreshStateDto,
  'Jube.Dto.Repository.CaseQaReview.CaseQaReviewDto': d_Jube_Dto_Repository_CaseQaReview_CaseQaReviewDto,
  'Jube.Dto.Repository.CaseQaReview.CaseQaReviewStateDto': d_Jube_Dto_Repository_CaseQaReview_CaseQaReviewStateDto,
  'Jube.Dto.Repository.CaseReport.CaseReportApprovalDto': d_Jube_Dto_Repository_CaseReport_CaseReportApprovalDto,
  'Jube.Dto.Repository.CaseReport.CaseReportDecisionDto': d_Jube_Dto_Repository_CaseReport_CaseReportDecisionDto,
  'Jube.Dto.Repository.CaseReport.CaseReportDto': d_Jube_Dto_Repository_CaseReport_CaseReportDto,
  'Jube.Dto.Repository.CaseReport.CaseReportFeedbackDto': d_Jube_Dto_Repository_CaseReport_CaseReportFeedbackDto,
  'Jube.Dto.Repository.CaseReport.CaseReportFeedbackRequestDto': d_Jube_Dto_Repository_CaseReport_CaseReportFeedbackRequestDto,
  'Jube.Dto.Repository.CaseReport.CaseReportIssueDto': d_Jube_Dto_Repository_CaseReport_CaseReportIssueDto,
  'Jube.Dto.Repository.CaseReport.CaseReportProfileDto': d_Jube_Dto_Repository_CaseReport_CaseReportProfileDto,
  'Jube.Dto.Repository.CaseReport.CaseReportProfileResultDto': d_Jube_Dto_Repository_CaseReport_CaseReportProfileResultDto,
  'Jube.Dto.Repository.CaseReport.CaseReportProfileSummaryDto': d_Jube_Dto_Repository_CaseReport_CaseReportProfileSummaryDto,
  'Jube.Dto.Repository.CaseReport.CaseReportSaveDto': d_Jube_Dto_Repository_CaseReport_CaseReportSaveDto,
  'Jube.Dto.Repository.CaseReport.CaseReportStartDto': d_Jube_Dto_Repository_CaseReport_CaseReportStartDto,
  'Jube.Dto.Repository.CaseReport.CaseReportSubmissionDto': d_Jube_Dto_Repository_CaseReport_CaseReportSubmissionDto,
  'Jube.Dto.Repository.CaseReport.CaseReportVersionDto': d_Jube_Dto_Repository_CaseReport_CaseReportVersionDto,
  'Jube.Dto.Repository.CaseResearch.CaseResearchByCaseKeyValueRequestDto': d_Jube_Dto_Repository_CaseResearch_CaseResearchByCaseKeyValueRequestDto,
  'Jube.Dto.Repository.CaseResearch.CaseResearchDto': d_Jube_Dto_Repository_CaseResearch_CaseResearchDto,
  'Jube.Dto.Repository.CaseResearch.CaseResearchSourceDto': d_Jube_Dto_Repository_CaseResearch_CaseResearchSourceDto,
  'Jube.Dto.Repository.CaseSearchFilter.CaseSearchFilterDto': d_Jube_Dto_Repository_CaseSearchFilter_CaseSearchFilterDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionApprovalDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionApprovalDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionAwaitingRequestDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionAwaitingRequestDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionCountsDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionCountsDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionDecisionDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionDecisionDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionRequestDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionRequestDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionTargetDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTargetDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionTargetRequestDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTargetRequestDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionTransactionDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionTransactionDto,
  'Jube.Dto.Repository.CaseSuppression.CaseSuppressionVersionDto': d_Jube_Dto_Repository_CaseSuppression_CaseSuppressionVersionDto,
  'Jube.Dto.Repository.CaseTag.CaseTagDto': d_Jube_Dto_Repository_CaseTag_CaseTagDto,
  'Jube.Dto.Repository.CaseTag.CaseTagMergeRequestDto': d_Jube_Dto_Repository_CaseTag_CaseTagMergeRequestDto,
  'Jube.Dto.Repository.CaseWorkflow.CaseWorkflowDto': d_Jube_Dto_Repository_CaseWorkflow_CaseWorkflowDto,
  'Jube.Dto.Repository.CaseWorkflowAction.CaseWorkflowActionDto': d_Jube_Dto_Repository_CaseWorkflowAction_CaseWorkflowActionDto,
  'Jube.Dto.Repository.CaseWorkflowActionRole.CaseWorkflowActionRoleDto': d_Jube_Dto_Repository_CaseWorkflowActionRole_CaseWorkflowActionRoleDto,
  'Jube.Dto.Repository.CaseWorkflowChecklist.CaseWorkflowChecklistDto': d_Jube_Dto_Repository_CaseWorkflowChecklist_CaseWorkflowChecklistDto,
  'Jube.Dto.Repository.CaseWorkflowChecklistItem.CaseWorkflowChecklistItemDto': d_Jube_Dto_Repository_CaseWorkflowChecklistItem_CaseWorkflowChecklistItemDto,
  'Jube.Dto.Repository.CaseWorkflowChecklistItem.CaseWorkflowChecklistItemTestDto': d_Jube_Dto_Repository_CaseWorkflowChecklistItem_CaseWorkflowChecklistItemTestDto,
  'Jube.Dto.Repository.CaseWorkflowChecklistItem.CaseWorkflowChecklistItemTestResultDto': d_Jube_Dto_Repository_CaseWorkflowChecklistItem_CaseWorkflowChecklistItemTestResultDto,
  'Jube.Dto.Repository.CaseWorkflowDisplay.CaseWorkflowDisplayDto': d_Jube_Dto_Repository_CaseWorkflowDisplay_CaseWorkflowDisplayDto,
  'Jube.Dto.Repository.CaseWorkflowDisplayRole.CaseWorkflowDisplayRoleDto': d_Jube_Dto_Repository_CaseWorkflowDisplayRole_CaseWorkflowDisplayRoleDto,
  'Jube.Dto.Repository.CaseWorkflowFilter.CaseWorkflowFilterDto': d_Jube_Dto_Repository_CaseWorkflowFilter_CaseWorkflowFilterDto,
  'Jube.Dto.Repository.CaseWorkflowFilterRole.CaseWorkflowFilterRoleDto': d_Jube_Dto_Repository_CaseWorkflowFilterRole_CaseWorkflowFilterRoleDto,
  'Jube.Dto.Repository.CaseWorkflowForm.CaseWorkflowFormDto': d_Jube_Dto_Repository_CaseWorkflowForm_CaseWorkflowFormDto,
  'Jube.Dto.Repository.CaseWorkflowFormEntry.CaseWorkflowFormEntryDto': d_Jube_Dto_Repository_CaseWorkflowFormEntry_CaseWorkflowFormEntryDto,
  'Jube.Dto.Repository.CaseWorkflowFormEntryValue.CaseWorkflowFormEntryValueDto': d_Jube_Dto_Repository_CaseWorkflowFormEntryValue_CaseWorkflowFormEntryValueDto,
  'Jube.Dto.Repository.CaseWorkflowFormRole.CaseWorkflowFormRoleDto': d_Jube_Dto_Repository_CaseWorkflowFormRole_CaseWorkflowFormRoleDto,
  'Jube.Dto.Repository.CaseWorkflowFormValidator.CaseWorkflowFormValidatorDto': d_Jube_Dto_Repository_CaseWorkflowFormValidator_CaseWorkflowFormValidatorDto,
  'Jube.Dto.Repository.CaseWorkflowFormValidator.CaseWorkflowFormValidatorTestDto': d_Jube_Dto_Repository_CaseWorkflowFormValidator_CaseWorkflowFormValidatorTestDto,
  'Jube.Dto.Repository.CaseWorkflowFormValidator.CaseWorkflowFormValidatorTestResultDto': d_Jube_Dto_Repository_CaseWorkflowFormValidator_CaseWorkflowFormValidatorTestResultDto,
  'Jube.Dto.Repository.CaseWorkflowMacro.CaseWorkflowMacroDto': d_Jube_Dto_Repository_CaseWorkflowMacro_CaseWorkflowMacroDto,
  'Jube.Dto.Repository.CaseWorkflowMacroRole.CaseWorkflowMacroRoleDto': d_Jube_Dto_Repository_CaseWorkflowMacroRole_CaseWorkflowMacroRoleDto,
  'Jube.Dto.Repository.CaseWorkflowPriority.CaseWorkflowPriorityDto': d_Jube_Dto_Repository_CaseWorkflowPriority_CaseWorkflowPriorityDto,
  'Jube.Dto.Repository.CaseWorkflowRole.CaseWorkflowRoleDto': d_Jube_Dto_Repository_CaseWorkflowRole_CaseWorkflowRoleDto,
  'Jube.Dto.Repository.CaseWorkflowStatus.CaseWorkflowStatusDto': d_Jube_Dto_Repository_CaseWorkflowStatus_CaseWorkflowStatusDto,
  'Jube.Dto.Repository.CaseWorkflowStatusRole.CaseWorkflowStatusRoleDto': d_Jube_Dto_Repository_CaseWorkflowStatusRole_CaseWorkflowStatusRoleDto,
  'Jube.Dto.Repository.CaseWorkflowXPath.CaseWorkflowXPathDto': d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathDto,
  'Jube.Dto.Repository.CaseWorkflowXPath.CaseWorkflowXPathFieldDto': d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathFieldDto,
  'Jube.Dto.Repository.CaseWorkflowXPath.CaseWorkflowXPathPreviewDto': d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewDto,
  'Jube.Dto.Repository.CaseWorkflowXPath.CaseWorkflowXPathPreviewMemberDto': d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewMemberDto,
  'Jube.Dto.Repository.CaseWorkflowXPath.CaseWorkflowXPathPreviewRequestDto': d_Jube_Dto_Repository_CaseWorkflowXPath_CaseWorkflowXPathPreviewRequestDto,
  'Jube.Dto.Repository.CaseWorkflowXPathRole.CaseWorkflowXPathRoleDto': d_Jube_Dto_Repository_CaseWorkflowXPathRole_CaseWorkflowXPathRoleDto,
  'Jube.Dto.Repository.DefaultProvision.DefaultProvisionAreaRequestDto': d_Jube_Dto_Repository_DefaultProvision_DefaultProvisionAreaRequestDto,
  'Jube.Dto.Repository.DefaultProvision.DefaultProvisionResultDto': d_Jube_Dto_Repository_DefaultProvision_DefaultProvisionResultDto,
  'Jube.Dto.Repository.DefaultProvision.DefaultProvisionStateDto': d_Jube_Dto_Repository_DefaultProvision_DefaultProvisionStateDto,
  'Jube.Dto.Repository.DynamicSqlQueryLog.DynamicSqlQueryLogDto': d_Jube_Dto_Repository_DynamicSqlQueryLog_DynamicSqlQueryLogDto,
  'Jube.Dto.Repository.EntityAnalysisModelGraphRecall.EntityAnalysisModelGraphRecallDto': d_Jube_Dto_Repository_EntityAnalysisModelGraphRecall_EntityAnalysisModelGraphRecallDto,
  'Jube.Dto.Repository.EntityAnalysisModelGraphRecall.EntityAnalysisModelGraphRecallFieldDto': d_Jube_Dto_Repository_EntityAnalysisModelGraphRecall_EntityAnalysisModelGraphRecallFieldDto,
  'Jube.Dto.Repository.EntityAnalysisModelReleaseHook.EntityAnalysisModelReleaseHookDto': d_Jube_Dto_Repository_EntityAnalysisModelReleaseHook_EntityAnalysisModelReleaseHookDto,
  'Jube.Dto.Repository.EntityAnalysisModelRole.EntityAnalysisModelRoleDto': d_Jube_Dto_Repository_EntityAnalysisModelRole_EntityAnalysisModelRoleDto,
  'Jube.Dto.Repository.EntityAnalysisModelSvirfd.EntityAnalysisModelSvirfdDto': d_Jube_Dto_Repository_EntityAnalysisModelSvirfd_EntityAnalysisModelSvirfdDto,
  'Jube.Dto.Repository.EntityAnalysisModelSvirfd.EntityAnalysisModelSvirfdFieldDto': d_Jube_Dto_Repository_EntityAnalysisModelSvirfd_EntityAnalysisModelSvirfdFieldDto,
  'Jube.Dto.Repository.EntityAnalysisModelSynchronisationSchedule.EntityAnalysisModelSynchronisationScheduleDto': d_Jube_Dto_Repository_EntityAnalysisModelSynchronisationSchedule_EntityAnalysisModelSynchronisationScheduleDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingByKeyRequestDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingByKeyRequestDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingDecisionDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingDecisionDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingEvidenceDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingEvidenceDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingHistoryDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingHistoryDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingImportDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingImportDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingImportResultDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingImportResultDto,
  'Jube.Dto.Repository.EntityRiskRating.EntityRiskRatingRequestDto': d_Jube_Dto_Repository_EntityRiskRating_EntityRiskRatingRequestDto,
  'Jube.Dto.Repository.EnvironmentSetting.EnvironmentSettingDto': d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingDto,
  'Jube.Dto.Repository.EnvironmentSetting.EnvironmentSettingInstanceDto': d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingInstanceDto,
  'Jube.Dto.Repository.EnvironmentSetting.EnvironmentSettingOverrideRequestDto': d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingOverrideRequestDto,
  'Jube.Dto.Repository.EnvironmentSetting.EnvironmentSettingVersionDto': d_Jube_Dto_Repository_EnvironmentSetting_EnvironmentSettingVersionDto,
  'Jube.Dto.Repository.Erasure.ErasureDecisionDto': d_Jube_Dto_Repository_Erasure_ErasureDecisionDto,
  'Jube.Dto.Repository.Erasure.ErasurePreviewDto': d_Jube_Dto_Repository_Erasure_ErasurePreviewDto,
  'Jube.Dto.Repository.Erasure.ErasureRequestCreateDto': d_Jube_Dto_Repository_Erasure_ErasureRequestCreateDto,
  'Jube.Dto.Repository.Erasure.ErasureRequestDto': d_Jube_Dto_Repository_Erasure_ErasureRequestDto,
  'Jube.Dto.Repository.Erasure.ErasureSubjectDto': d_Jube_Dto_Repository_Erasure_ErasureSubjectDto,
  'Jube.Dto.Repository.Erasure.ErasureSubjectExportDto': d_Jube_Dto_Repository_Erasure_ErasureSubjectExportDto,
  'Jube.Dto.Repository.Erasure.ErasureSubjectExportTransactionDto': d_Jube_Dto_Repository_Erasure_ErasureSubjectExportTransactionDto,
  'Jube.Dto.Repository.ExhaustiveSearchInstancePromotedTrialInstance.ExhaustiveSearchInstancePromotedTrialInstanceDto': d_Jube_Dto_Repository_ExhaustiveSearchInstancePromotedTrialInstance_ExhaustiveSearchInstancePromotedTrialInstanceDto,
  'Jube.Dto.Repository.FirstResponderInstance.FirstResponderInstanceDto': d_Jube_Dto_Repository_FirstResponderInstance_FirstResponderInstanceDto,
  'Jube.Dto.Repository.FirstResponderInstance.FirstResponderInstanceRequestDto': d_Jube_Dto_Repository_FirstResponderInstance_FirstResponderInstanceRequestDto,
  'Jube.Dto.Repository.FirstResponderInstance.FirstResponderInstanceResultDto': d_Jube_Dto_Repository_FirstResponderInstance_FirstResponderInstanceResultDto,
  'Jube.Dto.Repository.FirstResponderThreshold.FirstResponderThresholdChangeDto': d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdChangeDto,
  'Jube.Dto.Repository.FirstResponderThreshold.FirstResponderThresholdListDto': d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdListDto,
  'Jube.Dto.Repository.FirstResponderThreshold.FirstResponderThresholdRevertDto': d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdRevertDto,
  'Jube.Dto.Repository.FirstResponderThreshold.FirstResponderThresholdVersionDto': d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdVersionDto,
  'Jube.Dto.Repository.FirstResponderThreshold.FirstResponderThresholdViewDto': d_Jube_Dto_Repository_FirstResponderThreshold_FirstResponderThresholdViewDto,
  'Jube.Dto.Repository.GraphRegistry.GraphRegistryDto': d_Jube_Dto_Repository_GraphRegistry_GraphRegistryDto,
  'Jube.Dto.Repository.GraphRegistryEdge.GraphRegistryEdgeDto': d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeDto,
  'Jube.Dto.Repository.GraphRegistryEdge.GraphRegistryEdgeFieldDto': d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeFieldDto,
  'Jube.Dto.Repository.GraphRegistryEdge.GraphRegistryEdgeIconDto': d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeIconDto,
  'Jube.Dto.Repository.GraphRegistryEdge.GraphRegistryEdgeKeyDto': d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeKeyDto,
  'Jube.Dto.Repository.GraphRegistryEdge.GraphRegistryEdgeModelDto': d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeModelDto,
  'Jube.Dto.Repository.GraphRegistryEdge.GraphRegistryEdgeNodeDto': d_Jube_Dto_Repository_GraphRegistryEdge_GraphRegistryEdgeNodeDto,
  'Jube.Dto.Repository.GraphRegistryRole.GraphRegistryRoleDto': d_Jube_Dto_Repository_GraphRegistryRole_GraphRegistryRoleDto,
  'Jube.Dto.Repository.ModelApprovalProcess.ModelApprovalProcessDto': d_Jube_Dto_Repository_ModelApprovalProcess_ModelApprovalProcessDto,
  'Jube.Dto.Repository.PermissionSpecification.PermissionSpecificationDto': d_Jube_Dto_Repository_PermissionSpecification_PermissionSpecificationDto,
  'Jube.Dto.Repository.PlatformHold.PlatformHoldDto': d_Jube_Dto_Repository_PlatformHold_PlatformHoldDto,
  'Jube.Dto.Repository.PlatformHold.PlatformHoldNodeDto': d_Jube_Dto_Repository_PlatformHold_PlatformHoldNodeDto,
  'Jube.Dto.Repository.PlatformHold.PlatformHoldRequestDto': d_Jube_Dto_Repository_PlatformHold_PlatformHoldRequestDto,
  'Jube.Dto.Repository.PlatformHold.PlatformHoldStatusDto': d_Jube_Dto_Repository_PlatformHold_PlatformHoldStatusDto,
  'Jube.Dto.Repository.PlatformHold.PlatformHoldVersionDto': d_Jube_Dto_Repository_PlatformHold_PlatformHoldVersionDto,
  'Jube.Dto.Repository.Preservation.PreservationDiffChangeDto': d_Jube_Dto_Repository_Preservation_PreservationDiffChangeDto,
  'Jube.Dto.Repository.Preservation.PreservationDiffDto': d_Jube_Dto_Repository_Preservation_PreservationDiffDto,
  'Jube.Dto.Repository.Preservation.PreservationDiffEntryDto': d_Jube_Dto_Repository_Preservation_PreservationDiffEntryDto,
  'Jube.Dto.Repository.Preservation.PreservationDiffRequestDto': d_Jube_Dto_Repository_Preservation_PreservationDiffRequestDto,
  'Jube.Dto.Repository.Preservation.PreservationDiffSectionDto': d_Jube_Dto_Repository_Preservation_PreservationDiffSectionDto,
  'Jube.Dto.Repository.Preservation.PreservationDiffSideDto': d_Jube_Dto_Repository_Preservation_PreservationDiffSideDto,
  'Jube.Dto.Repository.Preservation.PreservationImportExportOptionsDto': d_Jube_Dto_Repository_Preservation_PreservationImportExportOptionsDto,
  'Jube.Dto.Repository.Preservation.PreservationImportPreviewDto': d_Jube_Dto_Repository_Preservation_PreservationImportPreviewDto,
  'Jube.Dto.Repository.Preservation.PreservationImportRequestDto': d_Jube_Dto_Repository_Preservation_PreservationImportRequestDto,
  'Jube.Dto.Repository.Preservation.PreservationImportResultDto': d_Jube_Dto_Repository_Preservation_PreservationImportResultDto,
  'Jube.Dto.Repository.Preservation.PreservationImportWarningDto': d_Jube_Dto_Repository_Preservation_PreservationImportWarningDto,
  'Jube.Dto.Repository.Preservation.PreservationOrphanedUsersDto': d_Jube_Dto_Repository_Preservation_PreservationOrphanedUsersDto,
  'Jube.Dto.Repository.Preservation.PreservationRefusalDto': d_Jube_Dto_Repository_Preservation_PreservationRefusalDto,
  'Jube.Dto.Repository.Preservation.PreservationSkippedProcessDefinitionDto': d_Jube_Dto_Repository_Preservation_PreservationSkippedProcessDefinitionDto,
  'Jube.Dto.Repository.Preservation.PreservationSummaryDto': d_Jube_Dto_Repository_Preservation_PreservationSummaryDto,
  'Jube.Dto.Repository.Preservation.PreservationSummarySectionDto': d_Jube_Dto_Repository_Preservation_PreservationSummarySectionDto,
  'Jube.Dto.Repository.PreservationOperation.PreservationOperationDto': d_Jube_Dto_Repository_PreservationOperation_PreservationOperationDto,
  'Jube.Dto.Repository.PreservationOperation.PreservationOperationRequestDto': d_Jube_Dto_Repository_PreservationOperation_PreservationOperationRequestDto,
  'Jube.Dto.Repository.PreservationPackage.PreservationPackageChunkDto': d_Jube_Dto_Repository_PreservationPackage_PreservationPackageChunkDto,
  'Jube.Dto.Repository.PreservationPackage.PreservationPackageCreateDto': d_Jube_Dto_Repository_PreservationPackage_PreservationPackageCreateDto,
  'Jube.Dto.Repository.PreservationPackage.PreservationPackageDto': d_Jube_Dto_Repository_PreservationPackage_PreservationPackageDto,
  'Jube.Dto.Repository.PreservationSnapshot.PreservationSnapshotDto': d_Jube_Dto_Repository_PreservationSnapshot_PreservationSnapshotDto,
  'Jube.Dto.Repository.PreservationSnapshot.PreservationSnapshotRequestDto': d_Jube_Dto_Repository_PreservationSnapshot_PreservationSnapshotRequestDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestBranchDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestBranchDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestCountDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestCountDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestRequestDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestRequestDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestResultDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestResultDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestStatusDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestStatusDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestStoppedDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestStoppedDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestVersionRequestDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestVersionRequestDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestWeightDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestWeightDto,
  'Jube.Dto.Repository.ProcessBacktest.ProcessBacktestWorkflowDto': d_Jube_Dto_Repository_ProcessBacktest_ProcessBacktestWorkflowDto,
  'Jube.Dto.Repository.ProcessBinding.ProcessBindingChoiceDto': d_Jube_Dto_Repository_ProcessBinding_ProcessBindingChoiceDto,
  'Jube.Dto.Repository.ProcessBinding.ProcessBindingDto': d_Jube_Dto_Repository_ProcessBinding_ProcessBindingDto,
  'Jube.Dto.Repository.ProcessBinding.ProcessBindingProcessDto': d_Jube_Dto_Repository_ProcessBinding_ProcessBindingProcessDto,
  'Jube.Dto.Repository.ProcessDecisionLog.ProcessDecisionLogDto': d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogDto,
  'Jube.Dto.Repository.ProcessDecisionLog.ProcessDecisionLogInputDto': d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogInputDto,
  'Jube.Dto.Repository.ProcessDecisionLog.ProcessDecisionLogOutputDto': d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogOutputDto,
  'Jube.Dto.Repository.ProcessDecisionLog.ProcessDecisionLogSearchDto': d_Jube_Dto_Repository_ProcessDecisionLog_ProcessDecisionLogSearchDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionCaseFormDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionCaseFormDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionDecisionRequestDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionDecisionRequestDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionGuardFindingDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionGuardFindingDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionSubmitRequestDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionSubmitRequestDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionUploadRequestDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionUploadRequestDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionUploadResultDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionUploadResultDto,
  'Jube.Dto.Repository.ProcessDefinition.ProcessDefinitionVersionDto': d_Jube_Dto_Repository_ProcessDefinition_ProcessDefinitionVersionDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunDecisionDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunDecisionDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunOptionDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunOptionDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunPairDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunPairDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunProblemDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunProblemDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunRequestDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunRequestDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunResultDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunResultDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunSimulatedDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunSimulatedDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunStepDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunStepDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunUnreachedDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunUnreachedDto,
  'Jube.Dto.Repository.ProcessDryRun.ProcessDryRunVersionRequestDto': d_Jube_Dto_Repository_ProcessDryRun_ProcessDryRunVersionRequestDto,
  'Jube.Dto.Repository.ProcessHook.ProcessHookDto': d_Jube_Dto_Repository_ProcessHook_ProcessHookDto,
  'Jube.Dto.Repository.ProcessHook.ProcessHookEventDto': d_Jube_Dto_Repository_ProcessHook_ProcessHookEventDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceActivityDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceActivityDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceCancelDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceCancelDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceDetailDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceDetailDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceIncidentDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceIncidentDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceSearchDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceSearchDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceStartRequestDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceStartRequestDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceStartResultDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceStartResultDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceStepDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceStepDto,
  'Jube.Dto.Repository.ProcessInstance.ProcessInstanceVariableDto': d_Jube_Dto_Repository_ProcessInstance_ProcessInstanceVariableDto,
  'Jube.Dto.Repository.ProcessMap.ProcessMapCaseStateDto': d_Jube_Dto_Repository_ProcessMap_ProcessMapCaseStateDto,
  'Jube.Dto.Repository.ProcessMap.ProcessMapDto': d_Jube_Dto_Repository_ProcessMap_ProcessMapDto,
  'Jube.Dto.Repository.ProcessMap.ProcessMapEdgeDto': d_Jube_Dto_Repository_ProcessMap_ProcessMapEdgeDto,
  'Jube.Dto.Repository.ProcessMap.ProcessMapHostDto': d_Jube_Dto_Repository_ProcessMap_ProcessMapHostDto,
  'Jube.Dto.Repository.ProcessMap.ProcessMapNodeDto': d_Jube_Dto_Repository_ProcessMap_ProcessMapNodeDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringBacklogDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringBacklogDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringDecisionLogSummaryDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringDecisionLogSummaryDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringDefinitionSummaryDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringDefinitionSummaryDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringEmissionDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEmissionDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringEmissionSearchDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEmissionSearchDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringEmissionSummaryDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEmissionSummaryDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringEngineStatusDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringEngineStatusDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringLoadDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringLoadDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringMetricsDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringMetricsDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringOutboxRowDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringOutboxRowDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringOutboxSummaryDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringOutboxSummaryDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringStatusDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringStatusDto,
  'Jube.Dto.Repository.ProcessMonitoring.ProcessMonitoringStepSummaryDto': d_Jube_Dto_Repository_ProcessMonitoring_ProcessMonitoringStepSummaryDto,
  'Jube.Dto.Repository.ProcessOffer.ProcessOfferCaseDto': d_Jube_Dto_Repository_ProcessOffer_ProcessOfferCaseDto,
  'Jube.Dto.Repository.ProcessOffer.ProcessOfferDto': d_Jube_Dto_Repository_ProcessOffer_ProcessOfferDto,
  'Jube.Dto.Repository.ProcessOffer.ProcessOfferReplaceDto': d_Jube_Dto_Repository_ProcessOffer_ProcessOfferReplaceDto,
  'Jube.Dto.Repository.ProcessSearch.ProcessSearchFacetDto': d_Jube_Dto_Repository_ProcessSearch_ProcessSearchFacetDto,
  'Jube.Dto.Repository.ProcessSearch.ProcessSearchRequestDto': d_Jube_Dto_Repository_ProcessSearch_ProcessSearchRequestDto,
  'Jube.Dto.Repository.ProcessSearch.ProcessSearchResultDto': d_Jube_Dto_Repository_ProcessSearch_ProcessSearchResultDto,
  'Jube.Dto.Repository.ProcessSearch.ProcessSearchRowDto': d_Jube_Dto_Repository_ProcessSearch_ProcessSearchRowDto,
  'Jube.Dto.Repository.ProcessSearch.ProcessSearchStatisticsRowDto': d_Jube_Dto_Repository_ProcessSearch_ProcessSearchStatisticsRowDto,
  'Jube.Dto.Repository.ProcessTask.ProcessTaskCompleteDto': d_Jube_Dto_Repository_ProcessTask_ProcessTaskCompleteDto,
  'Jube.Dto.Repository.ProcessTask.ProcessTaskCompleteResultDto': d_Jube_Dto_Repository_ProcessTask_ProcessTaskCompleteResultDto,
  'Jube.Dto.Repository.ProcessTask.ProcessTaskDiagramDto': d_Jube_Dto_Repository_ProcessTask_ProcessTaskDiagramDto,
  'Jube.Dto.Repository.ProcessTask.ProcessTaskDto': d_Jube_Dto_Repository_ProcessTask_ProcessTaskDto,
  'Jube.Dto.Repository.ProcessTask.ProcessTaskOutcomeDto': d_Jube_Dto_Repository_ProcessTask_ProcessTaskOutcomeDto,
  'Jube.Dto.Repository.ProcessTask.ProcessTaskReassignDto': d_Jube_Dto_Repository_ProcessTask_ProcessTaskReassignDto,
  'Jube.Dto.Repository.ProcessTool.ProcessToolDto': d_Jube_Dto_Repository_ProcessTool_ProcessToolDto,
  'Jube.Dto.Repository.ProcessTool.ProcessToolParameterDto': d_Jube_Dto_Repository_ProcessTool_ProcessToolParameterDto,
  'Jube.Dto.Repository.ProcessTrigger.ProcessTriggerDto': d_Jube_Dto_Repository_ProcessTrigger_ProcessTriggerDto,
  'Jube.Dto.Repository.ProcessTrigger.ProcessTriggerRequestDto': d_Jube_Dto_Repository_ProcessTrigger_ProcessTriggerRequestDto,
  'Jube.Dto.Repository.RoleRegistry.RoleRegistryDto': d_Jube_Dto_Repository_RoleRegistry_RoleRegistryDto,
  'Jube.Dto.Repository.RoleRegistryPermission.RoleRegistryPermissionDto': d_Jube_Dto_Repository_RoleRegistryPermission_RoleRegistryPermissionDto,
  'Jube.Dto.Repository.SanctionEntryImport.SanctionEntryImportDto': d_Jube_Dto_Repository_SanctionEntryImport_SanctionEntryImportDto,
  'Jube.Dto.Repository.SanctionEntrySource.SanctionEntrySourceDto': d_Jube_Dto_Repository_SanctionEntrySource_SanctionEntrySourceDto,
  'Jube.Dto.Repository.SanctionExemption.SanctionExemptionDecisionDto': d_Jube_Dto_Repository_SanctionExemption_SanctionExemptionDecisionDto,
  'Jube.Dto.Repository.SanctionExemption.SanctionExemptionDto': d_Jube_Dto_Repository_SanctionExemption_SanctionExemptionDto,
  'Jube.Dto.Repository.SanctionExemption.SanctionExemptionRequestDto': d_Jube_Dto_Repository_SanctionExemption_SanctionExemptionRequestDto,
  'Jube.Dto.Repository.SessionCaseJournal.SessionCaseJournalDto': d_Jube_Dto_Repository_SessionCaseJournal_SessionCaseJournalDto,
  'Jube.Dto.Repository.SessionCaseSearchCompiledSql.SessionCaseSearchCompiledSqlDto': d_Jube_Dto_Repository_SessionCaseSearchCompiledSql_SessionCaseSearchCompiledSqlDto,
  'Jube.Dto.Repository.TenantRegistry.TenantRegistryDto': d_Jube_Dto_Repository_TenantRegistry_TenantRegistryDto,
  'Jube.Dto.Repository.UserInTenant.UserInTenantDto': d_Jube_Dto_Repository_UserInTenant_UserInTenantDto,
  'Jube.Dto.Repository.UserNotification.UserNotificationDto': d_Jube_Dto_Repository_UserNotification_UserNotificationDto,
  'Jube.Dto.Repository.UserPreference.UserPreferenceDto': d_Jube_Dto_Repository_UserPreference_UserPreferenceDto,
  'Jube.Dto.Repository.UserPreference.UserPreferenceRequestDto': d_Jube_Dto_Repository_UserPreference_UserPreferenceRequestDto,
  'Jube.Dto.Repository.UserRegistry.UserRegistryDto': d_Jube_Dto_Repository_UserRegistry_UserRegistryDto,
  'Jube.Dto.Repository.UserRegistry.UserRegistryPasswordResetDto': d_Jube_Dto_Repository_UserRegistry_UserRegistryPasswordResetDto,
  'Jube.Dto.Repository.UserRegistry.UserRegistryPasswordResponseDto': d_Jube_Dto_Repository_UserRegistry_UserRegistryPasswordResponseDto,
  'Jube.Dto.Repository.UserRegistryApiKey.UserRegistryApiKeyDto': d_Jube_Dto_Repository_UserRegistryApiKey_UserRegistryApiKeyDto,
  'Jube.Dto.Repository.VisualisationRegistry.VisualisationRegistryDto': d_Jube_Dto_Repository_VisualisationRegistry_VisualisationRegistryDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceCardDisplayDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardDisplayDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceCardDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceCardGridColumnDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardGridColumnDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceCardGridDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardGridDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceCardParameterDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardParameterDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceCardRequestDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardRequestDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceCardStyleDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceCardStyleDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceChartKindDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceChartKindDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceChartRoleDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceChartRoleDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceIntrospectionColumnDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceIntrospectionColumnDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceIntrospectionDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceIntrospectionDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceIntrospectionRequestDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceIntrospectionRequestDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceKindFitDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceKindFitDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceLayoutDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceLayoutDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceLayoutTileDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceLayoutTileDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceMappingEntryDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceMappingEntryDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourcePreviewRequestDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourcePreviewRequestDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceResolvedRoleDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceResolvedRoleDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceSqlCheckDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceSqlCheckDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceSqlFindingDto': d_Jube_Dto_Repository_VisualisationRegistryDatasource_VisualisationRegistryDatasourceSqlFindingDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasourceExecutionLog.VisualisationRegistryDatasourceExecutionLogDto': d_Jube_Dto_Repository_VisualisationRegistryDatasourceExecutionLog_VisualisationRegistryDatasourceExecutionLogDto,
  'Jube.Dto.Repository.VisualisationRegistryDatasourceSeries.VisualisationRegistryDatasourceSeriesDto': d_Jube_Dto_Repository_VisualisationRegistryDatasourceSeries_VisualisationRegistryDatasourceSeriesDto,
  'Jube.Dto.Repository.VisualisationRegistryParameter.VisualisationRegistryParameterDto': d_Jube_Dto_Repository_VisualisationRegistryParameter_VisualisationRegistryParameterDto,
  'Jube.Dto.Repository.VisualisationRegistryRole.VisualisationRegistryRoleDto': d_Jube_Dto_Repository_VisualisationRegistryRole_VisualisationRegistryRoleDto,
  'Jube.Dto.Repository.WorkingCalendar.WorkingCalendarDayDto': d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarDayDto,
  'Jube.Dto.Repository.WorkingCalendar.WorkingCalendarDto': d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarDto,
  'Jube.Dto.Repository.WorkingCalendar.WorkingCalendarHolidayDto': d_Jube_Dto_Repository_WorkingCalendar_WorkingCalendarHolidayDto,
  'Jube.Dto.RespCallCounter.RespCallCounterDto': d_Jube_Dto_RespCallCounter_RespCallCounterDto,
  'Jube.Dto.RespConnectionEvent.RespConnectionEventDto': d_Jube_Dto_RespConnectionEvent_RespConnectionEventDto,
  'Jube.Dto.RespConnectionMultiplexerMetric.RespConnectionMultiplexerMetricDto': d_Jube_Dto_RespConnectionMultiplexerMetric_RespConnectionMultiplexerMetricDto,
  'Jube.Dto.RespKeyActivity.RespKeyActivityDto': d_Jube_Dto_RespKeyActivity_RespKeyActivityDto,
  'Jube.Dto.RespMessageQueuePerformanceCounter.RespMessageQueuePerformanceCounterDto': d_Jube_Dto_RespMessageQueuePerformanceCounter_RespMessageQueuePerformanceCounterDto,
  'Jube.Dto.RespMetric.RespMetricDto': d_Jube_Dto_RespMetric_RespMetricDto,
  'Jube.Dto.RespOrchestratorEvent.RespOrchestratorEventDto': d_Jube_Dto_RespOrchestratorEvent_RespOrchestratorEventDto,
  'Jube.Dto.RespOrchestratorQuorum.RespOrchestratorQuorumDto': d_Jube_Dto_RespOrchestratorQuorum_RespOrchestratorQuorumDto,
  'Jube.Dto.RespOrchestratorStatus.RespOrchestratorStatusDto': d_Jube_Dto_RespOrchestratorStatus_RespOrchestratorStatusDto,
  'Jube.Dto.RespSentinelEvent.RespSentinelEventDto': d_Jube_Dto_RespSentinelEvent_RespSentinelEventDto,
  'Jube.Dto.RespSentinelStatus.RespSentinelStatusDto': d_Jube_Dto_RespSentinelStatus_RespSentinelStatusDto,
  'Jube.Dto.RespSlowOperation.RespSlowOperationDto': d_Jube_Dto_RespSlowOperation_RespSlowOperationDto,
  'Jube.Dto.RuleExecution.BuilderRuleResultDto': d_Jube_Dto_RuleExecution_BuilderRuleResultDto,
  'Jube.Dto.RuleExecution.InlineScriptExecutionResultDto': d_Jube_Dto_RuleExecution_InlineScriptExecutionResultDto,
  'Jube.Dto.RuleExecution.RuleExecutionResultDto': d_Jube_Dto_RuleExecution_RuleExecutionResultDto,
  'Jube.Dto.SoakProbe.SoakProbeDto': d_Jube_Dto_SoakProbe_SoakProbeDto,
  'Jube.Dto.SoakProbe.SoakProbeRetainDto': d_Jube_Dto_SoakProbe_SoakProbeRetainDto,
  'Jube.Dto.UserLogin.UserLoginDto': d_Jube_Dto_UserLogin_UserLoginDto,
  'Jube.Dto.UserLogout.UserLogoutDto': d_Jube_Dto_UserLogout_UserLogoutDto,
  'Jube.Dto.Validation.ValidationErrorDto': d_Jube_Dto_Validation_ValidationErrorDto,
  'Jube.Dto.Validation.ValidationResultDto': d_Jube_Dto_Validation_ValidationResultDto,
  'Jube.Dto.WafAttack.WafAttackDto': d_Jube_Dto_WafAttack_WafAttackDto,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticCalibrationInfo': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticCalibrationInfo,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticCoefficient': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticCoefficient,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticFitInfo': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticFitInfo,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticPriors': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticPriors,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticReliabilityBin': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticReliabilityBin,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticSplitMetrics': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticSplitMetrics,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticSplitSizes': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticSplitSizes,
  'Jube.Engine.AdvancedAnalytics.Regression.Models.LogisticWarning': d_Jube_Engine_AdvancedAnalytics_Regression_Models_LogisticWarning,
  'Jube.Service.Charts.Models.ExhaustiveStatisticsChartGridItem': d_Jube_Service_Charts_Models_ExhaustiveStatisticsChartGridItem,
  'Jube.Service.Query.CaseAnalytics.CaseAnalyticsDto': d_Jube_Service_Query_CaseAnalytics_CaseAnalyticsDto,
  'Jube.Service.Repository.AskJoobyAnalyticsInstance.Models.AskJoobyAnalyticsInstanceDto': d_Jube_Service_Repository_AskJoobyAnalyticsInstance_Models_AskJoobyAnalyticsInstanceDto,
  'Jube.Service.Repository.AskJoobyAnalyticsModel.Models.AdvancedAnalyticsMetricComparisonDto': d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AdvancedAnalyticsMetricComparisonDto,
  'Jube.Service.Repository.AskJoobyAnalyticsModel.Models.AdvancedAnalyticsPromotionEvidenceDto': d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AdvancedAnalyticsPromotionEvidenceDto,
  'Jube.Service.Repository.AskJoobyAnalyticsModel.Models.AdvancedAnalyticsVersionComparisonDto': d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AdvancedAnalyticsVersionComparisonDto,
  'Jube.Service.Repository.AskJoobyAnalyticsModel.Models.AskJoobyAnalyticsModelVersionDto': d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AskJoobyAnalyticsModelVersionDto,
  'Jube.Service.Repository.AskJoobyAnalyticsModel.Models.AskJoobyAnalyticsTrainedModelDto': d_Jube_Service_Repository_AskJoobyAnalyticsModel_Models_AskJoobyAnalyticsTrainedModelDto,
}
