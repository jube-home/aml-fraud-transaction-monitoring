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

import { computed, watch, type ComputedRef } from 'vue'
import { useRouter } from 'vue-router'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { platformHoldApi, platformHoldStatusKey, shellStatusInterval } from './platformHoldApi'
import { createPlatformHoldHandler, notePlatformHold, platformHeld } from './platformHoldState'

export function usePlatformHoldWatch(): { clear: ComputedRef<boolean> } {
  const router = useRouter()
  const client = useQueryClient()
  const react = createPlatformHoldHandler(router, client)

  const status = useQuery({
    queryKey: platformHoldStatusKey,
    queryFn: () => platformHoldApi.status(),
    refetchInterval: shellStatusInterval,
    retry: false,
    staleTime: 0,
  })

  watch(
    () => status.dataUpdatedAt.value,
    () => {
      const held = status.data.value?.held

      if (held === true) react()
      if (held === false) notePlatformHold(false)
    },
    { immediate: true },
  )

  watch(platformHeld, (now, before) => {
    if (before && !now) void client.invalidateQueries()
  })

  return {
    clear: computed(() => status.isFetched.value && status.data.value?.held !== true),
  }
}
