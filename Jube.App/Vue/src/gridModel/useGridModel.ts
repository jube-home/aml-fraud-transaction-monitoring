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

import { computed, toValue, type MaybeRefOrGetter } from 'vue'
import { useQuery, type QueryClient } from '@tanstack/vue-query'
import { apiLanguage } from '../api/language'
import { queryKeys } from '../api/queryKeys'
import { typeModelCache } from '../api/typeModelCache'
import { gridModelApi } from './api'

function gridModelOptions(area: string) {
  return {
    queryKey: queryKeys.gridModel(area),
    queryFn: () => gridModelApi.model(area),
    ...typeModelCache,
  }
}

export async function prefetchGridModels(
  client: QueryClient,
  wanted: () => boolean = () => true,
): Promise<void> {
  const language = apiLanguage.value
  const queryKey = queryKeys.gridModels()
  const models = await client.fetchQuery({
    queryKey,
    queryFn: gridModelApi.models,
    ...typeModelCache,
  })

  if (!wanted() || apiLanguage.value !== language) return
  if (client.getQueryData(queryKey) === undefined) return

  await Promise.all(
    models.map((model) =>
      client.prefetchQuery({
        ...gridModelOptions(model.area),
        queryFn: () => Promise.resolve(model),
      }),
    ),
  )
}

export function useGridModel(area: MaybeRefOrGetter<string>) {
  return useQuery(computed(() => gridModelOptions(toValue(area))))
}
