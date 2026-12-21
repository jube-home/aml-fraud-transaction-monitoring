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

import './tryIt.css'
import type { ElementLike } from './moddleAccess'
import type { ModelerHandle } from './useBpmnModeler'
import type { BacktestResult, DryRunResult } from './tryItApi'

interface CanvasLike {
  addMarker: (id: string, className: string) => void
  removeMarker: (id: string, className: string) => void
}

interface RegistryLike {
  get: (id: string) => ElementLike | undefined
}

interface OverlaysLike {
  add: (element: ElementLike | string, type: string, config: Record<string, unknown>) => string
  remove: (filter: { type: string }) => void
}

export const countOverlayType = 'jube-try-count'
export const visitedClass = 'jube-try-visited'
export const flowClass = 'jube-try-flow'
export const problemClass = 'jube-try-problem'

export function frequencyClass(bucket: number): string {
  return `jube-try-freq-${bucket}`
}

export function frequencyBucket(count: number, total: number): number {
  if (count <= 0 || total <= 0) return 0

  return Math.min(4, Math.max(1, Math.ceil((count / total) * 4)))
}

export function countElement(text: string): HTMLElement {
  const badge = document.createElement('div')

  badge.textContent = text
  badge.setAttribute('data-testid', 'editor-try-count')
  badge.style.padding = '0 4px'
  badge.style.fontSize = '11px'
  badge.style.fontWeight = '600'
  badge.style.pointerEvents = 'none'
  badge.style.background = 'var(--color-base-100, #ffffff)'
  badge.style.border = '1px solid var(--color-base-300, #d1d5db)'
  badge.style.borderRadius = '3px'

  return badge
}

export interface TryItMarkers {
  dryRun: (result: DryRunResult) => void
  backtest: (result: BacktestResult) => void
  clear: () => void
}

export function createMarkers(handle: Pick<ModelerHandle, 'modeler'>): TryItMarkers {
  const placed: [string, string][] = []

  function services(): {
    canvas: CanvasLike
    registry: RegistryLike
    overlays: OverlaysLike
  } | null {
    const modeler = handle.modeler.value

    if (modeler === null) return null

    return {
      canvas: modeler.get<CanvasLike>('canvas'),
      registry: modeler.get<RegistryLike>('elementRegistry'),
      overlays: modeler.get<OverlaysLike>('overlays'),
    }
  }

  function mark(canvas: CanvasLike, registry: RegistryLike, id: string, className: string): void {
    if (registry.get(id) === undefined) return

    canvas.addMarker(id, className)
    placed.push([id, className])
  }

  function clear(): void {
    const found = services()

    if (found === null) return

    for (const [id, className] of placed.splice(0)) {
      if (found.registry.get(id) !== undefined) found.canvas.removeMarker(id, className)
    }

    if (typeof found.overlays?.remove === 'function')
      found.overlays.remove({ type: countOverlayType })
  }

  function dryRun(result: DryRunResult): void {
    clear()

    const found = services()

    if (found === null) return

    for (const step of result.steps)
      mark(found.canvas, found.registry, step.elementId, visitedClass)

    for (const flow of new Set(result.flowsTaken))
      mark(found.canvas, found.registry, flow, flowClass)

    if (result.problem?.elementId)
      mark(found.canvas, found.registry, result.problem.elementId, problemClass)
  }

  function backtest(result: BacktestResult): void {
    clear()

    const found = services()

    if (found === null) return

    const totals = new Map<string, number>()

    for (const branch of result.branches) {
      totals.set(branch.fromElementId, (totals.get(branch.fromElementId) ?? 0) + branch.count)
    }

    for (const branch of result.branches) {
      mark(
        found.canvas,
        found.registry,
        branch.flowId,
        frequencyClass(frequencyBucket(branch.count, totals.get(branch.fromElementId) ?? 0)),
      )

      if (
        found.registry.get(branch.flowId) !== undefined &&
        typeof found.overlays?.add === 'function'
      ) {
        found.overlays.add(branch.flowId, countOverlayType, {
          position: { left: 0, top: 0 },
          html: countElement(String(branch.count)),
        })
      }
    }

    for (const stopped of result.stoppedCases) {
      if (stopped.elementId) mark(found.canvas, found.registry, stopped.elementId, problemClass)
    }
  }

  return { dryRun, backtest, clear }
}
