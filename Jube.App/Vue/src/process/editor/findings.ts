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

import type { GuardFinding } from '../processApi'
import { conditionProblem } from './conditionGrammar'
import { hasTemplateDelimiter } from './delimiters'
import { needsErrorBoundary } from './jubeSteps'
import { llmPromptTool, missing } from './promptTokens'
import { toolTopic } from './toolSteps'
import {
  hasErrorBoundary,
  kindOf,
  outgoingFlows,
  processBoOf,
  readAttr,
  readCalled,
  readCondition,
  readDefaultFlowId,
  readDocumentation,
  readInputs,
  readMessageName,
  readName,
  readOutputs,
  readStep,
  readTimer,
  type ElementLike,
} from './moddleAccess'

export interface EditorFinding {
  id: string
  source: 'guard' | 'local'
  code: string
  isWarning: boolean
  elementId: string | null
  message: string | null
  params: Record<string, string>
}

const elementCodes = new Set([
  'UserTaskNeedsInstruction',
  'ErrorBoundaryRequired',
  'ProcessNeedsPurpose',
  'StepNeedsDocumentation',
  'GatewayNeedsDocumentation',
  'TimerNeedsDocumentation',
  'EndEventNeedsOutcome',
  'GatewayFlowNeedsName',
  'ToolNotAllowed',
  'ToolInputUnknown',
  'ToolInputMissing',
  'ToolInputDuplicate',
  'ToolOutputNotAllowed',
])

export function elementIdFromMessage(code: string, message: string): string | null {
  if (!elementCodes.has(code)) return null

  const match = /'([^']+)'/.exec(message)

  return match === null ? null : match[1]!
}

export function mapFindings(
  findings: GuardFinding[],
  exists: (id: string) => boolean,
): EditorFinding[] {
  return findings.map((finding, index) => {
    const candidate = elementIdFromMessage(finding.code, finding.message)

    return {
      id: `guard-${index}-${finding.code}`,
      source: 'guard',
      code: finding.code,
      isWarning: finding.isWarning === true,
      elementId: candidate !== null && exists(candidate) ? candidate : null,
      message: finding.message,
      params: {},
    }
  })
}

function local(code: string, element: ElementLike, isWarning: boolean): EditorFinding {
  const name = readName(element)

  return {
    id: `local-${code}-${element.id}`,
    source: 'local',
    code,
    isWarning,
    elementId: element.id,
    message: null,
    params: { name: name === '' ? element.id : name },
  }
}

function eventKind(element: ElementLike): string {
  const definitions = element.businessObject.eventDefinitions

  const first = Array.isArray(definitions)
    ? (definitions[0] as { $type?: string } | undefined)
    : undefined

  return (first?.$type ?? '').replace(/^bpmn:|EventDefinition$/g, '')
}

function holdsDelimiter(element: ElementLike): boolean {
  const values = [readName(element), readDocumentation(element)]

  if (kindOf(element) === 'SequenceFlow') values.push(readCondition(element))

  if (kindOf(element) === 'ServiceTask')
    values.push(...[...readInputs(element), ...readOutputs(element)].map((row) => row.value))

  return values.some(hasTemplateDelimiter)
}

const decisionPattern = /^[A-Za-z][A-Za-z0-9_-]{0,63}$/

export function lintElements(elements: ElementLike[]): EditorFinding[] {
  const found: EditorFinding[] = []

  for (const element of elements) {
    if (holdsDelimiter(element)) found.push(local('DelimiterNotAllowed', element, false))

    switch (kindOf(element)) {
      case 'Process': {
        const days = Number(readAttr(element.businessObject, 'historyTimeToLive'))

        if (!Number.isInteger(days) || days < 1 || days > 3650)
          found.push(local('HistoryTimeToLiveRequired', element, false))

        if (readDocumentation(element).trim() === '')
          found.push(local('ProcessNeedsPurpose', element, true))

        break
      }
      case 'UserTask':
        if (readDocumentation(element).trim() === '')
          found.push(local('UserTaskNeedsInstruction', element, true))

        if (readAttr(element.businessObject, 'candidateGroups').trim() === '') {
          found.push(local('UserTaskNeedsWho', element, true))
        }

        break
      case 'ServiceTask': {
        const topic = readStep(element)

        if (topic === toolTopic(llmPromptTool)) {
          const inputs = readInputs(element)
          const prompt = inputs.find((input) => input.name === 'prompt')?.value ?? ''
          const unknown = missing(
            prompt,
            inputs.map((input) => input.name),
          )

          if (unknown.length > 0) {
            const finding = local('PromptTokenUnknown', element, false)

            finding.params.tokens = unknown.map((name) => `[@${name}@]`).join(', ')
            found.push(finding)
          }
        }

        if (!/^jube\.[a-z]+\.[A-Za-z0-9_.-]+$/.test(topic)) {
          found.push(local('ServiceTaskNotAllowed', element, false))
        } else if (needsErrorBoundary(topic) && !hasErrorBoundary(element)) {
          found.push(local('ErrorBoundaryRequired', element, false))
        }

        if (readDocumentation(element).trim() === '')
          found.push(local('StepNeedsDocumentation', element, true))

        break
      }
      case 'BusinessRuleTask':
        if (!decisionPattern.test(readAttr(element.businessObject, 'decisionRef'))) {
          found.push(local('DecisionTaskNotAllowed', element, false))
        }

        break
      case 'CallActivity':
        if (readCalled(element) === '') found.push(local('CalledElementNotAllowed', element, false))

        break
      case 'IntermediateCatchEvent':
      case 'BoundaryEvent':
      case 'StartEvent':
        if (eventKind(element) === 'Timer' && readTimer(element) === '')
          found.push(local('TimerNeedsDuration', element, false))

        if (eventKind(element) === 'Timer' && readDocumentation(element).trim() === '') {
          found.push(local('TimerNeedsDocumentation', element, true))
        }

        if (eventKind(element) === 'Message' && readMessageName(element) === '') {
          found.push(local('MessageNeedsName', element, true))
        }

        break
      case 'EndEvent':
        if (readName(element).trim() === '' && readDocumentation(element).trim() === '') {
          found.push(local('EndEventNeedsOutcome', element, true))
        }

        break
      case 'SequenceFlow': {
        const condition = readCondition(element)
        const problem = condition === '' ? null : conditionProblem(condition)

        if (problem !== null && !hasTemplateDelimiter(condition))
          found.push(local(problem, element, false))

        const source =
          (element.businessObject.sourceRef as { $type?: string } | undefined)?.$type ?? ''

        if (/Exclusive|Inclusive/.test(source) && readName(element).trim() === '') {
          found.push(local('GatewayFlowNeedsName', element, true))
        }

        break
      }
      case 'EventBasedGateway':
        if (readDocumentation(element).trim() === '')
          found.push(local('GatewayNeedsDocumentation', element, true))

        break
      case 'ExclusiveGateway': {
        if (readDocumentation(element).trim() === '')
          found.push(local('GatewayNeedsDocumentation', element, true))

        const flows = outgoingFlows(element)
        const fallback = readDefaultFlowId(element)

        if (
          flows.some((flow) => readCondition(flow) === '' && flow.id !== fallback) &&
          flows.length > 1
        ) {
          found.push(local('GatewayFlowNeedsCondition', element, true))
        }

        break
      }
    }
  }

  return found
}

export function orderFindings(findings: EditorFinding[]): EditorFinding[] {
  return [...findings].sort((a, b) => Number(a.isWarning) - Number(b.isWarning))
}

export function processElementOf(root: ElementLike): ElementLike | null {
  const process = processBoOf(root)

  return process === undefined ? null : { id: process.id ?? root.id, businessObject: process }
}
