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

import {
  healthFlags,
  runStateIds,
  runStateNames,
  type HealthFlag,
  type RunRow,
  type RunState,
} from './askJoobyRunMonitorApi'
import {
  effortGrades,
  effortRank,
  healthLevels,
  levelRank,
  type EffortGrade,
  type HealthLevel,
} from './turnHealth'

export interface ConversationHealth {
  turns: number
  level: HealthLevel
  effort: EffortGrade
  states: { state: RunState; count: number }[]
  live: number
  inputTokens: number
  outputTokens: number
  cachedInputTokens: number
  cachedPercent: number
  cost: number | null
  durationMs: number
  modelMs: number
  toolMs: number
  failedToolCalls: number
  repeatedToolCalls: number
  guardRejections: number
  toolCalls: number
  badges: { flag: HealthFlag; count: number }[]
  unaddressed: number
  flagged: number
}

function total(rows: RunRow[], pick: (row: RunRow) => number | null): number {
  return rows.reduce((sum, row) => sum + (pick(row) ?? 0), 0)
}

export function conversationHealth(rows: RunRow[]): ConversationHealth {
  const level = Math.max(1, ...rows.map((row) => levelRank(row.peakHealthLevel)))
  const effort = Math.max(1, ...rows.map((row) => effortRank(row.peakHealthEffort)))
  const inputTokens = total(rows, (row) => row.inputTokens)
  const cachedInputTokens = total(rows, (row) => row.cachedInputTokens)
  const costed = rows.filter((row) => row.cost !== null)

  return {
    turns: rows.length,
    level: healthLevels[level - 1] ?? 'OnTrack',
    effort: effortGrades[effort - 1] ?? 'Proportionate',
    states: Object.values(runStateNames)
      .map((state) => ({
        state,
        count: rows.filter((row) => runStateNames[row.stateId] === state).length,
      }))
      .filter((entry) => entry.count > 0),
    live: rows.filter((row) => row.stateId === runStateIds.Live).length,
    inputTokens,
    outputTokens: total(rows, (row) => row.outputTokens),
    cachedInputTokens,
    cachedPercent: inputTokens > 0 ? Math.round((cachedInputTokens * 100) / inputTokens) : 0,
    cost: costed.length === 0 ? null : total(costed, (row) => row.cost),
    durationMs: total(rows, (row) => row.durationMs),
    modelMs: total(rows, (row) => row.modelMs),
    toolMs: total(rows, (row) => row.toolMs),
    failedToolCalls: total(rows, (row) => row.failedToolCalls),
    repeatedToolCalls: total(rows, (row) => row.repeatedToolCalls),
    guardRejections: total(rows, (row) => row.guardRejections),
    toolCalls: total(rows, (row) => row.toolCalls),
    badges: healthFlags
      .map((flag) => ({ flag, count: rows.filter((row) => row.health.includes(flag)).length }))
      .filter((entry) => entry.count > 0),
    unaddressed: rows.filter((row) => row.verdict === 'Partial' || row.verdict === 'No').length,
    flagged: rows.filter((row) => row.flagged).length,
  }
}
