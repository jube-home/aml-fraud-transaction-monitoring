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
  attachBoundary,
  kindOf,
  type BoundaryKind,
  type ElementLike,
  type Services,
} from './moddleAccess'

export const allowedPaletteKeys: readonly string[] = [
  'hand-tool',
  'lasso-tool',
  'space-tool',
  'global-connect-tool',
  'tool-separator',
  'create.start-event',
  'create.end-event',
  'create.exclusive-gateway',
  'create.subprocess-expanded',
]

export const allowedContextPadKeys: readonly string[] = ['delete', 'connect']

export interface Entry {
  group?: string
  className?: string
  title?: string
  action?: unknown
  separator?: boolean

  [key: string]: unknown
}

export type Entries = Record<string, Entry>

export function filterEntries(entries: Entries, allowed: readonly string[]): Entries {
  return Object.fromEntries(Object.entries(entries).filter(([key]) => allowed.includes(key)))
}

export interface Shape {
  type: string
  eventDefinitionType?: string
}

export interface Definition {
  key: string
  group: string
  className: string
  shape: Shape
}

export const paletteAdditions: Definition[] = [
  {
    key: 'create.timer-wait',
    group: 'event',
    className: 'bpmn-icon-intermediate-event-catch-timer',
    shape: {
      type: 'bpmn:IntermediateCatchEvent',
      eventDefinitionType: 'bpmn:TimerEventDefinition',
    },
  },
  {
    key: 'create.message-wait',
    group: 'event',
    className: 'bpmn-icon-intermediate-event-catch-message',
    shape: {
      type: 'bpmn:IntermediateCatchEvent',
      eventDefinitionType: 'bpmn:MessageEventDefinition',
    },
  },
  {
    key: 'create.parallel-gateway',
    group: 'gateway',
    className: 'bpmn-icon-gateway-parallel',
    shape: { type: 'bpmn:ParallelGateway' },
  },
  {
    key: 'create.event-based-gateway',
    group: 'gateway',
    className: 'bpmn-icon-gateway-eventbased',
    shape: { type: 'bpmn:EventBasedGateway' },
  },
  {
    key: 'create.user-task',
    group: 'activity',
    className: 'bpmn-icon-user-task',
    shape: { type: 'bpmn:UserTask' },
  },
  {
    key: 'create.service-task',
    group: 'activity',
    className: 'bpmn-icon-service-task',
    shape: { type: 'bpmn:ServiceTask' },
  },
  {
    key: 'create.business-rule-task',
    group: 'activity',
    className: 'bpmn-icon-business-rule-task',
    shape: { type: 'bpmn:BusinessRuleTask' },
  },
  {
    key: 'create.call-activity',
    group: 'activity',
    className: 'bpmn-icon-call-activity',
    shape: { type: 'bpmn:CallActivity' },
  },
]

export const appendAdditions: Definition[] = [
  {
    key: 'append.user-task',
    group: 'model',
    className: 'bpmn-icon-user-task',
    shape: { type: 'bpmn:UserTask' },
  },
  {
    key: 'append.service-task',
    group: 'model',
    className: 'bpmn-icon-service-task',
    shape: { type: 'bpmn:ServiceTask' },
  },
  {
    key: 'append.business-rule-task',
    group: 'model',
    className: 'bpmn-icon-business-rule-task',
    shape: { type: 'bpmn:BusinessRuleTask' },
  },
  {
    key: 'append.call-activity',
    group: 'model',
    className: 'bpmn-icon-call-activity',
    shape: { type: 'bpmn:CallActivity' },
  },
  {
    key: 'append.exclusive-gateway',
    group: 'model',
    className: 'bpmn-icon-gateway-xor',
    shape: { type: 'bpmn:ExclusiveGateway' },
  },
  {
    key: 'append.timer-wait',
    group: 'model',
    className: 'bpmn-icon-intermediate-event-catch-timer',
    shape: {
      type: 'bpmn:IntermediateCatchEvent',
      eventDefinitionType: 'bpmn:TimerEventDefinition',
    },
  },
  {
    key: 'append.message-wait',
    group: 'model',
    className: 'bpmn-icon-intermediate-event-catch-message',
    shape: {
      type: 'bpmn:IntermediateCatchEvent',
      eventDefinitionType: 'bpmn:MessageEventDefinition',
    },
  },
  {
    key: 'append.end-event',
    group: 'model',
    className: 'bpmn-icon-end-event-none',
    shape: { type: 'bpmn:EndEvent' },
  },
]

export interface BoundaryDefinition {
  key: string
  kind: BoundaryKind
  className: string
}

export const boundaryAdditions: BoundaryDefinition[] = [
  { key: 'boundary.error', kind: 'error', className: 'bpmn-icon-intermediate-event-catch-error' },
  { key: 'boundary.timer', kind: 'timer', className: 'bpmn-icon-intermediate-event-catch-timer' },
  {
    key: 'boundary.message',
    kind: 'message',
    className: 'bpmn-icon-intermediate-event-catch-message',
  },
]

const appendSources = new Set([
  'StartEvent',
  'IntermediateCatchEvent',
  'BoundaryEvent',
  'UserTask',
  'ServiceTask',
  'BusinessRuleTask',
  'CallActivity',
  'SubProcess',
  'ExclusiveGateway',
  'ParallelGateway',
  'EventBasedGateway',
])

const boundaryHosts = new Set([
  'UserTask',
  'ServiceTask',
  'BusinessRuleTask',
  'CallActivity',
  'SubProcess',
])

export function mayAppendFrom(element: ElementLike): boolean {
  return appendSources.has(kindOf(element))
}

export function mayHaveBoundary(element: ElementLike): boolean {
  return boundaryHosts.has(kindOf(element))
}

export type Titles = Record<string, string>

export const paletteTitleKeys: string[] = [
  ...paletteAdditions,
  ...appendAdditions,
  ...boundaryAdditions,
].map((definition) => definition.key)

interface PaletteLike {
  registerProvider: (priority: number, provider: unknown) => void
}

interface CreateLike {
  start: (event: unknown, shape: unknown, context?: unknown) => void
}

interface FactoryLike {
  createShape: (attributes: Record<string, unknown>) => unknown
}

interface AutoPlaceLike {
  append: (source: unknown, shape: unknown) => void
}

export function createJubeModule(titles: Titles): Record<string, unknown> {
  class JubePaletteProvider {
    static $inject = ['palette', 'create', 'elementFactory']

    private readonly create: CreateLike
    private readonly factory: FactoryLike

    constructor(palette: PaletteLike, create: CreateLike, factory: FactoryLike) {
      this.create = create
      this.factory = factory
      palette.registerProvider(500, this)
    }

    getPaletteEntries(): (entries: Entries) => Entries {
      return (entries) => {
        const kept = filterEntries(entries, allowedPaletteKeys)

        for (const definition of paletteAdditions) {
          const start = (event: unknown): void => {
            this.create.start(event, this.factory.createShape({ ...definition.shape }))
          }

          kept[definition.key] = {
            group: definition.group,
            className: definition.className,
            title: titles[definition.key] ?? definition.key,
            action: { dragstart: start, click: start },
          }
        }

        return kept
      }
    }
  }

  class JubeContextPadProvider {
    static $inject = [
      'contextPad',
      'create',
      'elementFactory',
      'autoPlace',
      'modeling',
      'bpmnFactory',
    ]

    private readonly create: CreateLike
    private readonly factory: FactoryLike
    private readonly autoPlace: AutoPlaceLike
    private readonly modeling: Services['modeling']
    private readonly bpmnFactory: Services['bpmnFactory']

    constructor(
      contextPad: PaletteLike,
      create: CreateLike,
      factory: FactoryLike,
      autoPlace: AutoPlaceLike,
      modeling: Services['modeling'],
      bpmnFactory: Services['bpmnFactory'],
    ) {
      this.create = create
      this.factory = factory
      this.autoPlace = autoPlace
      this.modeling = modeling
      this.bpmnFactory = bpmnFactory
      contextPad.registerProvider(500, this)
    }

    getContextPadEntries(element: ElementLike): (entries: Entries) => Entries {
      return (entries) => {
        const kept = filterEntries(entries, allowedContextPadKeys)

        if (mayAppendFrom(element)) {
          for (const definition of appendAdditions) {
            const place = (_event: unknown, target: ElementLike): void => {
              this.autoPlace.append(target, this.factory.createShape({ ...definition.shape }))
            }

            const drag = (event: unknown): void => {
              this.create.start(event, this.factory.createShape({ ...definition.shape }), {
                source: element,
              })
            }

            kept[definition.key] = {
              group: definition.group,
              className: definition.className,
              title: titles[definition.key] ?? definition.key,
              action: { click: place, dragstart: drag },
            }
          }
        }

        if (mayHaveBoundary(element)) {
          for (const definition of boundaryAdditions) {
            kept[definition.key] = {
              group: 'boundary',
              className: definition.className,
              title: titles[definition.key] ?? definition.key,
              action: {
                click: (_event: unknown, target: ElementLike): void => {
                  attachBoundary(
                    {
                      modeling: this.modeling,
                      bpmnFactory: this.bpmnFactory,
                      elementFactory: this.factory,
                    },
                    target,
                    definition.kind,
                  )
                },
              },
            }
          }
        }

        return kept
      }
    }
  }

  return {
    __init__: ['jubePaletteProvider', 'jubeContextPadProvider'],
    jubePaletteProvider: ['type', JubePaletteProvider],
    jubeContextPadProvider: ['type', JubeContextPadProvider],
  }
}
