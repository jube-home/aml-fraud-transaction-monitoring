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

import { createApp, defineComponent, h, ref, type Ref } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useDebounced } from '../useDebounced'

let app: ReturnType<typeof createApp> | undefined

function run<T>(source: Ref<T>, milliseconds: number): Ref<T> {
  let settled!: Ref<T>

  app = createApp(
    defineComponent({
      setup() {
        settled = useDebounced(source, milliseconds)

        return () => h('span')
      },
    }),
  )
  app.mount(document.createElement('div'))

  return settled
}

beforeEach(() => {
  vi.useFakeTimers()
})

afterEach(() => {
  app?.unmount()
  app = undefined
  vi.useRealTimers()
})

describe('useDebounced', () => {
  it('starts with the current value of the source', () => {
    expect(run(ref('a'), 100).value).toBe('a')
  })

  it('takes a new value only after the quiet period', async () => {
    const source = ref('a')
    const settled = run(source, 100)

    source.value = 'b'
    await Promise.resolve()
    vi.advanceTimersByTime(99)
    expect(settled.value).toBe('a')

    vi.advanceTimersByTime(1)
    expect(settled.value).toBe('b')
  })

  it('restarts the wait on every change and keeps only the last value', async () => {
    const source = ref('a')
    const settled = run(source, 100)

    source.value = 'b'
    await Promise.resolve()
    vi.advanceTimersByTime(60)
    source.value = 'c'
    await Promise.resolve()
    vi.advanceTimersByTime(60)
    expect(settled.value).toBe('a')

    vi.advanceTimersByTime(40)
    expect(settled.value).toBe('c')
  })

  it('drops a pending change when the host unmounts', async () => {
    const source = ref('a')
    const settled = run(source, 100)

    source.value = 'b'
    await Promise.resolve()
    app?.unmount()
    app = undefined
    vi.advanceTimersByTime(500)

    expect(settled.value).toBe('a')
  })
})
