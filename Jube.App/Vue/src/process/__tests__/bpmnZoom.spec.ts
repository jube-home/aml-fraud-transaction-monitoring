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
import { attachZoom, type ZoomHandle } from '../bpmnZoom'

const zoomScroll = { zoom: vi.fn(), stepZoom: vi.fn() }
let container: HTMLElement
let handle: ZoomHandle | undefined

function mount(): ZoomHandle {
  container = document.createElement('div')
  container.appendChild(document.createElement('div'))
  handle = attachZoom(container, { zoomScroll: () => zoomScroll })

  return handle
}

function wheel(init: WheelEventInit): WheelEvent {
  const event = new WheelEvent('wheel', { bubbles: true, cancelable: true, ...init })

  container.firstElementChild!.dispatchEvent(event)

  return event
}

afterEach(() => {
  handle?.detach()
  vi.clearAllMocks()
})

describe('attachZoom', () => {
  it('zooms in toward the pointer on a plain wheel up and out on wheel down', () => {
    mount()

    const up = wheel({ deltaY: -100, clientX: 30, clientY: 40 })

    expect(up.defaultPrevented).toBe(true)
    expect(zoomScroll.zoom).toHaveBeenLastCalledWith(expect.any(Number), { x: 30, y: 40 })
    expect(zoomScroll.zoom.mock.lastCall![0]).toBeGreaterThan(0)

    wheel({ deltaY: 100 })

    expect(zoomScroll.zoom.mock.lastCall![0]).toBeLessThan(0)
  })

  it('keeps the wheel from the diagram scrolling and leaves Shift plus wheel alone', () => {
    mount()

    const inner = vi.fn()

    container.firstElementChild!.addEventListener('wheel', inner)
    wheel({ deltaY: -100 })

    expect(inner).not.toHaveBeenCalled()

    const shifted = wheel({ deltaY: -100, shiftKey: true })

    expect(shifted.defaultPrevented).toBe(false)
    expect(inner).toHaveBeenCalledTimes(1)
    expect(zoomScroll.zoom).toHaveBeenCalledTimes(1)
  })

  it('steps with the buttons and stops listening once detached', () => {
    const attached = mount()

    attached.zoomIn()
    attached.zoomOut()

    expect(zoomScroll.stepZoom.mock.calls).toEqual([[1], [-1]])

    attached.detach()
    wheel({ deltaY: -100 })

    expect(zoomScroll.zoom).not.toHaveBeenCalled()
  })
})
