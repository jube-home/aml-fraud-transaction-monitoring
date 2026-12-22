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

import { createApp, defineComponent, h, inject, nextTick, reactive } from 'vue'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { RouteLocationNormalized } from 'vue-router'
import { runInApp } from '../../test-support/runInApp'
import { storyPathOwnerKey } from '../storyPathOwnerKey'

const route = vi.hoisted(() => ({ query: {} as Record<string, unknown> }))
const router = vi.hoisted(() => ({ replace: vi.fn() }))

const live = reactive(route)

vi.mock('vue-router', () => ({
  useRoute: () => live,
  useRouter: () => router,
}))

import { useStoryPath } from '../useStoryPath'

const location = (path?: string) =>
  ({ query: path === undefined ? {} : { path } }) as unknown as RouteLocationNormalized

beforeEach(() => {
  live.query = {}
  router.replace.mockReset()
})

describe('useStoryPath', () => {
  it('starts from the path in the address', () => {
    live.query = { path: 'a>b' }

    const { result } = runInApp(() => useStoryPath())

    expect(result.start.value).toBe('a>b')
    expect(result.generation.value).toBe(0)
  })

  it('starts from nothing when the address has no path', () => {
    const { result } = runInApp(() => useStoryPath())

    expect(result.start.value).toBeUndefined()
  })

  it('writes a remembered path into the address and keeps the other query values', () => {
    live.query = { tab: 'x' }
    const { result } = runInApp(() => useStoryPath())

    result.remember('a>b')

    expect(router.replace).toHaveBeenCalledWith({ query: { tab: 'x', path: 'a>b' } })
  })

  it('removes the path from the address when the remembered path is empty', () => {
    live.query = { path: 'a' }
    const { result } = runInApp(() => useStoryPath())

    result.remember('')

    expect(router.replace).toHaveBeenCalledWith({ query: { path: undefined } })
  })

  it('moves to a path that changed in the address from outside and counts a new generation', async () => {
    const { result } = runInApp(() => useStoryPath())

    live.query = { path: 'elsewhere' }
    await nextTick()

    expect(result.start.value).toBe('elsewhere')
    expect(result.generation.value).toBe(1)
  })

  it('does not restart when the address change is the path it just wrote', async () => {
    const { result } = runInApp(() => useStoryPath())

    result.remember('a>b')
    live.query = { path: 'a>b' }
    await nextTick()

    expect(result.generation.value).toBe(0)
  })

  it('tells descendants it owns the path it last wrote and no other', () => {
    let owner: ((to: RouteLocationNormalized) => boolean) | undefined
    let story!: ReturnType<typeof useStoryPath>

    const child = defineComponent({
      setup() {
        owner = inject(storyPathOwnerKey, undefined)

        return () => h('span')
      },
    })

    const parent = defineComponent({
      setup() {
        story = useStoryPath()

        return () => h(child)
      },
    })

    const app = createApp(parent)

    app.mount(document.createElement('div'))
    story.remember('a>b')

    expect(owner?.(location('a>b'))).toBe(true)
    expect(owner?.(location('other'))).toBe(false)
    expect(owner?.(location())).toBe(false)

    story.remember('')

    expect(owner?.(location())).toBe(true)

    app.unmount()
  })
})
