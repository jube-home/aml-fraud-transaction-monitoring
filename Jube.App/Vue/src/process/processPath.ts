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

import { explain, inputFromXmlElement, type Explanation } from './diagramExplain'
import type { ProcessActivity, ProcessInstanceDetail } from './instanceApi'

export type PathState = 'done' | 'current' | 'next'
export type PathKind = 'person' | 'automatic' | 'wait' | 'decision' | 'end' | 'other'

export interface PathBranch {
  flow: string | null
  target: string
}

export interface PathStep {
  id: string
  name: string
  state: PathState
  kind: PathKind
  documentation: string | null
  explanation: Explanation
  branches: PathBranch[]
}

interface ModelFlow {
  name: string | null
  target: string
}

interface ModelNode {
  id: string
  type: string
  name: string
  element: Element
  outgoing: ModelFlow[]
}

const maximumUpcoming = 3

const gateways = new Set([
  'exclusiveGateway',
  'parallelGateway',
  'inclusiveGateway',
  'eventBasedGateway',
])
const persons = new Set(['userTask', 'manualTask'])
const automatics = new Set([
  'serviceTask',
  'sendTask',
  'scriptTask',
  'businessRuleTask',
  'callActivity',
  'subProcess',
  'transaction',
])
const waits = new Set(['intermediateCatchEvent', 'receiveTask'])

function kindOf(type: string): PathKind {
  if (persons.has(type)) return 'person'
  if (automatics.has(type)) return 'automatic'
  if (waits.has(type)) return 'wait'
  if (gateways.has(type)) return 'decision'
  if (type === 'endEvent') return 'end'

  return 'other'
}

function parseModel(xml: string): Map<string, ModelNode> {
  const nodes = new Map<string, ModelNode>()

  if (xml.trim() === '') return nodes

  const document = new DOMParser().parseFromString(xml, 'text/xml')

  if (document.getElementsByTagName('parsererror').length > 0) return nodes

  const all = Array.from(document.getElementsByTagName('*'))
  const flows = new Map<string, ModelFlow[]>()

  for (const element of all) {
    if (element.localName !== 'sequenceFlow') continue

    const source = element.getAttribute('sourceRef') ?? ''
    const list = flows.get(source) ?? []

    list.push({
      name: element.getAttribute('name')?.trim() || null,
      target: element.getAttribute('targetRef') ?? '',
    })
    flows.set(source, list)
  }

  for (const element of all) {
    const id = element.getAttribute('id')
    const type = element.localName

    if (id === null || element.parentElement?.localName === 'definitions') continue

    if (kindOf(type) === 'other' && type !== 'startEvent' && type !== 'boundaryEvent') continue

    nodes.set(id, {
      id,
      type,
      name: element.getAttribute('name')?.trim() || id,
      element,
      outgoing: flows.get(id) ?? [],
    })
  }

  return nodes
}

function step(
  node: ModelNode,
  state: PathState,
  model: Map<string, ModelNode>,
  locale: string,
): PathStep {
  const input = inputFromXmlElement(node.element)

  const explanation = explain(
    {
      ...input,
      outgoing: node.outgoing.map((flow) => ({
        flow: flow.name,
        target: model.get(flow.target)?.name ?? flow.target,
      })),
    },
    locale,
  )

  return {
    id: node.id,
    name: node.name,
    state,
    kind: kindOf(node.type),
    documentation: explanation.instruction,
    explanation,
    branches: node.outgoing.map((flow) => ({
      flow: flow.name,
      target: model.get(flow.target)?.name ?? flow.target,
    })),
  }
}

function ordered(activities: ProcessActivity[]): ProcessActivity[] {
  return [...activities].sort((a, b) => (a.startTime ?? '').localeCompare(b.startTime ?? ''))
}

function upcoming(
  from: ModelNode,
  model: Map<string, ModelNode>,
  locale: string,
  seen: Set<string>,
): PathStep[] {
  const found: PathStep[] = []
  let cursor = from

  while (found.length < maximumUpcoming) {
    if (cursor.outgoing.length !== 1) break

    const next = model.get(cursor.outgoing[0]!.target)

    if (next === undefined || seen.has(next.id)) break

    seen.add(next.id)
    found.push(step(next, 'next', model, locale))

    if (kindOf(next.type) === 'decision' || next.type === 'endEvent') break

    cursor = next
  }

  return found
}

export function buildPath(
  xml: string | null,
  detail: ProcessInstanceDetail,
  locale: string,
): PathStep[] {
  const model = parseModel(xml ?? '')

  if (model.size === 0) return []

  const seen = new Set<string>()
  const live = detail.activities.filter((activity) => !activity.cancelled)

  const current = ordered(live.filter((activity) => activity.endTime === null))
    .map((activity) => model.get(activity.activityId))
    .filter((node): node is ModelNode => node !== undefined && node.type !== 'boundaryEvent')

  const currentIds = new Set(current.map((node) => node.id))

  const done = ordered(live.filter((activity) => activity.endTime !== null))
    .map((activity) => model.get(activity.activityId))
    .filter(
      (node): node is ModelNode =>
        node !== undefined &&
        !currentIds.has(node.id) &&
        node.type !== 'startEvent' &&
        node.type !== 'boundaryEvent' &&
        !gateways.has(node.type),
    )

  const steps: PathStep[] = []

  for (const node of done) {
    if (seen.has(node.id)) continue

    seen.add(node.id)
    steps.push(step(node, 'done', model, locale))
  }

  for (const node of current) {
    if (seen.has(node.id)) continue

    seen.add(node.id)
    steps.push(step(node, 'current', model, locale))
  }

  const lead = current[0]

  if (lead !== undefined) {
    if (kindOf(lead.type) === 'decision') return steps

    steps.push(...upcoming(lead, model, locale, seen))
  }

  return steps
}
