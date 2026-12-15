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
import { describe, expect, it } from 'vitest'
import { createApp, defineComponent, h, inject, ref, type Ref } from 'vue'
import { changedFieldsKey } from '../changedKey'

describe('changedFieldsKey', () => {
  it('hands a descendant the very ref a host provided', () => {
    const changed = ref(['name'])
    let received: Ref<string[]> | undefined

    const child = defineComponent({
      setup() {
        received = inject(changedFieldsKey)

        return () => h('span')
      },
    })

    createApp(defineComponent({ render: () => h(child) }))
      .provide(changedFieldsKey, changed)
      .mount(document.createElement('div'))

    expect(received).toBe(changed)
  })
})
