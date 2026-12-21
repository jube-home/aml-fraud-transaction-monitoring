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

import { watch, type Ref } from 'vue'
import { useQueryClient, type QueryClient, type QueryKey } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { dashboardApi } from './api'

const alwaysRevalidate = 1

export async function prefetchDashboards(
  client: QueryClient,
  wanted: () => boolean = () => true,
): Promise<void> {
  const bundleKey = queryKeys.visualisationBundle()
  const dashboards = await client.fetchQuery({
    queryKey: bundleKey,
    queryFn: dashboardApi.bundle,
    staleTime: 0,
  })

  if (!wanted() || client.getQueryData(bundleKey) === undefined) return

  function seed(queryKey: QueryKey, data: unknown): void {
    client.setQueryDefaults(queryKey, { gcTime: Infinity })

    if (client.getQueryData(queryKey) === undefined)
      client.setQueryData(queryKey, data, { updatedAt: alwaysRevalidate })
  }

  for (const { registry, parameters, tiles } of dashboards) {
    seed(queryKeys.visualisationRegistry(registry.guid), registry)
    seed(queryKeys.visualisationParameters(registry.id), parameters)
    seed(queryKeys.visualisationTiles(registry.id), tiles)
  }
}

export function useDashboardPrefetch(ready: Readonly<Ref<boolean>>): void {
  const client = useQueryClient()

  watch(
    ready,
    (isReady) => {
      if (isReady) void prefetchDashboards(client, () => ready.value).catch(() => undefined)
    },
    { immediate: true },
  )
}
