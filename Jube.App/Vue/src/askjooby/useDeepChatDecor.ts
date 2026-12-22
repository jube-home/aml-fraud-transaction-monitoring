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

import { onBeforeUnmount } from 'vue'
import { useI18n } from 'vue-i18n'
import { installDeepChatMarkdown } from './deepChatMarkdown'
import { highlightCodeBlocks } from './highlight'
import { renderTaskLists } from './taskLists'

export function useDeepChatDecor() {
  installDeepChatMarkdown()

  const { t } = useI18n()
  let observer: MutationObserver | undefined

  function decorate(element: HTMLElement, extra?: (root: ShadowRoot) => void): void {
    const apply = (): void => {
      const root = element.shadowRoot

      if (!root) return

      extra?.(root)

      root.querySelectorAll<HTMLElement>('#messages, .messages').forEach((log) => {
        log.setAttribute('role', 'log')
        log.setAttribute('aria-live', 'polite')
        log.setAttribute('aria-relevant', 'additions')
        log.setAttribute('aria-label', t('askJooby.conversationLog'))
      })

      renderTaskLists(root)
      void highlightCodeBlocks(root)
    }

    observer?.disconnect()
    observer = new MutationObserver(apply)
    requestAnimationFrame(() => {
      if (!element.shadowRoot) return

      apply()
      observer?.observe(element.shadowRoot, { childList: true, subtree: true })
    })
  }

  onBeforeUnmount(() => observer?.disconnect())

  return { decorate }
}
