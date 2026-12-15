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

import { onUnmounted, ref, shallowRef, type Ref } from 'vue'
import { createJubeModule, type Titles } from './paletteModule'
import type { ElementLike, Services } from './moddleAccess'
import { attachZoom, type ZoomHandle, type ZoomScrollLike } from '../bpmnZoom'
import { fitWithMargins, isStillFitted, type FitCanvas, type FitResult } from './fitView'

interface BusLike {
  on: (event: string, callback: (event: { newSelection?: ElementLike[] }) => void) => void
}

interface CanvasLike extends FitCanvas {
  scrollToElement: (element: ElementLike) => void
  getRootElement: () => ElementLike
}

interface RegistryLike {
  get: (id: string) => ElementLike | undefined
  getAll: () => ElementLike[]
}

interface SelectionLike {
  select: (element: ElementLike) => void
}

interface CommandStackLike {
  undo: () => void
  redo: () => void
  canUndo: () => boolean
  canRedo: () => boolean
}

export interface ModelerLike {
  importXML: (xml: string) => Promise<unknown>
  saveXML: (options: { format: boolean }) => Promise<{ xml?: string }>
  get: <T = unknown>(name: string) => T
  destroy: () => void
}

export interface ModelerHandle {
  modeler: Ref<ModelerLike | null>
  selected: Ref<ElementLike | null>
  root: Ref<ElementLike | null>
  elements: Ref<ElementLike[]>
  revision: Ref<number>
  canUndo: Ref<boolean>
  canRedo: Ref<boolean>
  failed: Ref<boolean>
  loading: Ref<boolean>
  services: () => Services | null
  load: (xml: string) => Promise<boolean>
  exportXml: () => Promise<string | null>
  undo: () => void
  redo: () => void
  fit: () => void
  zoomIn: () => void
  zoomOut: () => void
  focus: (id: string) => boolean
  exists: (id: string) => boolean
}

export function useBpmnModeler(
  container: Ref<HTMLElement | null>,
  titles: () => Titles,
): ModelerHandle {
  const modeler = shallowRef<ModelerLike | null>(null)
  const selected = shallowRef<ElementLike | null>(null)
  const root = shallowRef<ElementLike | null>(null)
  const elements = shallowRef<ElementLike[]>([])
  const revision = ref(0)
  const canUndo = ref(false)
  const canRedo = ref(false)
  const failed = ref(false)
  const loading = ref(true)
  let generation = 0
  let fitted: FitResult | null = null
  let observer: ResizeObserver | null = null
  let zoom: ZoomHandle | null = null

  function fitCanvas(): void {
    const current = modeler.value

    if (current === null) return

    fitted = fitWithMargins(current.get<CanvasLike>('canvas'))
  }

  function refitIfUntouched(): void {
    const current = modeler.value

    if (current === null || fitted === null) return

    if (isStillFitted(current.get<CanvasLike>('canvas').viewbox(), fitted)) fitCanvas()
  }

  function refresh(): void {
    const current = modeler.value

    if (current === null) return

    const stack = current.get<CommandStackLike>('commandStack')

    canUndo.value = stack.canUndo()
    canRedo.value = stack.canRedo()
    root.value = current.get<CanvasLike>('canvas').getRootElement()
    elements.value = current
      .get<RegistryLike>('elementRegistry')
      .getAll()
      .filter((element) => element.labelTarget === undefined)
    revision.value++
  }

  async function create(): Promise<ModelerLike | null> {
    const [{ default: Modeler }, { default: camunda }, { default: jube }] = await Promise.all([
      import('bpmn-js/lib/Modeler'),
      import('camunda-bpmn-moddle/resources/camunda.json'),
      import('./jubeModdle.json'),
      import('bpmn-js/dist/assets/diagram-js.css'),
      import('bpmn-js/dist/assets/bpmn-js.css'),
      import('bpmn-js/dist/assets/bpmn-font/css/bpmn.css'),
    ])

    if (container.value === null) return null

    const created = new Modeler({
      container: container.value,
      additionalModules: [createJubeModule(titles())],
      moddleExtensions: { camunda, jube },
    }) as unknown as ModelerLike

    const bus = created.get<BusLike>('eventBus')

    bus.on('selection.changed', (event) => {
      selected.value = event.newSelection?.[0] ?? null
    })
    bus.on('commandStack.changed', refresh)
    bus.on('elements.changed', () => {
      revision.value++
    })

    zoom = attachZoom(container.value, {
      zoomScroll: () => created.get<ZoomScrollLike | undefined>('zoomScroll') ?? null,
    })

    if (typeof ResizeObserver !== 'undefined') {
      observer = new ResizeObserver(refitIfUntouched)
      observer.observe(container.value)
    }

    return created
  }

  async function load(xml: string): Promise<boolean> {
    const mine = ++generation

    loading.value = true
    failed.value = false

    try {
      modeler.value ??= await create()

      const current = modeler.value

      if (current === null || mine !== generation) return false

      await current.importXML(xml)

      if (mine !== generation) return false

      selected.value = null
      fitCanvas()
      refresh()

      return true
    } catch {
      if (mine === generation) failed.value = true

      return false
    } finally {
      if (mine === generation) loading.value = false
    }
  }

  async function exportXml(): Promise<string | null> {
    if (modeler.value === null) return null

    try {
      const { xml } = await modeler.value.saveXML({ format: true })

      return xml ?? null
    } catch {
      return null
    }
  }

  function services(): Services | null {
    const current = modeler.value

    if (current === null) return null

    return {
      modeling: current.get('modeling'),
      bpmnFactory: current.get('bpmnFactory'),
      elementFactory: current.get('elementFactory'),
    }
  }

  function exists(id: string): boolean {
    return modeler.value?.get<RegistryLike>('elementRegistry').get(id) !== undefined
  }

  function focus(id: string): boolean {
    const current = modeler.value
    const element = current?.get<RegistryLike>('elementRegistry').get(id)

    if (current === null || element === undefined) return false

    const canvas = current.get<CanvasLike>('canvas')

    current.get<SelectionLike>('selection').select(element)
    canvas.zoom(1, 'auto')
    canvas.scrollToElement(element)

    return true
  }

  function undo(): void {
    modeler.value?.get<CommandStackLike>('commandStack').undo()
  }

  function redo(): void {
    modeler.value?.get<CommandStackLike>('commandStack').redo()
  }

  function fit(): void {
    fitCanvas()
  }

  function zoomIn(): void {
    zoom?.zoomIn()
  }

  function zoomOut(): void {
    zoom?.zoomOut()
  }

  onUnmounted(() => {
    generation++
    observer?.disconnect()
    zoom?.detach()
    modeler.value?.destroy()
    modeler.value = null
  })

  return {
    modeler,
    selected,
    root,
    elements,
    revision,
    canUndo,
    canRedo,
    failed,
    loading,
    services,
    load,
    exportXml,
    undo,
    redo,
    fit,
    zoomIn,
    zoomOut,
    focus,
    exists,
  }
}
