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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import BpmnPreview from '../BpmnPreview.vue'

type Handler = (event: unknown) => void

const handlers = new Map<string, Handler>()
const zoomScroll = vi.hoisted(() => ({ zoom: () => undefined, stepZoom: vi.fn() }))
const fitted = vi.hoisted(() => vi.fn())

const user = {
  id: 'Review',
  businessObject: {
    $type: 'bpmn:UserTask',
    name: 'Review',
    documentation: [{ text: 'Check the evidence.' }],
    $attrs: { 'camunda:candidateGroups': 'Reviewer' },
  },
  outgoing: [],
}

const flow = { id: 'Flow_1', businessObject: { $type: 'bpmn:SequenceFlow' } }

vi.mock('bpmn-js/dist/assets/diagram-js.css', () => ({}))
vi.mock('bpmn-js/dist/assets/bpmn-js.css', () => ({}))
vi.mock('bpmn-js/lib/NavigatedViewer', () => ({
  default: class {
    importXML = async () => undefined
    destroy = () => undefined
    get = (name: string) => {
      if (name === 'eventBus')
        return { on: (event: string, callback: Handler) => handlers.set(event, callback) }

      if (name === 'elementRegistry') {
        return {
          filter: (test: (element: typeof user) => boolean) =>
            [user, flow].filter((element) => test(element as typeof user)),
        }
      }

      if (name === 'zoomScroll') return zoomScroll

      return { zoom: fitted, addMarker: () => undefined, removeMarker: () => undefined }
    }
  },
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  handlers.clear()
})

const gfx = { getBoundingClientRect: () => new DOMRect(10, 10, 20, 20) }

describe('BpmnPreview', () => {
  it('zooms and fits the diagram from its buttons', async () => {
    harness = await mountWith(BpmnPreview, { xml: '<x/>' })
    await harness.settle()
    fitted.mockClear()

    harness.byTestId('preview-zoom-in')!.click()
    harness.byTestId('preview-zoom-out')!.click()
    harness.byTestId('preview-zoom-fit')!.click()

    expect(zoomScroll.stepZoom.mock.calls).toEqual([[1], [-1]])
    expect(fitted).toHaveBeenCalledWith('fit-viewport')
  })

  it('explains a step on hover using only the diagram, and hides the tooltip on leaving', async () => {
    harness = await mountWith(BpmnPreview, { xml: '<x/>' })

    handlers.get('element.hover')!({ element: user, gfx })
    await harness.settle()

    const tooltip = harness.byTestId('process-preview-tooltip')!

    expect(tooltip.getAttribute('role')).toBe('tooltip')
    expect(tooltip.textContent).toContain('Review')
    expect(tooltip.textContent).toContain('A person does this step.')
    expect(tooltip.textContent).not.toContain('Not reached yet')

    handlers.get('element.out')!({ element: user })
    await harness.settle()

    expect(harness.byTestId('process-preview-tooltip')).toBeNull()
  })

  it('ignores flows and shows state in the tooltip and a pinned panel when details are supplied', async () => {
    harness = await mountWith(BpmnPreview, {
      xml: '<x/>',
      details: {
        Review: { state: 'waiting', waitingKind: 'role', waitingName: 'Reviewer', overdue: true },
      },
    })

    handlers.get('element.hover')!({ element: flow, gfx })
    await harness.settle()
    expect(harness.byTestId('process-preview-tooltip')).toBeNull()

    handlers.get('element.hover')!({ element: user, gfx })
    await harness.settle()
    expect(harness.byTestId('process-preview-tooltip')?.textContent).toContain(
      'Waiting for the Reviewer role',
    )
    expect(harness.byTestId('process-preview-tooltip')?.textContent).toContain('Overdue')

    handlers.get('element.click')!({ element: user })
    await harness.settle()

    expect(harness.byTestId('element-details')).not.toBeNull()
    expect(harness.byTestId('element-details-instruction')?.textContent).toContain(
      'Check the evidence.',
    )
    expect(harness.byTestId('element-details-overdue')).not.toBeNull()
  })

  it('pins from the keyboard list and unpins with Escape', async () => {
    harness = await mountWith(BpmnPreview, { xml: '<x/>' })

    const select = harness.byTestId('process-preview-choose') as HTMLSelectElement

    expect(select).not.toBeNull()
    expect(select.options).toHaveLength(2)

    select.value = 'Review'
    select.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()

    expect(harness.byTestId('element-details-title')?.textContent).toBe('Review')

    harness
      .byTestId('process-preview')!
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))
    await harness.settle()

    expect(harness.byTestId('element-details')).toBeNull()
  })

  it('treats elements missing from partial details as having no state', async () => {
    harness = await mountWith(BpmnPreview, {
      xml: '<x/>',
      details: { Other: { state: 'waiting' } },
      partial: true,
    })

    handlers.get('element.hover')!({ element: user, gfx })
    await harness.settle()

    expect(harness.byTestId('process-preview-tooltip')?.textContent).not.toContain(
      'Not reached yet',
    )

    harness.unmount()
    harness = await mountWith(BpmnPreview, {
      xml: '<x/>',
      details: { Other: { state: 'waiting' } },
    })
    handlers.get('element.hover')!({ element: user, gfx })
    await harness.settle()

    expect(harness.byTestId('process-preview-tooltip')?.textContent).toContain('Not reached yet')
  })
})
