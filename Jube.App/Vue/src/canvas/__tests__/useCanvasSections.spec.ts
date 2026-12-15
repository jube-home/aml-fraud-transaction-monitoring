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

import { nextTick, reactive, ref, type Ref } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createPinia } from 'pinia'
import { createI18nInstance } from '../../i18n'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'

const route = vi.hoisted(() => ({ query: {} as Record<string, unknown> }))
const router = vi.hoisted(() => ({ replace: vi.fn() }))
const scrollToSection = vi.hoisted(() => vi.fn())
const get = vi.hoisted(() => vi.fn())
const put = vi.hoisted(() => vi.fn())

vi.mock('vue-router', () => ({
  useRoute: () => reactive(route),
  useRouter: () => router,
}))

vi.mock('../scroll', () => ({ scrollToSection }))

vi.mock('../../preferences/api', async (original) => ({
  ...(await original<typeof import('../../preferences/api')>()),
  preferenceApi: { get, put },
}))

import { useCanvasSections } from '../useCanvasSections'

const ids = ['alpha', 'beta', 'gamma'] as const
const open = { alpha: true, beta: true, gamma: true }

let hosted: HostedSetup<ReturnType<typeof useCanvasSections<(typeof ids)[number]>>> | undefined

beforeEach(() => {
  route.query = {}
  router.replace.mockReset()
  scrollToSection.mockReset()
  get.mockReset().mockResolvedValue(null)
  put.mockReset().mockResolvedValue({})
})

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
})

function mount(ready: Ref<boolean> = ref(false)) {
  hosted = runInApp(
    () => useCanvasSections('integrity', ids, ready),
    [createI18nInstance(), createPinia(), [VueQueryPlugin, { queryClient: new QueryClient() }]],
  )

  return hosted.result
}

const collapsed = (...names: string[]) =>
  get.mockResolvedValue({
    key: 'collapsedCards',
    json: JSON.stringify(names.map((name) => `integrity:${name}`)),
  })

describe('useCanvasSections', () => {
  it('starts with every section open', () => {
    expect({ ...mount().opened.value }).toEqual(open)
  })

  it('keeps closed the sections the user collapsed on this canvas', async () => {
    collapsed('beta')
    const result = mount()

    await vi.waitFor(() => expect(result.opened.value.beta).toBe(false))
    expect(result.opened.value.alpha).toBe(true)
  })

  it('remembers a section the user collapses', async () => {
    const result = mount()

    result.opened.value.gamma = false

    await vi.waitFor(() =>
      expect(put).toHaveBeenCalledWith('collapsedCards', '["integrity:gamma"]'),
    )
  })

  it('opens a section, records it in the address and scrolls to it when picked', async () => {
    collapsed('beta')
    route.query = { tab: 'x' }
    const result = mount()
    await vi.waitFor(() => expect(result.opened.value.beta).toBe(false))

    result.pick('beta')

    await vi.waitFor(() => expect(result.opened.value.beta).toBe(true))
    expect(router.replace).toHaveBeenCalledWith({ query: { tab: 'x', section: 'beta' } })
    expect(scrollToSection).toHaveBeenCalledWith('beta')
  })

  it('ignores a pick that is not one of its sections', async () => {
    const result = mount()

    result.pick('delta')
    await nextTick()

    expect(router.replace).not.toHaveBeenCalled()
    expect(scrollToSection).not.toHaveBeenCalled()
  })

  it('scrolls to the section named in the address once the page is ready, and only once', async () => {
    route.query = { section: 'gamma' }
    const ready = ref(false)
    mount(ready)

    expect(scrollToSection).not.toHaveBeenCalled()

    ready.value = true
    await vi.waitFor(() => expect(scrollToSection).toHaveBeenCalledTimes(1))

    ready.value = false
    ready.value = true
    await new Promise((resolve) => setTimeout(resolve, 0))

    expect(scrollToSection).toHaveBeenCalledTimes(1)
  })

  it('scrolls nowhere when the address names an unknown section', async () => {
    route.query = { section: 'nope' }
    mount(ref(true))

    await new Promise((resolve) => setTimeout(resolve, 0))

    expect(scrollToSection).not.toHaveBeenCalled()
  })
})
