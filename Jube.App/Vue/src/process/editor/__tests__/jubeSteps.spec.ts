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

import { describe, expect, it } from 'vitest'
import { topicKeys } from '../../diagramExplain'
import {
  conditionFor,
  decodeChoice,
  encodeChoice,
  outcomeCondition,
  safeVariable,
  verdictCondition,
} from '../conditions'
import {
  agentTopic,
  needsErrorBoundary,
  stepChoices,
  stepInputSuggestions,
  stepSelection,
} from '../jubeSteps'

describe('jube steps', () => {
  it('offers exactly the topics the diagram explainer knows, without a second table', () => {
    expect(stepChoices().map((choice) => choice.topic)).toEqual(Object.keys(topicKeys))
    expect(stepChoices()[0]!.messageKey.startsWith('processDiagram.topics.')).toBe(true)
  })

  it('classifies a topic', () => {
    expect(stepSelection('jube.case.close').kind).toBe('known')
    expect(stepSelection('jube.agent.Triage')).toEqual({
      kind: 'agent',
      topic: 'jube.agent.Triage',
      agentName: 'Triage',
    })
    expect(stepSelection('jube.step.sql').kind).toBe('other')
    expect(stepSelection('').kind).toBe('none')
    expect(stepSelection(null).kind).toBe('none')
  })

  it('builds an agent topic only from a name the guard accepts', () => {
    expect(agentTopic(' Triage ')).toBe('jube.agent.Triage')
    expect(agentTopic('bad name')).toBeNull()
    expect(agentTopic('')).toBeNull()
  })

  it('knows which topics need an error path', () => {
    expect(needsErrorBoundary('jube.case.close')).toBe(true)
    expect(needsErrorBoundary('jube.agent.Triage')).toBe(true)
    expect(needsErrorBoundary('jube.decision.apply')).toBe(true)
    expect(needsErrorBoundary('jube.notify.email')).toBe(false)
    expect(needsErrorBoundary('')).toBe(false)
  })

  it('suggests the named inputs the executors read', () => {
    expect(stepInputSuggestions('jube.agent.Triage')).toEqual(['prompt'])
    expect(stepInputSuggestions('jube.notify.email')).toEqual(['to', 'subject', 'body'])
    expect(stepInputSuggestions('jube.case.close')).toEqual([])
  })
})

describe('gateway conditions', () => {
  it('writes the outcome condition the guide documents', () => {
    expect(outcomeCondition('review', 'reject')).toBe(
      "not empty review_outcome and review_outcome eq 'reject'",
    )
  })

  it('makes a task id safe to use as a variable name', () => {
    expect(safeVariable('Activity-1.a')).toBe('Activity_1_a')
    expect(outcomeCondition('Activity-1', 'ok')).toContain('Activity_1_outcome')
  })

  it('writes the verdict condition the platform library uses, prefixed with the agent step id', () => {
    expect(verdictCondition('assess', 'CRITICAL')).toBe(
      "not empty assess_verdict and assess_verdict eq 'CRITICAL'",
    )
    expect(verdictCondition('Activity-1', 'OK')).toContain('Activity_1_verdict')
  })

  it('carries a choice through a select value and back', () => {
    const outcome = { kind: 'outcome', taskId: 'review', key: 'approve' } as const
    const verdict = { kind: 'verdict', stepId: 'assess', verdict: 'OK' } as const

    expect(decodeChoice(encodeChoice(outcome))).toEqual(outcome)
    expect(decodeChoice(encodeChoice(verdict))).toEqual(verdict)
    expect(decodeChoice('')).toBeNull()
    expect(conditionFor(outcome)).toBe(outcomeCondition('review', 'approve'))
  })
})
