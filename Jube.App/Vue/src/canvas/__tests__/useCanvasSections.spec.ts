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

import { nextTick, reactive, ref } from 'vue'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { runInApp } from '../../test-support/runInApp'

const route = vi.hoisted(() => ({ query: {} as Record<string, unknown> }))
const router = vi.hoisted(() => ({ replace: vi.fn() }))
const scrollToSection = vi.hoisted(() => vi.fn())

vi.mock('vue-router', () => ({
  useRoute: () => reactive(route),
  useRouter: () => router,
}))

vi.mock('../scroll', () => ({ scrollToSection }))

import { useCanvasSections } from '../useCanvasSections'

const ids = ['alpha', 'beta', 'gamma'] as const
const closed = { alpha: false, beta: false, gamma: false }

beforeEach(() => {
  route.query = {}
  router.replace.mockReset()
  scrollToSection.mockReset()
})

describe('useCanvasSections', () => {
  it('starts with the sections as given', () => {
    const { result } = runInApp(() =>
      useCanvasSections(ids, { ...closed, alpha: true }, ref(false)),
    )

    expect(result.opened.value).toEqual({ alpha: true, beta: false, gamma: false })
  })

  it('opens a section, records it in the address and scrolls to it when picked', async () => {
    route.query = { tab: 'x' }
    const { result } = runInApp(() => useCanvasSections(ids, closed, ref(false)))

    result.pick('beta')
    await nextTick()
    await nextTick()

    expect(result.opened.value.beta).toBe(true)
    expect(router.replace).toHaveBeenCalledWith({ query: { tab: 'x', section: 'beta' } })
    expect(scrollToSection).toHaveBeenCalledWith('beta')
  })

  it('ignores a pick that is not one of its sections', async () => {
    const { result } = runInApp(() => useCanvasSections(ids, closed, ref(false)))

    result.pick('delta')
    await nextTick()

    expect(router.replace).not.toHaveBeenCalled()
    expect(scrollToSection).not.toHaveBeenCalled()
    expect(result.opened.value).toEqual(closed)
  })

  it('opens the section named in the address once the page is ready, and only once', async () => {
    route.query = { section: 'gamma' }
    const ready = ref(false)
    const { result } = runInApp(() => useCanvasSections(ids, closed, ready))

    expect(result.opened.value.gamma).toBe(false)

    ready.value = true
    await new Promise((resolve) => setTimeout(resolve, 0))

    expect(result.opened.value.gamma).toBe(true)
    expect(scrollToSection).toHaveBeenCalledTimes(1)

    ready.value = false
    ready.value = true
    await new Promise((resolve) => setTimeout(resolve, 0))

    expect(scrollToSection).toHaveBeenCalledTimes(1)
  })

  it('opens nothing when the address names an unknown section', async () => {
    route.query = { section: 'nope' }
    const { result } = runInApp(() => useCanvasSections(ids, closed, ref(true)))

    await new Promise((resolve) => setTimeout(resolve, 0))

    expect(result.opened.value).toEqual(closed)
    expect(scrollToSection).not.toHaveBeenCalled()
  })
})
