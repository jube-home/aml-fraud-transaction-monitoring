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

export interface Box {
  x: number
  y: number
  width: number
  height: number
}

export interface ViewboxLike extends Box {
  scale: number
  inner: Box
  outer: { width: number; height: number }
}

export interface FitCanvas {
  zoom: (value: string | number, center?: string) => void
  viewbox: (box?: Box) => ViewboxLike
}

export interface FitMargin {
  left: number
  right: number
  top: number
  bottom: number
}

export interface FitResult {
  x: number
  y: number
  scale: number
}

export const fitMargin: FitMargin = { left: 104, right: 120, top: 24, bottom: 56 }

export function fitWithMargins(canvas: FitCanvas, margin: FitMargin = fitMargin): FitResult | null {
  canvas.zoom('fit-viewport')

  const { inner, outer } = canvas.viewbox()

  if (inner.width <= 0 || inner.height <= 0 || outer.width <= 0 || outer.height <= 0) return null

  const scale = Math.min(
    1,
    (outer.width - margin.left - margin.right) / inner.width,
    (outer.height - margin.top - margin.bottom) / inner.height,
  )

  if (!(scale > 0)) return null

  const x = inner.x - margin.left / scale
  const y = inner.y - margin.top / scale

  canvas.viewbox({ x, y, width: outer.width / scale, height: outer.height / scale })

  return { x, y, scale }
}

export function isStillFitted(current: ViewboxLike, fitted: FitResult): boolean {
  return (
    Math.abs(current.x - fitted.x) < 0.5 &&
    Math.abs(current.y - fitted.y) < 0.5 &&
    Math.abs(current.scale - fitted.scale) < 0.001
  )
}
