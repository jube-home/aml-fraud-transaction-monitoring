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

import { createApp, defineComponent, h, inject, nextTick, provide, ref } from 'vue'
import { describe, expect, it, vi } from 'vitest'
import type { RouteLocationNormalized } from 'vue-router'
import { hubStoryKey, type HubStory } from '../hubStoryKey'
import { storyPathOwnerKey } from '../storyPathOwnerKey'

const router = vi.hoisted(() => ({ replace: vi.fn() }))

vi.mock('vue-router', () => ({
  useRoute: () => ({ query: {} }),
  useRouter: () => router,
}))

import { useStoryPath } from '../useStoryPath'

const location = (path?: string) =>
  ({ query: path === undefined ? {} : { path } }) as unknown as RouteLocationNormalized

function inHub(inner: string | undefined) {
  const current = ref(inner)
  const write = vi.fn()
  const hub: HubStory = {
    lead: () => [],
    reopen: () => undefined,
    inner: () => current.value,
    write,
  }
  let story!: ReturnType<typeof useStoryPath>
  let owner: ((to: RouteLocationNormalized) => boolean) | undefined

  const grandchild = defineComponent({
    setup() {
      owner = inject(storyPathOwnerKey, undefined)

      return () => h('span')
    },
  })

  const child = defineComponent({
    setup() {
      story = useStoryPath()

      return () => h(grandchild)
    },
  })

  const app = createApp(
    defineComponent({
      setup() {
        provide(hubStoryKey, hub)

        return () => h(child)
      },
    }),
  )

  app.mount(document.createElement('div'))

  return { story, current, write, owner: () => owner, unmount: () => app.unmount() }
}

describe('useStoryPath inside a hub', () => {
  it('starts from the inner address the hub holds and never touches the query itself', () => {
    const host = inHub('family:Engine')

    expect(host.story.start.value).toBe('family:Engine')
    expect(host.story.generation.value).toBe(0)

    host.story.remember('family:Engine,area:Http')

    expect(host.write).toHaveBeenCalledWith('family:Engine,area:Http')
    expect(router.replace).not.toHaveBeenCalled()
    host.unmount()
  })

  it('moves to an inner address changed from outside and counts a new generation', async () => {
    const host = inHub(undefined)

    host.current.value = 'family:Logs'
    await nextTick()

    expect(host.story.start.value).toBe('family:Logs')
    expect(host.story.generation.value).toBe(1)
    host.unmount()
  })

  it('does not restart when the change is the address it just wrote', async () => {
    const host = inHub(undefined)

    host.story.remember('family:Logs')
    host.current.value = 'family:Logs'
    await nextTick()

    expect(host.story.generation.value).toBe(0)
    host.unmount()
  })

  it('owns the inner part of a hub address and no other', () => {
    const host = inHub(undefined)

    host.story.remember('a>b')

    expect(host.owner()?.(location('section:graphs~a>b'))).toBe(true)
    expect(host.owner()?.(location('section:graphs~other'))).toBe(false)
    expect(host.owner()?.(location('section:graphs'))).toBe(false)

    host.story.remember('')

    expect(host.owner()?.(location('section:graphs'))).toBe(true)
    host.unmount()
  })
})
