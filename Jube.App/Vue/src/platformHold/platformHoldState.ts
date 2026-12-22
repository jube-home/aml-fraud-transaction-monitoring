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

import { ref } from 'vue'
import type { QueryClient } from '@tanstack/vue-query'
import type { RouteLocationRaw, Router } from 'vue-router'
import { ApiError } from '../api/useApi'
import { meQueryOptions } from '../auth/me'

export const platformHeld = ref(false)

export const holdRouteNames: readonly string[] = [
  'adminPlatformHold',
  'adminEnvironmentSettings',
  'adminHubPlatform',
  'maintenance',
  'login',
]

export const heldCardKeys: readonly string[] = ['platformHold', 'environmentSettings']

export function notePlatformHold(held: boolean): void {
  platformHeld.value = held
}

export function onHoldRoute(name: unknown): boolean {
  return typeof name === 'string' && holdRouteNames.includes(name)
}

export async function heldDestination(
  client: QueryClient,
  address: string,
): Promise<RouteLocationRaw> {
  try {
    const me = await client.fetchQuery(meQueryOptions)

    return me.landlord
      ? { name: 'adminPlatformHold' }
      : { name: 'maintenance', query: { redirect: address } }
  } catch (error) {
    if (error instanceof ApiError && error.kind === 'unauthorized')
      return { name: 'login', query: { redirect: address } }

    return { name: 'maintenance', query: { redirect: address } }
  }
}

export function createPlatformHoldHandler(router: Router, client: QueryClient): () => void {
  return () => {
    notePlatformHold(true)

    const current = router.currentRoute.value

    if (onHoldRoute(current.name)) return

    void heldDestination(client, current.fullPath).then((target) => router.push(target))
  }
}
