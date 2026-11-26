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

import { onScopeDispose, ref, watch } from 'vue'
import { useQueryClient } from '@tanstack/vue-query'
import { decisionKey } from '../cases/detail/decisionApi'
import { eventStreamStatus } from '../events/appEvents'
import { instanceKey } from './instanceApi'
import { searchKey } from './searchApi'
import { taskListKey } from './taskApi'
import { queryKeys } from '../api/queryKeys'

export const safetyNetMilliseconds = 60_000

export function useProcessRefresh(caseId?: () => number | null) {
  const client = useQueryClient()
  const refreshing = ref(false)

  function invalidate(): Promise<unknown> {
    const id = caseId?.() ?? null
    const options = { cancelRefetch: false }

    return Promise.all([
      client.invalidateQueries({ queryKey: taskListKey }, options),
      client.invalidateQueries({ queryKey: instanceKey }, options),
      client.invalidateQueries({ queryKey: searchKey }, options),
      ...(id === null
        ? []
        : [
            client.invalidateQueries({ queryKey: decisionKey(id) }, options),
            client.invalidateQueries({ queryKey: queryKeys.service('Case') }, options),
          ]),
    ])
  }

  async function refresh(): Promise<void> {
    if (refreshing.value) return

    refreshing.value = true

    try {
      await invalidate()
    } finally {
      refreshing.value = false
    }
  }

  function refreshQuietly(): void {
    void invalidate()
  }

  const stop = watch(eventStreamStatus, (next, previous) => {
    if (next === 'open' && previous !== 'open') refreshQuietly()
  })

  function onFocus(): void {
    refreshQuietly()
  }

  function onVisible(): void {
    if (document.visibilityState === 'visible') refreshQuietly()
  }

  window.addEventListener('focus', onFocus)
  document.addEventListener('visibilitychange', onVisible)

  onScopeDispose(() => {
    stop()
    window.removeEventListener('focus', onFocus)
    document.removeEventListener('visibilitychange', onVisible)
  })

  return { refresh, refreshing }
}
