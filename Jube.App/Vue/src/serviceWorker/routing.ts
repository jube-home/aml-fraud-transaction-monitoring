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

export type Route = 'bypass' | 'shell' | 'cache-first'

export interface RouteInput {
  method: string
  url: string
  mode: string
  origin: string
  hasRange: boolean
  precached: ReadonlySet<string>
}

const bypassPrefixes = ['/api/', '/swagger', '/hubs/']
const bypassExact = [
  '/sw.js',
  '/build-id.txt',
  '/api',
  '/signin-oidc',
  '/signout-callback-oidc',
  '/signout-oidc',
]

export function decideRoute(input: RouteInput): Route {
  if (input.method.toUpperCase() !== 'GET' || input.hasRange) return 'bypass'

  const url = new URL(input.url, input.origin)
  if (url.origin !== input.origin) return 'bypass'

  const path = url.pathname
  if (bypassExact.includes(path) || bypassPrefixes.some((prefix) => path.startsWith(prefix))) {
    return 'bypass'
  }

  if (input.mode === 'navigate') return 'shell'
  if (path.startsWith('/assets/') || input.precached.has(path)) return 'cache-first'

  return 'bypass'
}
