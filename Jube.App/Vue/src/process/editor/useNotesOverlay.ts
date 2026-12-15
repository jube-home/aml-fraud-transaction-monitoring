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

import { watch, type Ref } from 'vue'
import { readDocumentation, type ElementLike } from './moddleAccess'
import type { ModelerHandle } from './useBpmnModeler'

interface OverlaysLike {
  add: (element: ElementLike | string, type: string, config: Record<string, unknown>) => string
  remove: (filter: { type: string }) => void
}

export const notesOverlayType = 'jube-notes'

const shapeKinds = /(Task|Event|Gateway|CallActivity|SubProcess)$/

export function noteElement(text: string): HTMLElement {
  const note = document.createElement('div')

  note.textContent = text
  note.setAttribute('data-testid', 'editor-note-overlay')
  note.style.maxWidth = '200px'
  note.style.padding = '2px 4px'
  note.style.fontSize = '10px'
  note.style.lineHeight = '1.2'
  note.style.whiteSpace = 'pre-wrap'
  note.style.pointerEvents = 'none'
  note.style.background = 'var(--color-base-200, #f3f4f6)'
  note.style.border = '1px solid var(--color-base-300, #d1d5db)'
  note.style.borderRadius = '3px'

  return note
}

export function refreshNotes(
  overlays: OverlaysLike,
  elements: ElementLike[],
  show: boolean,
): number {
  if (typeof overlays?.remove !== 'function') return 0

  overlays.remove({ type: notesOverlayType })

  if (!show) return 0

  let added = 0

  for (const element of elements) {
    const type = element.businessObject.$type.replace(/^bpmn:/, '')

    if (!shapeKinds.test(type)) continue

    const text = readDocumentation(element).trim()

    if (text === '') continue

    overlays.add(element, notesOverlayType, {
      position: { top: (element.height ?? 40) + 4, left: 0 },
      html: noteElement(text),
    })
    added++
  }

  return added
}

export function useNotesOverlay(handle: ModelerHandle, show: Ref<boolean>): void {
  watch(
    () => [show.value, handle.revision.value, handle.modeler.value] as const,
    ([visible, , modeler]) => {
      if (modeler === null) return

      refreshNotes(modeler.get<OverlaysLike>('overlays'), handle.elements.value, visible)
    },
    { flush: 'post' },
  )
}
