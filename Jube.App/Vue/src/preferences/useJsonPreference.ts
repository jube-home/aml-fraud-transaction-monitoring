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

import { computed } from 'vue'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { useToasts } from '../stores/toasts'
import { preferenceApi, preferenceKey, type Preference, type PreferenceKey } from './api'

export function useJsonPreference<T>(
  key: PreferenceKey,
  parse: (json: string | null) => T,
  serialise: (value: T) => string,
) {
  const client = useQueryClient()
  const toasts = useToasts()

  const query = useQuery({
    queryKey: preferenceKey(key),
    queryFn: () => preferenceApi.get(key),
    staleTime: Number.POSITIVE_INFINITY,
    retry: false,
  })

  const value = computed(() => parse(query.data.value?.json ?? null))

  async function set(next: T): Promise<void> {
    const previous = client.getQueryData<Preference | null>(preferenceKey(key))
    const json = serialise(next)

    client.setQueryData(preferenceKey(key), { key, json })

    try {
      await preferenceApi.put(key, json)
    } catch (error) {
      client.setQueryData(preferenceKey(key), previous ?? null)
      toasts.apiError(error)
    }
  }

  return { value, loaded: computed(() => query.isFetched.value), set }
}
