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

import type { RunDetail, RunRow } from '../askJoobyRunMonitorApi'

export function runRow(patch: Partial<RunRow> = {}): RunRow {
  return {
    rootRunId: 11,
    createdUser: 'analyst',
    createdDate: '2026-11-19T10:00:00Z',
    lastActivityDate: '2026-11-19T10:00:30Z',
    ask: 'How many cases are open?',
    agent: 'general',
    routingStage: 'Embedding',
    stateId: 2,
    stopReasonId: 1,
    stopReason: 'Completed',
    durationMs: 12_500,
    inputTokens: 3500,
    outputTokens: 250,
    cachedInputTokens: 1400,
    cost: 0.25,
    agents: 2,
    toolCalls: 4,
    modelCalls: 5,
    planSteps: 3,
    planStepsDelegated: 2,
    offPlan: 0,
    health: [],
    settingsStamp: 'ab12cd34',
    stopRequestedDate: null,
    healthLevel: 'OnTrack',
    healthEffort: 'Proportionate',
    peakHealthLevel: 'OnTrack',
    peakHealthEffort: 'Proportionate',
    processInstanceId: null,
    conversationId: 21,
    modelMs: 0,
    toolMs: 0,
    firstChunkMs: null,
    slowestTool: null,
    slowestToolMs: null,
    failedToolCalls: 0,
    repeatedToolCalls: 0,
    guardRejections: 0,
    verdict: null,
    flagged: false,
    resumeFromRunId: null,
    compacted: false,
    settingsChanged: false,
    ...patch,
  }
}

export function runDetail(summary: RunRow = runRow(), patch: Partial<RunDetail> = {}): RunDetail {
  return {
    summary,
    canControl: false,
    payloadLimit: 500,
    nodes: [
      {
        runId: summary.rootRunId,
        parentRunId: null,
        agent: 'general',
        depth: 0,
        stateId: 2,
        durationMs: 1000,
        createdDate: '2026-11-19T10:00:00Z',
        inputTokens: 10,
        outputTokens: 5,
        cachedInputTokens: 0,
        toolCalls: 0,
        modelCalls: 1,
        task: 'ask',
        result: 'answer',
        truncated: false,
        alignment: 'None',
        planStepNumber: null,
      },
    ],
    toolCalls: [],
    modelCalls: [],
    findings: [],
    guardRejections: [],
    path: {
      hasPlan: false,
      stepStatusFromEvents: false,
      revisions: [],
      steps: [],
      items: [],
      marker: null,
    },
    events: [],
    turnHealth: {
      level: 'OnTrack',
      effort: 'Proportionate',
      advice: 'Continue',
      summary: '',
      reasons: [],
      meters: [],
      peakLevel: 'OnTrack',
      peakEffort: 'Proportionate',
    },
    ...patch,
  }
}
