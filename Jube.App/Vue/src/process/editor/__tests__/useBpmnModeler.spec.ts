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
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ref } from 'vue'
import { runInApp, type HostedSetup } from '../../../test-support/runInApp'
import { useBpmnModeler, type ModelerHandle } from '../useBpmnModeler'

vi.mock('bpmn-js/dist/assets/diagram-js.css', () => ({}))
vi.mock('bpmn-js/dist/assets/bpmn-js.css', () => ({}))
vi.mock('bpmn-js/dist/assets/bpmn-font/css/bpmn.css', () => ({}))
vi.mock('camunda-bpmn-moddle/resources/camunda.json', () => ({ default: { name: 'camunda' } }))
vi.mock('../jubeModdle.json', () => ({ default: { name: 'jube' } }))
vi.mock('../paletteModule', () => ({ createJubeModule: (titles: unknown) => ({ titles }) }))
vi.mock('../fitView', () => ({
  fitWithMargins: vi.fn(() => ({ x: 0, y: 0, scale: 1 })),
  isStillFitted: vi.fn(() => false),
}))

interface Fake {
  handlers: Record<string, ((event: unknown) => void)[]>
  elements: Record<string, { id: string; labelTarget?: unknown }>
  stack: {
    undo: ReturnType<typeof vi.fn>
    redo: ReturnType<typeof vi.fn>
    canUndo: () => boolean
    canRedo: () => boolean
  }
  canvas: {
    zoom: ReturnType<typeof vi.fn>
    scrollToElement: ReturnType<typeof vi.fn>
    getRootElement: () => unknown
    viewbox: () => unknown
  }
  selection: { select: ReturnType<typeof vi.fn> }
  importXML: ReturnType<typeof vi.fn>
  saveXML: ReturnType<typeof vi.fn>
  destroy: ReturnType<typeof vi.fn>
  zoomScroll: { zoom: ReturnType<typeof vi.fn>; stepZoom: ReturnType<typeof vi.fn> }
  options: Record<string, unknown>
}

const created = vi.hoisted(() => [] as unknown[])

vi.mock('bpmn-js/lib/Modeler', () => ({
  default: class {
    handlers: Fake['handlers'] = {}
    elements: Fake['elements'] = { task: { id: 'task' }, label: { id: 'label', labelTarget: {} } }
    stack = { undo: vi.fn(), redo: vi.fn(), canUndo: () => true, canRedo: () => false }
    canvas = {
      zoom: vi.fn(),
      scrollToElement: vi.fn(),
      getRootElement: () => ({ id: 'Process_1' }),
      viewbox: () => ({}),
    }
    selection = { select: vi.fn() }
    zoomScroll = { zoom: vi.fn(), stepZoom: vi.fn() }
    importXML = vi.fn(() => Promise.resolve({}))
    saveXML = vi.fn(() => Promise.resolve({ xml: '<xml/>' }))
    destroy = vi.fn()

    constructor(public options: Record<string, unknown>) {
      created.push(this)
    }

    get(name: string) {
      const parts: Record<string, unknown> = {
        eventBus: {
          on: (event: string, callback: (event: unknown) => void) =>
            (this.handlers[event] ??= []).push(callback),
        },
        commandStack: this.stack,
        canvas: this.canvas,
        elementRegistry: {
          get: (id: string) => this.elements[id],
          getAll: () => Object.values(this.elements),
        },
        selection: this.selection,
        zoomScroll: this.zoomScroll,
        modeling: 'modeling',
        bpmnFactory: 'bpmnFactory',
        elementFactory: 'elementFactory',
      }

      return parts[name]
    }
  },
}))

let hosted: HostedSetup<ModelerHandle> | undefined
const fakes = () => created as Fake[]

beforeEach(() => {
  created.length = 0
})

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
})

function mount(container: HTMLElement | null = document.createElement('div')) {
  hosted = runInApp(() => useBpmnModeler(ref(container), () => ({ add: 'Add' }) as never))

  return hosted.result
}

describe('useBpmnModeler', () => {
  it('starts loading with nothing created and answers no to every question', () => {
    const handle = mount()

    expect(handle.loading.value).toBe(true)
    expect(handle.modeler.value).toBeNull()
    expect(handle.services()).toBeNull()
    expect(handle.exists('task')).toBe(false)
    expect(handle.focus('task')).toBe(false)
  })

  it('creates the modeler in the container with the jube module and imports the xml', async () => {
    const handle = mount()

    expect(await handle.load('<definitions/>')).toBe(true)

    const fake = fakes()[0]!

    expect(fake.options).toMatchObject({
      additionalModules: [{ titles: { add: 'Add' } }],
      moddleExtensions: { camunda: { name: 'camunda' }, jube: { name: 'jube' } },
    })
    expect(fake.importXML).toHaveBeenCalledWith('<definitions/>')
    expect(handle.loading.value).toBe(false)
    expect(handle.failed.value).toBe(false)
    expect(handle.root.value).toEqual({ id: 'Process_1' })
    expect(handle.canUndo.value).toBe(true)
    expect(handle.canRedo.value).toBe(false)
  })

  it('lists the elements except the labels that belong to another element', async () => {
    const handle = mount()

    await handle.load('<definitions/>')

    expect(handle.elements.value.map((element) => element.id)).toEqual(['task'])
  })

  it('reuses one modeler across loads', async () => {
    const handle = mount()

    await handle.load('<a/>')
    await handle.load('<b/>')

    expect(fakes()).toHaveLength(1)
    expect(fakes()[0]!.importXML).toHaveBeenCalledTimes(2)
  })

  it('reports failure and returns false when the xml cannot be imported', async () => {
    const handle = mount()

    await handle.load('<a/>')
    fakes()[0]!.importXML.mockRejectedValue(new Error('bad xml'))

    expect(await handle.load('<broken/>')).toBe(false)
    expect(handle.failed.value).toBe(true)
    expect(handle.loading.value).toBe(false)
  })

  it('does not create a modeler when there is no container', async () => {
    const handle = mount(null)

    expect(await handle.load('<a/>')).toBe(false)
    expect(fakes()).toHaveLength(0)
  })

  it('tracks the selected element from the selection event', async () => {
    const handle = mount()

    await handle.load('<a/>')
    fakes()[0]!.handlers['selection.changed']![0]!({ newSelection: [{ id: 'task' }] })
    expect(handle.selected.value).toEqual({ id: 'task' })

    fakes()[0]!.handlers['selection.changed']![0]!({ newSelection: [] })
    expect(handle.selected.value).toBeNull()
  })

  it('bumps the revision when elements change and refreshes the undo state when the command stack changes', async () => {
    const handle = mount()

    await handle.load('<a/>')

    const before = handle.revision.value

    fakes()[0]!.handlers['elements.changed']![0]!({})
    expect(handle.revision.value).toBe(before + 1)

    fakes()[0]!.handlers['commandStack.changed']![0]!({})
    expect(handle.revision.value).toBe(before + 2)
  })

  it('exports the xml pretty-printed, and null before there is a modeler or when saving fails', async () => {
    const handle = mount()

    expect(await handle.exportXml()).toBeNull()

    await handle.load('<a/>')

    expect(await handle.exportXml()).toBe('<xml/>')
    expect(fakes()[0]!.saveXML).toHaveBeenCalledWith({ format: true })

    fakes()[0]!.saveXML.mockRejectedValue(new Error('no'))

    expect(await handle.exportXml()).toBeNull()
  })

  it('hands out the editing services once loaded', async () => {
    const handle = mount()

    await handle.load('<a/>')

    expect(handle.services()).toEqual({
      modeling: 'modeling',
      bpmnFactory: 'bpmnFactory',
      elementFactory: 'elementFactory',
    })
  })

  it('knows which elements exist and focuses one by selecting and scrolling to it', async () => {
    const handle = mount()

    await handle.load('<a/>')

    expect(handle.exists('task')).toBe(true)
    expect(handle.exists('ghost')).toBe(false)
    expect(handle.focus('ghost')).toBe(false)
    expect(handle.focus('task')).toBe(true)
    expect(fakes()[0]!.selection.select).toHaveBeenCalledWith({ id: 'task' })
    expect(fakes()[0]!.canvas.zoom).toHaveBeenCalledWith(1, 'auto')
    expect(fakes()[0]!.canvas.scrollToElement).toHaveBeenCalledWith({ id: 'task' })
  })

  it('undoes and redoes through the command stack', async () => {
    const handle = mount()

    await handle.load('<a/>')
    handle.undo()
    handle.redo()

    expect(fakes()[0]!.stack.undo).toHaveBeenCalledTimes(1)
    expect(fakes()[0]!.stack.redo).toHaveBeenCalledTimes(1)
  })

  it('destroys the modeler when the host unmounts', async () => {
    const handle = mount()

    await handle.load('<a/>')
    hosted!.unmount()
    hosted = undefined

    expect(fakes()[0]!.destroy).toHaveBeenCalledTimes(1)
    expect(handle.modeler.value).toBeNull()
  })

  it('zooms in and out through the diagram and leaves a view the user has zoomed', async () => {
    const container = document.createElement('div')
    const handle = mount(container)

    await handle.load('<xml/>')
    handle.zoomIn()
    handle.zoomOut()
    container.dispatchEvent(new WheelEvent('wheel', { deltaY: -100, cancelable: true }))

    expect(fakes()[0]!.zoomScroll.stepZoom.mock.calls).toEqual([[1], [-1]])
    expect(fakes()[0]!.zoomScroll.zoom).toHaveBeenCalledTimes(1)
  })
})
