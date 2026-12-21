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

import { formatIsoDuration, topicKeys } from '../diagramExplain'
import { llmPromptTool } from './promptTokens'
import { toolNameOf, toolSentence } from './toolSteps'
import type { ProcessTool } from '../toolApi'
import {
  outgoingFlows,
  readCondition,
  readDefaultFlowId,
  readDocumentation,
  readInputs,
  readName,
  readOutputs,
  readStep,
  readTimer,
  writeDocumentation,
  writeName,
  type ElementLike,
  type Services,
} from './moddleAccess'
import { comparisonOf } from './conditionGrammar'

export interface PurposeParts {
  purpose: string
  startsWhen: string
  produces: string
  owner: string
}

export type Translate = (key: string, params?: Record<string, string | number>) => string

const labels: [keyof PurposeParts, string][] = [
  ['purpose', 'Purpose:'],
  ['startsWhen', 'Starts when:'],
  ['produces', 'Produces:'],
  ['owner', 'Owner:'],
]

export function parsePurpose(text: string): PurposeParts {
  const parts: PurposeParts = { purpose: '', startsWhen: '', produces: '', owner: '' }
  let current: keyof PurposeParts = 'purpose'
  let seenLabel = false

  for (const line of text.split(/\r?\n/)) {
    const label = labels.find(([, prefix]) =>
      line.trim().toLocaleLowerCase().startsWith(prefix.toLocaleLowerCase()),
    )

    if (label !== undefined) {
      current = label[0]
      seenLabel = true
      parts[current] = line.trim().slice(label[1].length).trim()

      continue
    }

    if (line.trim() === '') continue

    parts[current] = parts[current] === '' ? line.trim() : `${parts[current]} ${line.trim()}`

    if (!seenLabel) current = 'purpose'
  }

  return parts
}

export function composePurpose(parts: PurposeParts): string {
  return labels
    .filter(([key]) => parts[key].trim() !== '')
    .map(([key, prefix]) => `${prefix} ${parts[key].trim()}`)
    .join('\n')
}

function capitalise(text: string): string {
  return text.charAt(0).toLocaleUpperCase() + text.slice(1)
}

function summariseCondition(condition: string): string {
  const match = comparisonOf(condition)

  if (match !== null) return `${match.variable.replace(/_/g, ' ')} is ${match.value}`

  return condition.trim()
}

export function flowNameFor(flow: ElementLike, gateway: ElementLike, t: Translate): string {
  const condition = readCondition(flow)

  if (condition !== '') return capitalise(summariseCondition(condition))

  return readDefaultFlowId(gateway) === flow.id ? t('editor.docs.otherwise') : ''
}

function timerKind(element: ElementLike): boolean {
  const definitions = element.businessObject.eventDefinitions

  return (
    Array.isArray(definitions) &&
    definitions.some(
      (definition) => (definition as { $type?: string }).$type === 'bpmn:TimerEventDefinition',
    )
  )
}

export function stepSentence(element: ElementLike, tools: ProcessTool[], t: Translate): string {
  const topic = readStep(element)
  const toolName = toolNameOf(topic)

  if (toolName === llmPromptTool) {
    const prompt = (readInputs(element).find((input) => input.name === 'prompt')?.value ?? '')
      .replace(/\s+/g, ' ')
      .trim()

    return prompt === ''
      ? t('editor.docs.llmSentencePlain')
      : t('editor.docs.llmSentence', {
          prompt: prompt.length > 120 ? `${prompt.slice(0, 120)}…` : prompt,
        })
  }

  if (toolName !== null) {
    const tool = tools.find((candidate) => candidate.name === toolName)

    if (tool === undefined) return ''

    const output = readOutputs(element)[0]?.name ?? ''

    return toolSentence(tool, readInputs(element), output)
  }

  const known = topicKeys[topic]

  if (known !== undefined) return `${capitalise(t(`processDiagram.topics.${known}`))}.`

  if (topic.startsWith('jube.agent.') && topic.length > 'jube.agent.'.length) {
    return t('editor.docs.agentSentence', { name: topic.slice('jube.agent.'.length) })
  }

  return ''
}

export function gatewaySentence(element: ElementLike, t: Translate): string {
  const names = outgoingFlows(element)
    .map((flow) => readName(flow))
    .filter((name) => name !== '')

  const question = readName(element)

  if (names.length === 0)
    return question === '' ? '' : t('editor.docs.gatewayQuestion', { question })

  return t('editor.docs.gatewayWays', { ways: names.join('; ') })
}

export function timerSentence(element: ElementLike, locale: string, t: Translate): string {
  const duration = formatIsoDuration(readTimer(element), locale)

  return duration === null ? t('editor.docs.timerPlain') : t('editor.docs.timer', { duration })
}

export function endSentence(element: ElementLike, t: Translate): string {
  const incoming = readName(element)

  return incoming === '' ? t('editor.docs.end') : incoming
}

function kindName(element: ElementLike): string {
  return (element.businessObject.$type ?? '').replace(/^bpmn:/, '')
}

export interface DocumentOptions {
  services: Services
  elements: ElementLike[]
  tools: ProcessTool[]
  locale: string
  t: Translate
}

export function documentEverything(options: DocumentOptions): number {
  const { services, elements, tools, locale, t } = options
  let changed = 0

  for (const element of elements) {
    const kind = kindName(element)
    const documented = readDocumentation(element).trim() !== ''

    if (kind === 'ServiceTask' && !documented) {
      const sentence = stepSentence(element, tools, t)

      if (sentence !== '') {
        writeDocumentation(services, element, sentence)
        changed++
      }
    } else if (['ExclusiveGateway', 'InclusiveGateway', 'EventBasedGateway'].includes(kind)) {
      if (kind !== 'EventBasedGateway') {
        for (const flow of outgoingFlows(element)) {
          if (readName(flow) !== '') continue

          const name = flowNameFor(flow, element, t)

          if (name !== '') {
            writeName(services, flow, name)
            changed++
          }
        }
      }

      if (!documented) {
        const sentence = gatewaySentence(element, t)

        if (sentence !== '') {
          writeDocumentation(services, element, sentence)
          changed++
        }
      }
    } else if (
      ['StartEvent', 'IntermediateCatchEvent', 'BoundaryEvent'].includes(kind) &&
      timerKind(element)
    ) {
      if (!documented) {
        writeDocumentation(services, element, timerSentence(element, locale, t))
        changed++
      }
    } else if (kind === 'EndEvent' && !documented && readName(element) === '') {
      writeDocumentation(services, element, endSentence(element, t))
      changed++
    }
  }

  return changed
}
