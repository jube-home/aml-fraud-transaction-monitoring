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

import { topicKeys } from '../diagramExplain'

export interface StepChoice {
  topic: string
  messageKey: string
}

export const agentPrefix = 'jube.agent.'
export const agentNamePattern = /^[A-Za-z0-9_.-]{1,100}$/

const errorHandledFamilies = new Set(['agent', 'step', 'case', 'decision', 'approval', 'tool'])

export function stepChoices(): StepChoice[] {
  return Object.entries(topicKeys).map(([topic, key]) => ({
    topic,
    messageKey: `processDiagram.topics.${key}`,
  }))
}

export type StepKind = 'none' | 'known' | 'agent' | 'other'

export interface StepSelection {
  kind: StepKind
  topic: string
  agentName: string
}

export function stepSelection(topic: string | null | undefined): StepSelection {
  const value = (topic ?? '').trim()

  if (value === '') return { kind: 'none', topic: '', agentName: '' }

  if (value in topicKeys) return { kind: 'known', topic: value, agentName: '' }

  if (value.startsWith(agentPrefix))
    return { kind: 'agent', topic: value, agentName: value.slice(agentPrefix.length) }

  return { kind: 'other', topic: value, agentName: '' }
}

export function agentTopic(name: string): string | null {
  const trimmed = name.trim()

  return agentNamePattern.test(trimmed) ? `${agentPrefix}${trimmed}` : null
}

export function needsErrorBoundary(topic: string | null | undefined): boolean {
  const match = /^jube\.([a-z]+)\./.exec((topic ?? '').trim())

  return match !== null && errorHandledFamilies.has(match[1]!)
}

const inputNames: Record<string, string[]> = {
  'jube.notify.email': ['to', 'subject', 'body'],
  'jube.notify.sms': ['to', 'body'],
  'jube.notify.http': ['url', 'body'],
  'jube.decision.reject': ['reason'],
  'jube.decision.expire': ['reason'],
}

export function stepInputSuggestions(topic: string | null | undefined): string[] {
  const value = (topic ?? '').trim()

  if (value.startsWith(agentPrefix)) return ['prompt']

  return inputNames[value] ?? []
}

export const maximumInputs = 10
export const inputNamePattern = /^[A-Za-z_][A-Za-z0-9_]{0,63}$/
