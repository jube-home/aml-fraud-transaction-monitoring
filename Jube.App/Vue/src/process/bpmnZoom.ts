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

export interface ZoomScrollLike {
  zoom: (delta: number, position: { x: number; y: number }) => void
  stepZoom: (delta: number) => void
}

export interface ZoomHandle {
  zoomIn: () => void
  zoomOut: () => void
  detach: () => void
}

const scale = 0.75
const pixelStep = 0.02
const lineStep = 0.32

export function attachZoom(
  container: HTMLElement,
  services: { zoomScroll: () => ZoomScrollLike | null },
): ZoomHandle {
  function wheel(event: WheelEvent): void {
    if (event.shiftKey || event.deltaY === 0) return

    if ((event.target as Element | null)?.closest?.('.djs-scrollable')) return

    const zoomScroll = services.zoomScroll()

    if (zoomScroll === null) return

    event.preventDefault()
    event.stopPropagation()

    const frame = container.getBoundingClientRect()
    const factor = -scale * (event.deltaMode === 0 ? pixelStep : lineStep)

    zoomScroll.zoom(Math.hypot(event.deltaX, event.deltaY) * Math.sign(event.deltaY) * factor, {
      x: event.clientX - frame.left,
      y: event.clientY - frame.top,
    })
  }

  const options = { capture: true, passive: false }

  container.addEventListener('wheel', wheel, options)

  return {
    zoomIn: () => services.zoomScroll()?.stepZoom(1),
    zoomOut: () => services.zoomScroll()?.stepZoom(-1),
    detach: () => container.removeEventListener('wheel', wheel, options),
  }
}
