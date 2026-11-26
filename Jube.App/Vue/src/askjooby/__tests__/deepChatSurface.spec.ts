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

import type { DeepChat } from 'deep-chat'
import { describe, expect, it, vi } from 'vitest'
import { createDeepChatSurface } from '../deepChatSurface'

function element(messageCount = 0) {
  return {
    addMessage: vi.fn(),
    getMessages: vi.fn(() => new Array<unknown>(messageCount)),
    updateMessage: vi.fn(),
    clearMessages: vi.fn(),
    scrollToBottom: vi.fn(),
  }
}

describe('createDeepChatSurface', () => {
  it('adds a message with its role, text and html and returns its index', () => {
    const chat = element(3)

    const index = createDeepChatSurface(chat as unknown as DeepChat).add({
      role: 'ai',
      text: 'hello',
      html: '<b>hello</b>',
    })

    expect(chat.addMessage).toHaveBeenCalledWith({
      role: 'ai',
      text: 'hello',
      html: '<b>hello</b>',
    })
    expect(index).toBe(2)
  })

  it('updates the message at the given index', () => {
    const chat = element()
    const message = { role: 'ai', text: 'changed' }

    createDeepChatSurface(chat as unknown as DeepChat).update(4, message as never)

    expect(chat.updateMessage).toHaveBeenCalledWith(message, 4)
  })

  it('clears the history together with the introduction', () => {
    const chat = element()

    createDeepChatSurface(chat as unknown as DeepChat).clear()

    expect(chat.clearMessages).toHaveBeenCalledWith(true)
  })

  it('scrolls the chat to the bottom', () => {
    const chat = element()

    createDeepChatSurface(chat as unknown as DeepChat).scrollToBottom()

    expect(chat.scrollToBottom).toHaveBeenCalledTimes(1)
  })
})
