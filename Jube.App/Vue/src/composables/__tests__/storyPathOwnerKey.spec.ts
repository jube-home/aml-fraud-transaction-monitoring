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

import { createApp, defineComponent, h, inject, provide } from 'vue'
import { describe, expect, it } from 'vitest'
import { storyPathOwnerKey, type StoryPathOwner } from '../storyPathOwnerKey'

describe('storyPathOwnerKey', () => {
  it('is a symbol named for the story path owner', () => {
    expect(typeof storyPathOwnerKey).toBe('symbol')
    expect(storyPathOwnerKey.description).toBe('storyPathOwner')
  })

  it('carries an owner function from a provider to a descendant', () => {
    const owner: StoryPathOwner = () => true
    let received: StoryPathOwner | undefined

    const child = defineComponent({
      setup() {
        received = inject(storyPathOwnerKey)

        return () => h('span')
      },
    })

    const parent = defineComponent({
      setup() {
        provide(storyPathOwnerKey, owner)

        return () => h(child)
      },
    })

    const host = document.createElement('div')
    const app = createApp(parent)

    app.mount(host)

    expect(received).toBe(owner)

    app.unmount()
  })
})
