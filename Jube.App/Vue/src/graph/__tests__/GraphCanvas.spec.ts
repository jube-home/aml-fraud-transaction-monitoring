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
import { nextTick } from 'vue'
import GraphCanvas from '../GraphCanvas.vue'
import { createI18nInstance, loadLocale } from '../../i18n'
import { mountVapor, type MountedVapor } from '../../test-support/mountVapor'

const fit = vi.hoisted(() => vi.fn<() => void>())

vi.mock('../../components/useSvgViewport', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../components/useSvgViewport')>()),
  useSvgViewport: () => ({
    fit,
    zoomBy: vi.fn<() => void>(),
    dragging: { value: false },
    onPointerDown: vi.fn<() => void>(),
    onPointerMove: vi.fn<() => void>(),
    onPointerUp: vi.fn<() => void>(),
    onKey: vi.fn<() => void>(),
  }),
}))

let mounted: MountedVapor | undefined

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

describe('the graph canvas shape', () => {
  it('refits and reports the shape only when the rounded ratio changes', async () => {
    let width = 800
    let resized: () => void = () => undefined

    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockImplementation(() => width)
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(440)
    vi.stubGlobal(
      'ResizeObserver',
      class {
        constructor(callback: () => void) {
          resized = callback
        }
        observe() {}
        disconnect() {}
      },
    )

    const i18n = createI18nInstance()
    await loadLocale(i18n.global, 'en')

    mounted = mountVapor(GraphCanvas, {
      props: { svg: null, selected: null, selectedEdge: null, hidden: [], emphasised: [] },
      events: ['shape'],
      plugins: [i18n],
    })
    await nextTick()
    await nextTick()
    fit.mockClear()

    width = 820
    resized()

    expect(fit).not.toHaveBeenCalled()
    expect(mounted.emitted.shape).toEqual([[2]])

    width = 1200
    resized()

    expect(fit).toHaveBeenCalledTimes(1)
    expect(mounted.emitted.shape).toEqual([[2], [3]])
  })
})
