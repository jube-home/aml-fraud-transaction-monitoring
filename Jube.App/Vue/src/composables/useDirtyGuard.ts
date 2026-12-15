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

import { inject, onBeforeUnmount, onMounted } from 'vue'
import { onBeforeRouteLeave, onBeforeRouteUpdate } from 'vue-router'
import { dirtyScopeKey } from './dirtyScopeKey'
import { storyPathOwnerKey } from './storyPathOwnerKey'
import { useDiscardAsk } from './useDiscardAsk'

export function useDirtyGuard(dirty: { readonly value: boolean }, message: () => string): void {
  const discard = useDiscardAsk()
  const ownsPath = inject(storyPathOwnerKey, undefined)
  const leaveScope = inject(dirtyScopeKey, undefined)?.add(dirty)

  const beforeUnload = (event: BeforeUnloadEvent): void => {
    if (!dirty.value) return

    event.preventDefault()
  }

  onMounted(() => window.addEventListener('beforeunload', beforeUnload))
  onBeforeUnmount(() => {
    window.removeEventListener('beforeunload', beforeUnload)
    leaveScope?.()
  })

  onBeforeRouteLeave((to) => {
    if (!dirty.value) return true

    return discard(message(), to)
  })

  onBeforeRouteUpdate((to, from) => {
    if (!dirty.value || to.query.path === from.query.path || ownsPath?.(to)) return true

    return discard(message(), to)
  })
}
