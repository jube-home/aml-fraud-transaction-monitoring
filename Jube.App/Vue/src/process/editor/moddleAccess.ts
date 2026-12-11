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

export interface Bo {
  $type: string
  $parent?: Bo
  $attrs?: Record<string, string>
  id?: string
  name?: string
  get?: (name: string) => unknown
  set?: (name: string, value: unknown) => void

  [key: string]: unknown
}

export interface ElementLike {
  id: string
  type?: string
  businessObject: Bo
  host?: ElementLike
  attachers?: ElementLike[]
  labelTarget?: unknown
  outgoing?: ElementLike[]
  x?: number
  y?: number
  width?: number
  height?: number
}

export interface Modeling {
  updateProperties: (element: ElementLike, properties: Record<string, unknown>) => void
  updateModdleProperties: (
    element: ElementLike,
    moddleElement: Bo,
    properties: Record<string, unknown>,
  ) => void
  createShape?: (
    shape: unknown,
    position: { x: number; y: number },
    target: ElementLike,
    hints?: unknown,
  ) => unknown
}

export interface Services {
  modeling: Modeling
  bpmnFactory: { create: (type: string, attributes?: Record<string, unknown>) => Bo }
  elementFactory?: { createShape: (attributes: Record<string, unknown>) => unknown }
}

export interface NameValue {
  name: string
  value: string
  variable?: string
}

function nameValueOf(parameter: Bo): NameValue {
  const bo = parameter as Bo & { get?: (name: string) => unknown }
  const variable = text(bo.get?.('jube:variable'))
  const read = { name: text(parameter.name), value: text(parameter.value) }

  return variable === '' ? read : { ...read, variable }
}

function parameterProperties(row: NameValue): Record<string, unknown> {
  const variable = row.variable ?? ''

  return variable === ''
    ? { name: row.name.trim(), value: row.value }
    : { name: row.name.trim(), 'jube:variable': variable }
}

export type BoundaryKind = 'error' | 'timer' | 'message'

export function kindOf(element: ElementLike | null | undefined): string {
  return (element?.businessObject.$type ?? '').replace(/^bpmn:/, '')
}

function text(value: unknown): string {
  return typeof value === 'string' ? value : ''
}

function listOf(value: unknown): Bo[] {
  return Array.isArray(value) ? (value as Bo[]) : []
}

export function readAttr(bo: Bo, name: string): string {
  const direct = bo.get?.(`camunda:${name}`)

  if (typeof direct === 'string') return direct

  return text(bo.$attrs?.[`camunda:${name}`])
}

export function writeAttrs(
  services: Services,
  element: ElementLike,
  attributes: Record<string, string | null>,
): void {
  const properties: Record<string, unknown> = {}

  for (const [name, value] of Object.entries(attributes)) {
    properties[`camunda:${name}`] = value === null || value === '' ? undefined : value
  }

  services.modeling.updateProperties(element, properties)
}

export function readName(element: ElementLike): string {
  return text(element.businessObject.name)
}

export function writeName(services: Services, element: ElementLike, name: string): void {
  services.modeling.updateProperties(element, {
    name: name.trim() === '' ? undefined : name.trim(),
  })
}

export function readDocumentation(element: ElementLike): string {
  return text(listOf(element.businessObject.documentation)[0]?.text)
}

export function writeDocumentation(services: Services, element: ElementLike, value: string): void {
  const trimmed = value.trim()

  if (trimmed === '') {
    services.modeling.updateProperties(element, { documentation: [] })

    return
  }

  const documentation = services.bpmnFactory.create('bpmn:Documentation', { text: trimmed })
  documentation.$parent = element.businessObject

  services.modeling.updateProperties(element, { documentation: [documentation] })
}

function extensionOf(element: ElementLike): Bo | undefined {
  return element.businessObject.extensionElements as Bo | undefined
}

function childOf(element: ElementLike, type: string): Bo | undefined {
  return listOf(extensionOf(element)?.values).find((value) => value.$type === type)
}

function ensureChild(
  services: Services,
  element: ElementLike,
  type: string,
  initial: Record<string, unknown>,
): Bo {
  let extension = extensionOf(element)

  if (extension === undefined) {
    extension = services.bpmnFactory.create('bpmn:ExtensionElements', { values: [] })
    extension.$parent = element.businessObject
    services.modeling.updateProperties(element, { extensionElements: extension })
  }

  const existing = listOf(extension.values).find((value) => value.$type === type)

  if (existing !== undefined) return existing

  const created = services.bpmnFactory.create(type, initial)
  created.$parent = extension
  services.modeling.updateModdleProperties(element, extension, {
    values: [...listOf(extension.values), created],
  })

  return created
}

function dropChild(services: Services, element: ElementLike, child: Bo): void {
  const extension = extensionOf(element)

  if (extension === undefined) return

  const remaining = listOf(extension.values).filter((value) => value !== child)

  if (remaining.length === 0) {
    services.modeling.updateProperties(element, { extensionElements: undefined })
  } else {
    services.modeling.updateModdleProperties(element, extension, { values: remaining })
  }
}

export function readProperties(element: ElementLike): Record<string, string> {
  const found: Record<string, string> = {}

  for (const property of listOf(childOf(element, 'camunda:Properties')?.values)) {
    const name = text(property.name)

    if (name !== '') found[name] = text(property.value)
  }

  return found
}

export function writeProperties(
  services: Services,
  element: ElementLike,
  updates: Record<string, string | null>,
): void {
  const existing = childOf(element, 'camunda:Properties')

  if (
    existing === undefined &&
    Object.values(updates).every((value) => value === null || value === '')
  )
    return

  const container = existing ?? ensureChild(services, element, 'camunda:Properties', { values: [] })
  let values = listOf(container.values)

  for (const [name, value] of Object.entries(updates)) {
    const current = values.find((property) => property.name === name)

    if (value === null || value === '') {
      values = values.filter((property) => property.name !== name)
    } else if (current === undefined) {
      const created = services.bpmnFactory.create('camunda:Property', { name, value })
      created.$parent = container
      values = [...values, created]
    } else if (current.value !== value) {
      const replacement = services.bpmnFactory.create('camunda:Property', { name, value })
      replacement.$parent = container
      values = values.map((property) => (property === current ? replacement : property))
    }
  }

  if (values.length === 0) {
    dropChild(services, element, container)
  } else {
    services.modeling.updateModdleProperties(element, container, { values })
  }
}

export function readInputs(element: ElementLike): NameValue[] {
  return listOf(childOf(element, 'camunda:InputOutput')?.inputParameters).map(nameValueOf)
}

export function writeInputs(services: Services, element: ElementLike, rows: NameValue[]): void {
  const existing = childOf(element, 'camunda:InputOutput')
  const usable = rows.filter((row) => row.name.trim() !== '')

  if (existing === undefined && usable.length === 0) return

  const container =
    existing ?? ensureChild(services, element, 'camunda:InputOutput', { inputParameters: [] })

  if (usable.length === 0 && listOf(container.outputParameters).length === 0) {
    dropChild(services, element, container)

    return
  }

  const parameters = usable.map((row) => {
    const parameter = services.bpmnFactory.create(
      'camunda:InputParameter',
      parameterProperties(row),
    )
    parameter.$parent = container

    return parameter
  })

  services.modeling.updateModdleProperties(element, container, { inputParameters: parameters })
}

export function readOutputs(element: ElementLike): NameValue[] {
  return listOf(childOf(element, 'camunda:InputOutput')?.outputParameters).map(nameValueOf)
}

export function writeOutputs(services: Services, element: ElementLike, rows: NameValue[]): void {
  const existing = childOf(element, 'camunda:InputOutput')
  const usable = rows.filter((row) => row.name.trim() !== '')

  if (existing === undefined && usable.length === 0) return

  const container =
    existing ??
    ensureChild(services, element, 'camunda:InputOutput', {
      inputParameters: [],
      outputParameters: [],
    })

  if (usable.length === 0 && listOf(container.inputParameters).length === 0) {
    dropChild(services, element, container)

    return
  }

  const parameters = usable.map((row) => {
    const parameter = services.bpmnFactory.create(
      'camunda:OutputParameter',
      parameterProperties(row),
    )
    parameter.$parent = container

    return parameter
  })

  services.modeling.updateModdleProperties(element, container, { outputParameters: parameters })
}

export function readStep(element: ElementLike): string {
  return readAttr(element.businessObject, 'topic')
}

export function writeStep(services: Services, element: ElementLike, topic: string | null): void {
  writeAttrs(services, element, { type: topic === null ? null : 'external', topic })
}

function definitionOf(element: ElementLike): Bo | undefined {
  return listOf(element.businessObject.eventDefinitions)[0]
}

export function readTimer(element: ElementLike): string {
  const definition = definitionOf(element)

  return text((definition?.timeDuration as Bo | undefined)?.body)
}

export function writeTimer(services: Services, element: ElementLike, iso: string | null): void {
  const definition = definitionOf(element)

  if (definition === undefined) return

  let expression: Bo | undefined

  if (iso !== null) {
    expression = services.bpmnFactory.create('bpmn:FormalExpression', { body: iso })
    expression.$parent = definition
  }

  services.modeling.updateModdleProperties(element, definition, {
    timeDuration: expression,
    timeDate: undefined,
    timeCycle: undefined,
  })
}

function definitionsOf(bo: Bo): Bo | undefined {
  let current: Bo | undefined = bo

  while (current !== undefined && current.$type !== 'bpmn:Definitions') current = current.$parent

  return current
}

export function readMessageName(element: ElementLike): string {
  return text((definitionOf(element)?.messageRef as Bo | undefined)?.name)
}

export function writeMessageName(services: Services, element: ElementLike, name: string): void {
  const definition = definitionOf(element)
  const trimmed = name.trim()

  if (definition === undefined) return

  if (trimmed === '') {
    services.modeling.updateModdleProperties(element, definition, { messageRef: undefined })

    return
  }

  const definitions = definitionsOf(element.businessObject)
  const roots = listOf(definitions?.rootElements)
  let message = roots.find((root) => root.$type === 'bpmn:Message' && root.name === trimmed)

  if (message === undefined) {
    message = services.bpmnFactory.create('bpmn:Message', { name: trimmed })

    if (definitions !== undefined) {
      message.$parent = definitions
      services.modeling.updateModdleProperties(element, definitions, {
        rootElements: [...roots, message],
      })
    }
  }

  services.modeling.updateModdleProperties(element, definition, { messageRef: message })
}

export function readCalled(element: ElementLike): string {
  return text(element.businessObject.calledElement)
}

export function writeCalled(services: Services, element: ElementLike, key: string): void {
  services.modeling.updateProperties(element, { calledElement: key === '' ? undefined : key })
}

export function outgoingFlows(element: ElementLike): ElementLike[] {
  return (element.outgoing ?? []).filter(
    (flow) => flow.businessObject.$type === 'bpmn:SequenceFlow',
  )
}

export function readCondition(flow: ElementLike): string {
  return text((flow.businessObject.conditionExpression as Bo | undefined)?.body)
}

export function writeCondition(services: Services, flow: ElementLike, body: string): void {
  const trimmed = body.trim()

  if (trimmed === '') {
    services.modeling.updateProperties(flow, { conditionExpression: undefined })

    return
  }

  const expression = services.bpmnFactory.create('bpmn:FormalExpression', { body: trimmed })
  expression.$parent = flow.businessObject

  services.modeling.updateProperties(flow, { conditionExpression: expression })
}

export function readDefaultFlowId(gateway: ElementLike): string {
  return text((gateway.businessObject.default as Bo | undefined)?.id)
}

export function writeDefaultFlow(
  services: Services,
  gateway: ElementLike,
  flow: ElementLike | null,
): void {
  if (flow !== null) writeCondition(services, flow, '')

  services.modeling.updateProperties(gateway, {
    default: flow === null ? undefined : flow.businessObject,
  })
}

export function hasErrorBoundary(host: ElementLike): boolean {
  return (host.attachers ?? []).some((attached) =>
    listOf(attached.businessObject.eventDefinitions).some(
      (definition) => definition.$type === 'bpmn:ErrorEventDefinition',
    ),
  )
}

const boundaryDefinitions: Record<BoundaryKind, string> = {
  error: 'bpmn:ErrorEventDefinition',
  timer: 'bpmn:TimerEventDefinition',
  message: 'bpmn:MessageEventDefinition',
}

export function attachBoundary(services: Services, host: ElementLike, kind: BoundaryKind): unknown {
  if (services.elementFactory === undefined || services.modeling.createShape === undefined)
    return undefined

  const count = host.attachers?.length ?? 0
  const width = host.width ?? 100
  const shape = services.elementFactory.createShape({
    type: 'bpmn:BoundaryEvent',
    eventDefinitionType: boundaryDefinitions[kind],
    cancelActivity: true,
    host,
  })

  return services.modeling.createShape(
    shape,
    {
      x: (host.x ?? 0) + Math.min(width - 12, 24 + 40 * count),
      y: (host.y ?? 0) + (host.height ?? 80),
    },
    host,
    { attach: true },
  )
}

export function processBoOf(root: ElementLike): Bo | undefined {
  if (root.businessObject.$type === 'bpmn:Process') return root.businessObject

  const participants = listOf(root.businessObject.participants)

  return participants[0]?.processRef as Bo | undefined
}

export function writeProcessProps(
  services: Services,
  root: ElementLike,
  properties: Record<string, unknown>,
): void {
  const process = processBoOf(root)

  if (process === undefined) return

  if (process === root.businessObject) {
    services.modeling.updateProperties(root, properties)
  } else {
    services.modeling.updateModdleProperties(root, process, properties)
  }
}

export function readProcessDocumentation(root: ElementLike): string {
  const process = processBoOf(root)

  return process === undefined ? '' : text(listOf(process.documentation)[0]?.text)
}

export function writeProcessDocumentation(
  services: Services,
  root: ElementLike,
  value: string,
): void {
  const process = processBoOf(root)
  const trimmed = value.trim()

  if (process === undefined) return

  if (trimmed === '') {
    writeProcessProps(services, root, { documentation: [] })

    return
  }

  const documentation = services.bpmnFactory.create('bpmn:Documentation', { text: trimmed })
  documentation.$parent = process

  writeProcessProps(services, root, { documentation: [documentation] })
}

function processPropertiesOf(process: Bo): Bo | undefined {
  return listOf((process.extensionElements as Bo | undefined)?.values).find(
    (value) => value.$type === 'camunda:Properties',
  )
}

export function readProcessProperties(root: ElementLike): Record<string, string> {
  const process = processBoOf(root)
  const found: Record<string, string> = {}

  if (process === undefined) return found

  for (const property of listOf(processPropertiesOf(process)?.values)) {
    const name = text(property.name)

    if (name !== '') found[name] = text(property.value)
  }

  return found
}

export function writeProcessProperties(
  services: Services,
  root: ElementLike,
  updates: Record<string, string | null>,
): void {
  const process = processBoOf(root)

  if (process === undefined) return

  let container = processPropertiesOf(process)

  if (
    container === undefined &&
    Object.values(updates).every((value) => value === null || value === '')
  )
    return

  if (container === undefined) {
    let extension = process.extensionElements as Bo | undefined

    if (extension === undefined) {
      extension = services.bpmnFactory.create('bpmn:ExtensionElements', { values: [] })
      extension.$parent = process
      services.modeling.updateModdleProperties(root, process, { extensionElements: extension })
    }

    container = services.bpmnFactory.create('camunda:Properties', { values: [] })
    container.$parent = extension
    services.modeling.updateModdleProperties(root, extension, {
      values: [...listOf(extension.values), container],
    })
  }

  let values = listOf(container.values)

  for (const [name, value] of Object.entries(updates)) {
    const current = values.find((property) => property.name === name)

    if (value === null || value === '') {
      values = values.filter((property) => property.name !== name)
    } else if (current === undefined || current.value !== value) {
      const created = services.bpmnFactory.create('camunda:Property', { name, value })
      created.$parent = container
      values =
        current === undefined
          ? [...values, created]
          : values.map((property) => (property === current ? created : property))
    }
  }

  const extension = process.extensionElements as Bo

  if (values.length === 0) {
    const remaining = listOf(extension.values).filter((value) => value !== container)

    if (remaining.length === 0) {
      services.modeling.updateModdleProperties(root, process, { extensionElements: undefined })
    } else {
      services.modeling.updateModdleProperties(root, extension, { values: remaining })
    }
  } else {
    services.modeling.updateModdleProperties(root, container, { values })
  }
}
