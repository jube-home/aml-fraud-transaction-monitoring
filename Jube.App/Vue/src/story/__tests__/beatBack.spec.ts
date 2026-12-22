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
import { createApp, defineComponent, h, nextTick, ref, type App } from 'vue'
import { provideBeatBack, useBeatBack, type BeatBack } from '../beatBack'

let app: App | undefined

afterEach(() => {
  app?.unmount()
  app = undefined
})

function mount(setup: () => void): void {
  app = createApp(defineComponent({ setup: () => (setup(), () => h('div')) }))
  app.mount(document.createElement('div'))
}

describe('beatBack', () => {
  it('reports that nothing is listening when no story provides a slot', () => {
    let listening: boolean | undefined

    mount(() => {
      listening = useBeatBack(() => ({
        label: 'Back',
        testid: 'back',
        run: () => {},
      }))
    })

    expect(listening).toBe(false)
  })

  it('puts the beat back action into the provided slot and clears it when the beat unmounts', async () => {
    const back: BeatBack = { label: 'Back to list', testid: 'beat-back', run: vi.fn() }
    const shown = ref(true)
    let slot: ReturnType<typeof provideBeatBack> | undefined
    let listening: boolean | undefined

    const child = defineComponent({
      setup() {
        listening = useBeatBack(() => back)

        return () => h('span')
      },
    })

    mount(() => {
      slot = provideBeatBack()
    })
    app!.unmount()

    const parent = defineComponent({
      setup() {
        slot = provideBeatBack()

        return () => (shown.value ? h(child) : h('i'))
      },
    })

    app = createApp(parent)
    app.mount(document.createElement('div'))

    expect(listening).toBe(true)
    expect(slot!.value).toEqual(back)

    shown.value = false
    await nextTick()

    expect(slot!.value).toBeUndefined()
  })

  it('ignores a beat that supplies no action and keeps the earlier one', async () => {
    const first: BeatBack = {
      label: 'First',
      testid: 'first',
      run: () => {},
    }
    const source = ref<BeatBack | undefined>(first)
    let slot: ReturnType<typeof provideBeatBack> | undefined

    const child = defineComponent({
      setup() {
        useBeatBack(() => source.value)

        return () => h('span')
      },
    })

    app = createApp(
      defineComponent({
        setup() {
          slot = provideBeatBack()

          return () => h(child)
        },
      }),
    )
    app.mount(document.createElement('div'))
    source.value = undefined
    await nextTick()

    expect(slot!.value).toEqual(first)
  })
})
