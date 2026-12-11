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

import { createApp, defineComponent, h, provide, ref, type Ref } from 'vue'
import { createPinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { RouteLocationNormalized } from 'vue-router'
import { useConfirmStore } from '../../stores/confirm'
import { storyPathOwnerKey, type StoryPathOwner } from '../storyPathOwnerKey'

type Guard = (to: RouteLocationNormalized, from: RouteLocationNormalized) => unknown

const guards = vi.hoisted(() => ({
  leave: undefined as Guard | undefined,
  update: undefined as Guard | undefined,
}))

vi.mock('vue-router', () => ({
  onBeforeRouteLeave: (guard: Guard) => {
    guards.leave = guard
  },
  onBeforeRouteUpdate: (guard: Guard) => {
    guards.update = guard
  },
}))

vi.mock('vue-i18n', () => ({
  useI18n: () => ({ t: (key: string) => `t:${key}` }),
}))

import { useDirtyGuard } from '../useDirtyGuard'

const at = (path?: string) =>
  ({ query: path === undefined ? {} : { path } }) as unknown as RouteLocationNormalized

let app: ReturnType<typeof createApp> | undefined
let dirty: Ref<boolean>
let confirm: ReturnType<typeof useConfirmStore>

function mount(owner?: StoryPathOwner): void {
  dirty = ref(false)

  const child = defineComponent({
    setup() {
      useDirtyGuard(dirty, () => 'unsaved changes')

      return () => h('span')
    },
  })

  const parent = defineComponent({
    setup() {
      if (owner) provide(storyPathOwnerKey, owner)

      return () => h(child)
    },
  })

  const pinia = createPinia()

  app = createApp(parent)
  app.use(pinia)
  app.mount(document.createElement('div'))
  confirm = useConfirmStore(pinia)
}

beforeEach(() => {
  guards.leave = undefined
  guards.update = undefined
})

afterEach(() => {
  app?.unmount()
  app = undefined
})

describe('useDirtyGuard', () => {
  it('lets a clean page leave and update without asking', () => {
    mount()

    expect(guards.leave?.(at(), at())).toBe(true)
    expect(guards.update?.(at('a'), at('b'))).toBe(true)
    expect(confirm.request).toBeUndefined()
  })

  it('asks before a dirty page is left, with the discard wording and the page message', async () => {
    mount()
    dirty.value = true

    const answer = guards.leave?.(at(), at()) as Promise<boolean>

    expect(confirm.request).toEqual({
      title: 't:story.discard.title',
      body: 'unsaved changes',
      confirmLabel: 't:story.discard.confirm',
      cancelLabel: 't:story.discard.cancel',
    })

    confirm.answer(true)

    await expect(answer).resolves.toBe(true)
  })

  it('asks once for one navigation however many guards ask, and again for the next', async () => {
    mount()
    dirty.value = true

    const to = at('tile:1')
    const first = guards.update?.(to, at()) as Promise<boolean>

    confirm.answer(true)
    await expect(first).resolves.toBe(true)

    await expect(guards.update?.(to, at()) as Promise<boolean>).resolves.toBe(true)
    expect(confirm.request).toBeUndefined()

    const next = guards.update?.(at('tile:1'), at()) as Promise<boolean>

    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await expect(next).resolves.toBe(false)
  })

  it('refuses to leave when the question is answered no', async () => {
    mount()
    dirty.value = true

    const answer = guards.leave?.(at(), at()) as Promise<boolean>

    confirm.answer(false)

    await expect(answer).resolves.toBe(false)
  })

  it('does not ask when only the path in the address changes and the path is unchanged', () => {
    mount()
    dirty.value = true

    expect(guards.update?.(at('a'), at('a'))).toBe(true)
  })

  it('does not ask when the story path owner claims the new address', () => {
    mount(() => true)
    dirty.value = true

    expect(guards.update?.(at('b'), at('a'))).toBe(true)
  })

  it('asks when a dirty page is updated to an address nobody owns', () => {
    mount(() => false)
    dirty.value = true

    const answer = guards.update?.(at('b'), at('a'))

    expect(answer).toBeInstanceOf(Promise)
    expect(confirm.request?.body).toBe('unsaved changes')
  })

  it('prevents the browser unload only while the page is dirty', () => {
    mount()

    const clean = new Event('beforeunload', { cancelable: true })
    window.dispatchEvent(clean)
    expect(clean.defaultPrevented).toBe(false)

    dirty.value = true

    const unsaved = new Event('beforeunload', { cancelable: true })
    window.dispatchEvent(unsaved)
    expect(unsaved.defaultPrevented).toBe(true)
  })

  it('stops listening for the browser unload once unmounted', () => {
    mount()
    dirty.value = true
    app?.unmount()
    app = undefined

    const unsaved = new Event('beforeunload', { cancelable: true })
    window.dispatchEvent(unsaved)

    expect(unsaved.defaultPrevented).toBe(false)
  })
})
