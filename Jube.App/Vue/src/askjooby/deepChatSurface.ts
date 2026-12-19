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
import type { ChatSurface } from './controller'

const followThreshold = 8

export function createDeepChatSurface(element: DeepChat): ChatSurface {
  let watched: HTMLElement | null = null
  let following = true
  let lastTop = 0

  function watch(): void {
    const found = element.shadowRoot?.querySelector<HTMLElement>('#messages') ?? null

    if (!found || found === watched) return

    watched = found
    following = true
    lastTop = found.scrollTop
    found.addEventListener(
      'wheel',
      (event) => {
        if (event.deltaY < 0) following = false
      },
      { passive: true },
    )
    found.addEventListener(
      'scroll',
      () => {
        const top = found.scrollTop
        const gap = found.scrollHeight - top - found.clientHeight

        if (top < lastTop && gap > 1) following = false
        else if (gap <= followThreshold) following = true

        lastTop = top
      },
      { passive: true },
    )
  }

  return {
    add(message) {
      watch()
      element.addMessage({ role: message.role, text: message.text, html: message.html })

      return element.getMessages().length - 1
    },
    update(index, message) {
      element.updateMessage(message, index)
    },
    clear() {
      following = true
      element.clearMessages(true)
    },
    scrollToBottom(force) {
      watch()

      if (force) following = true

      if (following) element.scrollToBottom()
    },
  }
}
