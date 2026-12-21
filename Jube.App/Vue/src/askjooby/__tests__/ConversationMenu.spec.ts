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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import ConversationMenu from '../ConversationMenu.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const links = (): string[] =>
  Array.from(harness!.root.querySelectorAll('a'), (link) => link.textContent!.trim())

describe('ConversationMenu', () => {
  it('is absent until the conversation has an exchange', async () => {
    harness = await mountWith(ConversationMenu, {
      conversationId: 3,
      landlord: true,
      visible: false,
    })

    expect(harness.byTestId('conversation-menu')).toBeNull()
  })

  it('offers the transcript to anyone and the audit only to a landlord', async () => {
    harness = await mountWith(ConversationMenu, {
      conversationId: 3,
      landlord: false,
      visible: true,
    })

    expect(links()).toEqual(['Download chat transcript'])

    harness.unmount()
    harness = await mountWith(ConversationMenu, {
      conversationId: 3,
      landlord: true,
      visible: true,
    })

    expect(links()).toHaveLength(2)
  })
})
