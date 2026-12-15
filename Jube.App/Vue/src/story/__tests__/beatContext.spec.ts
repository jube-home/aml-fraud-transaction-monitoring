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

import { afterEach, describe, expect, it } from 'vitest'
import { createApp, defineComponent, h, nextTick, ref, type App } from 'vue'
import {
  provideBeatContexts,
  provideBeatId,
  useBeatContext,
  type BeatContexts,
} from '../beatContext'

let app: App | undefined

afterEach(() => {
  app?.unmount()
  app = undefined
})

interface Held {
  count: number
}

function mount(setup: () => () => ReturnType<typeof h>): void {
  app = createApp(defineComponent({ setup }))
  app.mount(document.createElement('div'))
}

function holder(sink: (held: Held) => void) {
  return defineComponent({
    setup() {
      sink(useBeatContext<Held>('probe', () => ({ count: 0 })))

      return () => h('span')
    },
  })
}

function beat(id: string, child: ReturnType<typeof holder>) {
  return defineComponent({
    setup() {
      provideBeatId(id)

      return () => h(child)
    },
  })
}

describe('beatContext', () => {
  it('gives a plain local object when no spine is above', () => {
    const seen: Held[] = []
    const probe = holder((held) => seen.push(held))

    mount(() => () => h('div', [h(probe), h(probe)]))

    expect(seen).toHaveLength(2)
    expect(seen[0]).not.toBe(seen[1])
    expect(seen[0]!.count).toBe(0)
  })

  it('keeps the context of a beat while its content unmounts and mounts again', async () => {
    const seen: Held[] = []
    const shown = ref(true)
    const inner = beat(
      'dashboard',
      holder((held) => seen.push(held)),
    )

    mount(() => {
      provideBeatContexts()

      return () => (shown.value ? h(inner) : h('i'))
    })

    seen[0]!.count = 3
    shown.value = false
    await nextTick()
    shown.value = true
    await nextTick()

    expect(seen).toHaveLength(2)
    expect(seen[1]).toBe(seen[0])
    expect(seen[1]!.count).toBe(3)
  })

  it('drops the context of a beat that has left the spine', async () => {
    const seen: Held[] = []
    const shown = ref(true)
    let contexts: BeatContexts | undefined
    const inner = beat(
      'dashboard',
      holder((held) => seen.push(held)),
    )

    mount(() => {
      contexts = provideBeatContexts()

      return () => (shown.value ? h(inner) : h('i'))
    })

    seen[0]!.count = 3
    shown.value = false
    await nextTick()
    contexts!.keep(['directory'])
    shown.value = true
    await nextTick()

    expect(seen[1]).not.toBe(seen[0])
    expect(seen[1]!.count).toBe(0)
  })

  it('keeps separate contexts for different beats and for a nested spine', () => {
    const seen: Held[] = []
    const probe = holder((held) => seen.push(held))
    const nested = defineComponent({
      setup() {
        provideBeatContexts()

        return () => h(beat('dashboard', probe))
      },
    })

    mount(() => {
      provideBeatContexts()

      return () => h('div', [h(beat('dashboard', probe)), h(beat('tile', probe)), h(nested)])
    })

    expect(new Set(seen).size).toBe(3)
  })
})
