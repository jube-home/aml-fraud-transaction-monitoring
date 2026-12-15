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

import { buildCacheName, staleCacheNames } from './cacheNames'
import { isCacheable, shellMatchesBuild, shellPath } from './precacheManifest'
import { decideRoute } from './routing'

export interface WorkerEvent {
  waitUntil(promise: Promise<unknown>): void
}

export interface FetchWorkerEvent extends WorkerEvent {
  request: Request

  respondWith(response: Promise<Response>): void
}

export interface WorkerScope {
  location: { origin: string }
  caches: CacheStorage
  fetch: typeof fetch

  skipWaiting(): Promise<void>

  clients: { claim(): Promise<void> }
  registration: { update(): Promise<unknown> }

  addEventListener(type: 'install' | 'activate', listener: (event: WorkerEvent) => void): void

  addEventListener(type: 'fetch', listener: (event: FetchWorkerEvent) => void): void
}

export interface WorkerConfig {
  buildId: string
  precache: readonly string[]
}

export function installWorker(scope: WorkerScope, config: WorkerConfig): void {
  const cacheName = buildCacheName(config.buildId)
  const precached: ReadonlySet<string> = new Set(config.precache)

  async function precacheBuild(): Promise<void> {
    const cache = await scope.caches.open(cacheName)

    const shell = await scope.fetch(
      new Request(scope.location.origin + shellPath, { cache: 'reload' }),
    )
    const html = await shell.clone().text()

    if (!shell.ok || !shellMatchesBuild(html, config.buildId)) {
      throw new Error('The shell on the server is not build ' + config.buildId)
    }

    await cache.put(shellPath, shell)

    for (const path of config.precache) {
      const response = await scope.fetch(
        new Request(scope.location.origin + path, { cache: 'reload' }),
      )
      if (!isCacheable(response.status, response.headers.get('Vary'), response.type)) {
        throw new Error('Could not precache ' + path + ' as status ' + response.status)
      }
      await cache.put(path, response)
    }
  }

  async function removeStaleCaches(): Promise<void> {
    const names = await scope.caches.keys()
    await Promise.all(
      staleCacheNames(names, config.buildId).map((name) => scope.caches.delete(name)),
    )
    await scope.clients.claim()
  }

  async function checkServerBuild(): Promise<void> {
    try {
      const response = await scope.fetch('/build-id.txt', { cache: 'no-store' })
      if (!response.ok) return
      const serverBuild = (await response.text()).trim()
      if (serverBuild && serverBuild !== config.buildId) await scope.registration.update()
    } catch {
      return
    }
  }

  async function serveShell(event: FetchWorkerEvent): Promise<Response> {
    event.waitUntil(checkServerBuild())
    const cache = await scope.caches.open(cacheName)
    const cached = await cache.match(shellPath)
    return cached ?? scope.fetch(event.request)
  }

  async function serveCacheFirst(request: Request): Promise<Response> {
    const cache = await scope.caches.open(cacheName)
    const cached = (await cache.match(request)) ?? (await scope.caches.match(request))
    if (cached) return cached

    const response = await scope.fetch(request)
    if (isCacheable(response.status, response.headers.get('Vary'), response.type)) {
      await cache.put(request, response.clone())
    }
    return response
  }

  scope.addEventListener('install', (event) => {
    event.waitUntil(precacheBuild().then(() => scope.skipWaiting()))
  })

  scope.addEventListener('activate', (event) => {
    event.waitUntil(removeStaleCaches())
  })

  scope.addEventListener('fetch', (event) => {
    const request = event.request
    const route = decideRoute({
      method: request.method,
      url: request.url,
      mode: request.mode,
      origin: scope.location.origin,
      hasRange: request.headers.has('range'),
      precached,
    })

    if (route === 'shell') event.respondWith(serveShell(event))
    else if (route === 'cache-first') event.respondWith(serveCacheFirst(request))
  })
}
