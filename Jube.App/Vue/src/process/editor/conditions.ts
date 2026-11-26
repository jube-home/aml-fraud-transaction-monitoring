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

export function safeVariable(id: string): string {
  return id.replace(/[^A-Za-z0-9_]/g, '_')
}

export function outcomeCondition(taskId: string, key: string): string {
  const variable = `${safeVariable(taskId)}_outcome`

  return '${!empty ' + variable + ' && ' + variable + " == '" + key + "'}"
}

export function verdictCondition(stepId: string, verdict: string): string {
  const variable = `${safeVariable(stepId)}_verdict`

  return '${!empty ' + variable + ' && ' + variable + " == '" + verdict + "'}"
}

export const verdicts = ['OK', 'DEGRADED', 'CRITICAL'] as const

export const standardOutcomes = ['approve', 'reject'] as const

export type ConditionChoice =
  | { kind: 'outcome'; taskId: string; key: string }
  | { kind: 'verdict'; stepId: string; verdict: string }

export function conditionFor(choice: ConditionChoice): string {
  return choice.kind === 'outcome'
    ? outcomeCondition(choice.taskId, choice.key)
    : verdictCondition(choice.stepId, choice.verdict)
}

export function encodeChoice(choice: ConditionChoice): string {
  return choice.kind === 'outcome'
    ? `outcome|${choice.taskId}|${choice.key}`
    : `verdict|${choice.stepId}|${choice.verdict}`
}

export function decodeChoice(value: string): ConditionChoice | null {
  const parts = value.split('|')

  if (parts[0] === 'outcome' && parts.length === 3)
    return { kind: 'outcome', taskId: parts[1]!, key: parts[2]! }

  if (parts[0] === 'verdict' && parts.length === 3)
    return { kind: 'verdict', stepId: parts[1]!, verdict: parts[2]! }

  return null
}
