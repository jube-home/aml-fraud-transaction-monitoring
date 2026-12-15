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

import { describe, expect, it, vi } from 'vitest'

import { installWorker, type FetchWorkerEvent, type WorkerEvent, type WorkerScope } from '../worker'

const origin = 'https://jube.test'
const shellHtml = '<head><meta name="jube-build-id" content="2"/></head>'

class FakeCache {
  readonly entries = new Map<string, Response>()

  private key(request: RequestInfo | URL): string {
    const value = request instanceof Request ? request.url : String(request)
    return new URL(value, origin).pathname
  }

  async put(request: RequestInfo | URL, response: Response): Promise<void> {
    this.entries.set(this.key(request), response)
  }

  async match(request: RequestInfo | URL): Promise<Response | undefined> {
    return this.entries.get(this.key(request))?.clone()
  }
}

class FakeStorage {
  readonly stores = new Map<string, FakeCache>()

  async open(name: string): Promise<FakeCache> {
    if (!this.stores.has(name)) this.stores.set(name, new FakeCache())
    return this.stores.get(name)!
  }

  async keys(): Promise<string[]> {
    return [...this.stores.keys()]
  }

  async delete(name: string): Promise<boolean> {
    return this.stores.delete(name)
  }

  async match(request: RequestInfo | URL): Promise<Response | undefined> {
    for (const store of this.stores.values()) {
      const hit = await store.match(request)
      if (hit) return hit
    }
    return undefined
  }
}

function harness(served: Record<string, string>, buildIdOnServer = '2') {
  const storage = new FakeStorage()
  const listeners: Record<string, (event: never) => void> = {}
  const network: string[] = []

  const fetcher = vi.fn(async (input: RequestInfo | URL) => {
    const path = new URL(input instanceof Request ? input.url : String(input), origin).pathname
    network.push(path)
    if (path === '/build-id.txt') return new Response(buildIdOnServer)
    const body = served[path]
    return body === undefined ? new Response('missing', { status: 404 }) : new Response(body)
  })

  const scope = {
    location: { origin },
    caches: storage,
    fetch: fetcher,
    skipWaiting: vi.fn().mockResolvedValue(undefined),
    clients: { claim: vi.fn().mockResolvedValue(undefined) },
    registration: { update: vi.fn().mockResolvedValue(undefined) },
    addEventListener: (type: string, listener: (event: never) => void) => {
      listeners[type] = listener
    },
  } as unknown as WorkerScope

  installWorker(scope, { buildId: '2', precache: ['/assets/index-a.js', '/vendor/v.js'] })

  async function lifecycle(type: 'install' | 'activate'): Promise<void> {
    const pending: Promise<unknown>[] = []
    const event: WorkerEvent = { waitUntil: (promise) => void pending.push(promise) }
    listeners[type]?.(event as never)
    await Promise.all(pending)
  }

  async function request(path: string, init?: RequestInit, mode = 'no-cors') {
    const req = new Request(origin + path, init)
    Object.defineProperty(req, 'mode', { value: mode })
    let response: Promise<Response> | undefined
    const pending: Promise<unknown>[] = []
    const event: FetchWorkerEvent = {
      request: req,
      respondWith: (value) => void (response = value),
      waitUntil: (promise) => void pending.push(promise),
    }
    listeners['fetch']?.(event as never)
    await Promise.all(pending)
    return { handled: response !== undefined, response: response ? await response : undefined }
  }

  return { storage, network, scope, fetcher, lifecycle, request }
}

const files = {
  '/': shellHtml,
  '/assets/index-a.js': 'bundle',
  '/vendor/v.js': 'vendor',
  '/assets/lazy-b.js': 'lazy',
}

describe('installWorker', () => {
  it('precaches the shell and every manifest file into the cache of its build and takes over at once', async () => {
    const h = harness(files)
    await h.lifecycle('install')
    const cache = h.storage.stores.get('jube-build-2')!
    expect([...cache.entries.keys()].sort()).toEqual(['/', '/assets/index-a.js', '/vendor/v.js'])
    expect(h.scope.skipWaiting).toHaveBeenCalled()
  })

  it('refuses to install when the server shell belongs to another build', async () => {
    const h = harness({ ...files, '/': '<head><meta name="jube-build-id" content="3"/></head>' })
    await expect(h.lifecycle('install')).rejects.toThrow('not build 2')
  })

  it('refuses to install when a manifest file cannot be fetched', async () => {
    const h = harness({ '/': shellHtml, '/assets/index-a.js': 'bundle' })
    await expect(h.lifecycle('install')).rejects.toThrow('/vendor/v.js')
  })

  it('deletes older build caches and keeps its own and unrelated ones on activate', async () => {
    const h = harness(files)
    await h.storage.open('jube-build-1')
    await h.storage.open('someone-else')
    await h.lifecycle('install')
    await h.lifecycle('activate')
    expect((await h.storage.keys()).sort()).toEqual(['jube-build-2', 'someone-else'])
    expect(h.scope.clients.claim).toHaveBeenCalled()
  })
})

describe('fetch handling', () => {
  it('serves a navigation from the cached shell without touching the network for it', async () => {
    const h = harness(files)
    await h.lifecycle('install')
    h.network.length = 0
    const { response } = await h.request('/cases/7', undefined, 'navigate')
    expect(await response!.text()).toBe(shellHtml)
    expect(h.network.filter((path) => path !== '/build-id.txt')).toEqual([])
  })

  it('checks the build id in the background and asks for a worker update when the server moved on', async () => {
    const h = harness(files, '3')
    await h.lifecycle('install')
    await h.request('/', undefined, 'navigate')
    expect(h.scope.registration.update).toHaveBeenCalledTimes(1)
  })

  it('does not ask for an update while the server is still on this build', async () => {
    const h = harness(files, '2')
    await h.lifecycle('install')
    await h.request('/', undefined, 'navigate')
    expect(h.scope.registration.update).not.toHaveBeenCalled()
  })

  it('still serves the shell when the build id check fails', async () => {
    const h = harness(files)
    await h.lifecycle('install')
    h.fetcher.mockRejectedValueOnce(new Error('offline'))
    const { response } = await h.request('/', undefined, 'navigate')
    expect(await response!.text()).toBe(shellHtml)
  })

  it('serves a precached asset from the cache with no network request', async () => {
    const h = harness(files)
    await h.lifecycle('install')
    h.network.length = 0
    const { response } = await h.request('/assets/index-a.js')
    expect(await response!.text()).toBe('bundle')
    expect(h.network).toEqual([])
  })

  it('fetches a lazy asset once, stores it and then serves it from the cache', async () => {
    const h = harness(files)
    await h.lifecycle('install')
    h.network.length = 0
    await h.request('/assets/lazy-b.js')
    await h.request('/assets/lazy-b.js')
    expect(h.network).toEqual(['/assets/lazy-b.js'])
  })

  it('does not store a failed lazy asset', async () => {
    const h = harness(files)
    await h.lifecycle('install')
    const first = await h.request('/assets/gone.js')
    expect(first.response!.status).toBe(404)
    h.network.length = 0
    await h.request('/assets/gone.js')
    expect(h.network).toEqual(['/assets/gone.js'])
  })

  it('leaves api calls and non GET requests to the network untouched', async () => {
    const h = harness(files)
    await h.lifecycle('install')
    expect((await h.request('/api/v1/cases')).handled).toBe(false)
    expect((await h.request('/assets/index-a.js', { method: 'POST', body: 'x' })).handled).toBe(
      false,
    )
    expect((await h.request('/sw.js')).handled).toBe(false)
  })

  it('never stores anything under the api path', async () => {
    const h = harness({ ...files, '/api/v1/cases': 'secret' })
    await h.lifecycle('install')
    await h.request('/api/v1/cases')
    const cache = h.storage.stores.get('jube-build-2')!
    expect([...cache.entries.keys()].some((key) => key.startsWith('/api'))).toBe(false)
  })
})
