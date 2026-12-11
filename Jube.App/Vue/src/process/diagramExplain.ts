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

export interface Message {
  key: string
  params?: Record<string, string | number | Message>
}

export interface NextStep {
  flow: string | null
  target: string | null
}

export interface Explanation {
  kind: Message
  instruction: string | null
  who: Message | null
  due: Message | null
  next: NextStep[]
}

export interface ElementInput {
  type: string
  name: string | null
  documentation: string | null
  properties: Record<string, string>
  topic: string | null
  candidateGroups: string | null
  assignee: string | null
  eventKind: string | null
  timer: string | null
  messageName: string | null
  calledElement: string | null
  outgoing: NextStep[]
}

export type ElementState = 'pending' | 'waiting' | 'done' | 'failed' | 'skipped'

export interface ElementDetail {
  state: ElementState
  waitingKind?: 'role' | 'person' | 'timer' | 'message' | null
  waitingName?: string | null
  since?: string | null
  due?: string | null
  overdue?: boolean
  endedAt?: string | null
  failure?: string | null
  attempts?: number | null
  stepStatus?: number | null
  errorCode?: string | null
  instruction?: string | null
}

const explainable = /(Task|Event|Gateway|CallActivity|SubProcess|Transaction)$/

export function isExplainable(type: string): boolean {
  return explainable.test(type)
}

export const topicKeys: Record<string, string> = {
  'jube.approval.approve': 'approvalApprove',
  'jube.approval.reject': 'approvalReject',
  'jube.decision.apply': 'decisionApply',
  'jube.decision.reject': 'decisionReject',
  'jube.decision.expire': 'decisionExpire',
  'jube.case.add-note': 'caseAddNote',
  'jube.case.close': 'caseClose',
  'jube.case.set-status': 'caseSetStatus',
  'jube.case.assign': 'caseAssign',
  'jube.case.run-macro': 'caseRunMacro',
  'jube.case.check-checklist-item': 'caseCheckChecklistItem',
  'jube.case.release-hold': 'caseReleaseHold',
  'jube.case.refuse-hold': 'caseRefuseHold',
  'jube.notify.email': 'notifyEmail',
  'jube.notify.sms': 'notifySms',
  'jube.notify.fax': 'notifyFax',
  'jube.notify.http': 'notifyHttp',
}

export function topicMessage(topic: string): Message {
  const known = topicKeys[topic]

  if (known) return { key: `processDiagram.topics.${known}` }

  if (topic === 'jube.tool.LlmPrompt') return { key: 'processDiagram.topics.llmPrompt' }

  if (topic.startsWith('jube.agent.') && topic.length > 'jube.agent.'.length) {
    return {
      key: 'processDiagram.topics.agent',
      params: { name: topic.slice('jube.agent.'.length) },
    }
  }

  return { key: 'processDiagram.topics.unknown', params: { topic } }
}

const durationPattern =
  /^P(?:(\d+)Y)?(?:(\d+)M)?(?:(\d+)W)?(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$/

const durationUnits = ['year', 'month', 'week', 'day', 'hour', 'minute', 'second']

export function formatIsoDuration(iso: string | null | undefined, locale: string): string | null {
  const match = durationPattern.exec((iso ?? '').trim())

  if (match === null) return null

  const parts = durationUnits.flatMap((unit, index) => {
    const value = match[index + 1]

    return value === undefined || Number(value) === 0
      ? []
      : [
          new Intl.NumberFormat(locale, { style: 'unit', unit, unitDisplay: 'long' }).format(
            Number(value),
          ),
        ]
  })

  return parts.length === 0 ? null : parts.join(' ')
}

function timerMessage(prefix: string, timer: string | null, locale: string): Message {
  if (timer === null || timer.trim() === '')
    return { key: `processDiagram.kinds.${prefix}TimerPlain` }

  const duration = formatIsoDuration(timer, locale)

  return duration === null
    ? { key: `processDiagram.kinds.${prefix}TimerOther`, params: { value: timer.trim() } }
    : { key: `processDiagram.kinds.${prefix}Timer`, params: { duration, iso: timer.trim() } }
}

function named(key: string, plain: string, name: string | null): Message {
  return name === null || name.trim() === ''
    ? { key: `processDiagram.kinds.${plain}` }
    : { key: `processDiagram.kinds.${key}`, params: { name: name.trim() } }
}

function automatic(input: ElementInput, fallback: string): Message {
  return input.topic === null || input.topic.trim() === ''
    ? { key: `processDiagram.kinds.${fallback}` }
    : {
        key: 'processDiagram.kinds.automatic',
        params: { action: topicMessage(input.topic.trim()) },
      }
}

function kindOf(input: ElementInput, locale: string): Message {
  const type = input.type.replace(/^bpmn:/, '')

  switch (type) {
    case 'StartEvent':
      return input.eventKind === 'message'
        ? named('startMessage', 'start', input.messageName)
        : input.eventKind === 'timer'
          ? timerMessage('start', input.timer, locale)
          : { key: 'processDiagram.kinds.start' }
    case 'EndEvent':
      return named('endNamed', 'end', input.name)
    case 'UserTask':
    case 'ManualTask':
      return { key: 'processDiagram.kinds.userTask' }
    case 'ServiceTask':
    case 'SendTask':
    case 'ScriptTask':
      return automatic(input, 'automaticPlain')
    case 'BusinessRuleTask':
      return automatic(input, 'businessRule')
    case 'ReceiveTask':
      return named('catchMessage', 'catchMessagePlain', input.messageName)
    case 'CallActivity':
      return named('callActivity', 'callActivityPlain', input.calledElement)
    case 'SubProcess':
    case 'Transaction':
    case 'AdHocSubProcess':
      return { key: 'processDiagram.kinds.subProcess' }
    case 'IntermediateCatchEvent':
      return input.eventKind === 'timer'
        ? timerMessage('catch', input.timer, locale)
        : input.eventKind === 'message'
          ? named('catchMessage', 'catchMessagePlain', input.messageName)
          : input.eventKind === 'signal'
            ? named('catchSignal', 'catchSignalPlain', input.messageName)
            : { key: 'processDiagram.kinds.catchOther' }
    case 'IntermediateThrowEvent':
      return { key: 'processDiagram.kinds.throw' }
    case 'BoundaryEvent':
      return input.eventKind === 'timer'
        ? timerMessage('boundary', input.timer, locale)
        : input.eventKind === 'message'
          ? named('boundaryMessage', 'boundaryMessagePlain', input.messageName)
          : input.eventKind === 'error'
            ? { key: 'processDiagram.kinds.boundaryError' }
            : { key: 'processDiagram.kinds.boundary' }
    case 'ExclusiveGateway':
      return { key: 'processDiagram.kinds.exclusiveGateway' }
    case 'ParallelGateway':
      return { key: 'processDiagram.kinds.parallelGateway' }
    case 'InclusiveGateway':
      return { key: 'processDiagram.kinds.inclusiveGateway' }
    case 'EventBasedGateway':
      return { key: 'processDiagram.kinds.eventBasedGateway' }
    default:
      return { key: 'processDiagram.kinds.other', params: { type } }
  }
}

function whoOf(input: ElementInput): Message | null {
  const type = input.type.replace(/^bpmn:/, '')

  if (type !== 'UserTask' && type !== 'ManualTask') return null

  if (input.assignee !== null && input.assignee.trim() !== '') {
    return { key: 'processDiagram.who.assignee', params: { name: input.assignee.trim() } }
  }

  const groups = (input.candidateGroups ?? '')
    .split(',')
    .map((group) => group.trim())
    .filter((group) => group !== '')

  if (groups.length === 0) return null

  return groups.length === 1
    ? { key: 'processDiagram.who.group', params: { name: groups[0] ?? '' } }
    : { key: 'processDiagram.who.groups', params: { names: groups.join(', ') } }
}

function dueOf(input: ElementInput, locale: string): Message | null {
  const working = formatIsoDuration(input.properties['jube.dueBusiness'], locale)

  if (working !== null) return { key: 'processDiagram.dueWorking', params: { duration: working } }

  const duration = formatIsoDuration(input.properties['jube.due'], locale)

  return duration === null ? null : { key: 'processDiagram.due', params: { duration } }
}

export function explain(input: ElementInput, locale: string): Explanation {
  const documentation = input.documentation?.trim() ?? ''

  return {
    kind: kindOf(input, locale),
    instruction: documentation === '' ? null : documentation,
    who: whoOf(input),
    due: dueOf(input, locale),
    next: input.outgoing,
  }
}

interface Node {
  $type?: string
  $attrs?: Record<string, string>
  $children?: Node[]
  id?: string
  name?: string
  value?: string
  body?: string
  text?: string
  documentation?: Node[]
  extensionElements?: { values?: Node[] }
  values?: Node[]
  eventDefinitions?: Node[]
  messageRef?: Node
  signalRef?: Node
  signalName?: string
  timeDuration?: Node
  timeDate?: Node
  timeCycle?: Node
  outgoing?: Node[]
  targetRef?: Node
  calledElement?: string
  candidateGroups?: string
  assignee?: string
  topic?: string
}

export interface DiagramElement {
  businessObject?: Node
  outgoing?: { businessObject?: Node }[]
}

function attribute(node: Node, name: string): string | null {
  const direct = (node as Record<string, unknown>)[name]

  if (typeof direct === 'string') return direct

  const raw = node.$attrs?.[`camunda:${name}`] ?? node.$attrs?.[name]

  return typeof raw === 'string' ? raw : null
}

function collectProperties(node: Node | undefined, found: Record<string, string>): void {
  if (node === undefined) return

  const name = attribute(node, 'name')
  const value = attribute(node, 'value')

  if (name !== null && value !== null && /propert/i.test(node.$type ?? '')) found[name] = value

  for (const child of [...(node.values ?? []), ...(node.$children ?? [])])
    collectProperties(child, found)
}

function expression(node: Node | undefined): string | null {
  const text = node?.body ?? node?.text

  return typeof text === 'string' ? text : null
}

export function inputFromElement(element: DiagramElement): ElementInput {
  const bo: Node = element.businessObject ?? {}
  const properties: Record<string, string> = {}

  for (const value of bo.extensionElements?.values ?? []) collectProperties(value, properties)

  const definition = bo.eventDefinitions?.[0]
  const definitionType = definition?.$type ?? ''

  const eventKind = /Timer/.test(definitionType)
    ? 'timer'
    : /Message/.test(definitionType)
      ? 'message'
      : /Signal/.test(definitionType)
        ? 'signal'
        : /Error/.test(definitionType)
          ? 'error'
          : definition === undefined
            ? null
            : 'other'

  const timer =
    expression(definition?.timeDuration) ??
    expression(definition?.timeDate) ??
    expression(definition?.timeCycle)

  const flows =
    element.outgoing
      ?.map((connection) => connection.businessObject)
      .filter((flow): flow is Node => flow !== undefined) ??
    bo.outgoing ??
    []

  return {
    type: bo.$type ?? '',
    name: bo.name ?? null,
    documentation: bo.documentation?.[0]?.text ?? null,
    properties,
    topic: attribute(bo, 'topic'),
    candidateGroups: attribute(bo, 'candidateGroups'),
    assignee: attribute(bo, 'assignee'),
    eventKind,
    timer,
    messageName:
      definition?.messageRef?.name ?? bo.messageRef?.name ?? definition?.signalRef?.name ?? null,
    calledElement: attribute(bo, 'calledElement'),
    outgoing: flows.map((flow) => ({
      flow: flow.name?.trim() ? flow.name.trim() : null,
      target: flow.targetRef?.name ?? flow.targetRef?.id ?? null,
    })),
  }
}

function xmlAttribute(element: Element, name: string): string | null {
  return element.getAttribute(`camunda:${name}`) ?? element.getAttribute(name)
}

function childElements(element: Element): Element[] {
  return Array.from(element.children)
}

function referencedName(element: Element, reference: string | null): string | null {
  if (reference === null) return null

  const found = Array.from(element.ownerDocument.getElementsByTagName('*')).find(
    (candidate) =>
      (candidate.localName === 'message' || candidate.localName === 'signal') &&
      candidate.getAttribute('id') === reference,
  )

  return found?.getAttribute('name') ?? null
}

export function inputFromXmlElement(element: Element): ElementInput {
  const properties: Record<string, string> = {}

  for (const child of childElements(element)) {
    if (child.localName !== 'extensionElements') continue

    for (const property of Array.from(child.getElementsByTagName('*'))) {
      const name = property.getAttribute('name')
      const value = property.getAttribute('value')

      if (property.localName === 'property' && name !== null && value !== null)
        properties[name] = value
    }
  }

  const definition = childElements(element).find((child) =>
    child.localName.endsWith('EventDefinition'),
  )
  const definitionType = definition?.localName ?? ''

  const eventKind = /timer/i.test(definitionType)
    ? 'timer'
    : /message/i.test(definitionType)
      ? 'message'
      : /signal/i.test(definitionType)
        ? 'signal'
        : /error/i.test(definitionType)
          ? 'error'
          : definition === undefined
            ? null
            : 'other'

  const timerNode =
    definition === undefined
      ? undefined
      : childElements(definition).find((child) => child.localName.startsWith('time'))
  const documentation =
    childElements(element).find((child) => child.localName === 'documentation')?.textContent ?? null
  const type = `bpmn:${element.localName.charAt(0).toUpperCase()}${element.localName.slice(1)}`

  return {
    type,
    name: element.getAttribute('name'),
    documentation,
    properties,
    topic: xmlAttribute(element, 'topic'),
    candidateGroups: xmlAttribute(element, 'candidateGroups'),
    assignee: xmlAttribute(element, 'assignee'),
    eventKind,
    timer: timerNode?.textContent?.trim() ?? null,
    messageName: referencedName(
      element,
      definition?.getAttribute('messageRef') ?? definition?.getAttribute('signalRef') ?? null,
    ),
    calledElement: xmlAttribute(element, 'calledElement'),
    outgoing: [],
  }
}
