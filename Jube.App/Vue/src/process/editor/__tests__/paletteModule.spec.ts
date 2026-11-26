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

import { describe, expect, it, vi } from 'vitest'
import {
  allowedContextPadKeys,
  allowedPaletteKeys,
  appendAdditions,
  boundaryAdditions,
  createJubeModule,
  filterEntries,
  mayAppendFrom,
  mayHaveBoundary,
  paletteAdditions,
  paletteTitleKeys,
  type Entries,
} from '../paletteModule'

const defaultPalette: Entries = Object.fromEntries(
  [
    'hand-tool',
    'lasso-tool',
    'space-tool',
    'global-connect-tool',
    'tool-separator',
    'create.start-event',
    'create.intermediate-event',
    'create.end-event',
    'create.exclusive-gateway',
    'create.task',
    'create.data-object',
    'create.data-store',
    'create.subprocess-expanded',
    'create.participant-expanded',
    'create.group',
  ].map((key) => [key, { group: 'x', title: key }]),
)

function element(type: string) {
  return { id: 'e', businessObject: { $type: `bpmn:${type}` } }
}

function build() {
  const module = createJubeModule(
    Object.fromEntries(paletteTitleKeys.map((key) => [key, `title ${key}`])),
  )
  const Palette = (module.jubePaletteProvider as unknown[])[1] as new (...args: unknown[]) => {
    getPaletteEntries: () => (entries: Entries) => Entries
  }
  const ContextPad = (module.jubeContextPadProvider as unknown[])[1] as new (
    ...args: unknown[]
  ) => {
    getContextPadEntries: (element: unknown) => (entries: Entries) => Entries
  }
  const registered: [number, unknown][] = []
  const register = {
    registerProvider: (priority: number, provider: unknown) =>
      registered.push([priority, provider]),
  }
  const create = { start: vi.fn() }
  const factory = {
    createShape: vi.fn((attributes: Record<string, unknown>) => ({ ...attributes })),
  }
  const autoPlace = { append: vi.fn() }
  const modeling = {
    updateProperties: vi.fn(),
    updateModdleProperties: vi.fn(),
    createShape: vi.fn(),
  }
  const bpmnFactory = { create: vi.fn() }

  return {
    module,
    palette: new Palette(register, create, factory),
    contextPad: new ContextPad(register, create, factory, autoPlace, modeling, bpmnFactory),
    registered,
    create,
    factory,
    autoPlace,
    modeling,
  }
}

describe('palette module', () => {
  it('registers after the default providers so it can filter what they offer', () => {
    const { registered, module } = build()

    expect(registered.map(([priority]) => priority)).toEqual([500, 500])
    expect(module.__init__).toEqual(['jubePaletteProvider', 'jubeContextPadProvider'])
  })

  it('filters entries down to an allow list', () => {
    expect(Object.keys(filterEntries({ a: {}, b: {}, c: {} }, ['a', 'c']))).toEqual(['a', 'c'])
  })

  it('removes everything the guard would refuse from the palette', () => {
    const { palette } = build()
    const keys = Object.keys(palette.getPaletteEntries()(structuredClone(defaultPalette)))

    for (const forbidden of [
      'create.task',
      'create.intermediate-event',
      'create.data-object',
      'create.data-store',
      'create.participant-expanded',
      'create.group',
    ]) {
      expect(keys).not.toContain(forbidden)
    }

    for (const kept of allowedPaletteKeys) expect(keys).toContain(kept)

    for (const added of paletteAdditions) expect(keys).toContain(added.key)

    expect(keys).toEqual(
      expect.arrayContaining([
        'create.user-task',
        'create.service-task',
        'create.business-rule-task',
      ]),
    )
    expect(
      keys.some((key) =>
        /script|send|receive|manual|signal|escalation|conditional|link|adhoc/.test(key),
      ),
    ).toBe(false)
  })

  it('creates the shape with its event definition when an entry is dragged', () => {
    const { palette, create, factory } = build()
    const entries = palette.getPaletteEntries()(structuredClone(defaultPalette))
    const action = entries['create.timer-wait']!.action as { dragstart: (event: unknown) => void }

    action.dragstart('event')

    expect(factory.createShape).toHaveBeenCalledWith({
      type: 'bpmn:IntermediateCatchEvent',
      eventDefinitionType: 'bpmn:TimerEventDefinition',
    })
    expect(create.start).toHaveBeenCalledTimes(1)
    expect(entries['create.timer-wait']!.title).toBe('title create.timer-wait')
  })

  it('offers only delete and connect from the default context pad, plus the allowed appends', () => {
    const { contextPad } = build()
    const defaults: Entries = {
      delete: {},
      connect: {},
      replace: {},
      'append.gateway': {},
      'append.append-task': {},
      'append.intermediate-event': {},
      'append.text-annotation': {},
      'append.compensation-activity': {},
    }
    const keys = Object.keys(
      contextPad.getContextPadEntries(element('UserTask'))(structuredClone(defaults)),
    )

    expect(keys).not.toContain('replace')
    expect(keys).not.toContain('append.append-task')
    expect(keys).not.toContain('append.text-annotation')

    for (const kept of allowedContextPadKeys) expect(keys).toContain(kept)

    for (const added of appendAdditions) expect(keys).toContain(added.key)

    for (const added of boundaryAdditions) expect(keys).toContain(added.key)
  })

  it('does not offer a next step after an end event, a flow, or boundaries on a gateway', () => {
    const { contextPad } = build()

    expect(mayAppendFrom(element('EndEvent'))).toBe(false)
    expect(mayAppendFrom(element('SequenceFlow'))).toBe(false)
    expect(mayHaveBoundary(element('ExclusiveGateway'))).toBe(false)
    expect(mayHaveBoundary(element('SubProcess'))).toBe(true)

    const keys = Object.keys(
      contextPad.getContextPadEntries(element('EndEvent'))({
        delete: {},
        connect: {},
        replace: {},
      }),
    )

    expect(keys).toEqual(['delete', 'connect'])
  })

  it('appends a new step after the selected one and attaches an error boundary to a host', () => {
    const { contextPad, autoPlace, factory, modeling } = build()
    const host = { ...element('ServiceTask'), x: 0, y: 0, width: 100, height: 80 }
    const entries = contextPad.getContextPadEntries(host)({ delete: {} })

    ;(
      entries['append.user-task']!.action as { click: (event: unknown, target: unknown) => void }
    ).click({}, host)

    expect(autoPlace.append).toHaveBeenCalledWith(host, { type: 'bpmn:UserTask' })

    ;(
      entries['boundary.error']!.action as { click: (event: unknown, target: unknown) => void }
    ).click({}, host)

    expect(factory.createShape).toHaveBeenCalledWith(
      expect.objectContaining({
        type: 'bpmn:BoundaryEvent',
        eventDefinitionType: 'bpmn:ErrorEventDefinition',
      }),
    )
    expect(modeling.createShape).toHaveBeenCalledTimes(1)
  })

  it('offers nothing beyond the structure elements, with tools only reachable through the step browser', () => {
    const offered = [...allowedPaletteKeys, ...paletteAdditions.map((entry) => entry.key)].sort()

    expect(offered).toEqual(
      [
        'hand-tool',
        'lasso-tool',
        'space-tool',
        'global-connect-tool',
        'tool-separator',
        'create.start-event',
        'create.end-event',
        'create.exclusive-gateway',
        'create.subprocess-expanded',
        'create.timer-wait',
        'create.message-wait',
        'create.parallel-gateway',
        'create.event-based-gateway',
        'create.user-task',
        'create.service-task',
        'create.business-rule-task',
        'create.call-activity',
      ].sort(),
    )
    expect(
      offered.filter((key) =>
        /script|send|receive|manual|data|participant|group|text-annotation/.test(key),
      ),
    ).toEqual([])
    expect(allowedContextPadKeys).toEqual(['delete', 'connect'])
  })
})
