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

import { describe, expect, it } from 'vitest'

import { decideRoute, type RouteInput } from '../routing'

const origin = 'https://jube.test'

function input(overrides: Partial<RouteInput>): RouteInput {
  return {
    method: 'GET',
    url: origin + '/assets/index-abc12345.js',
    mode: 'no-cors',
    origin,
    hasRange: false,
    precached: new Set(['/vendor/query-builder/query-builder.standalone.min.js']),
    ...overrides,
  }
}

describe('decideRoute', () => {
  it('serves the shell for a navigation to any client route', () => {
    expect(decideRoute(input({ url: origin + '/cases/12', mode: 'navigate' }))).toBe('shell')
    expect(decideRoute(input({ url: origin + '/', mode: 'navigate' }))).toBe('shell')
  })

  it('serves anything under assets cache first so lazy files are stored on first use', () => {
    expect(decideRoute(input({}))).toBe('cache-first')
  })

  it('serves a precached vendor file cache first', () => {
    const url = origin + '/vendor/query-builder/query-builder.standalone.min.js'
    expect(decideRoute(input({ url }))).toBe('cache-first')
  })

  it.each(['POST', 'PUT', 'DELETE', 'PATCH'])('never touches a %s', (method) => {
    expect(decideRoute(input({ method }))).toBe('bypass')
  })

  it.each(['/api/v1/cases', '/api/', '/api', '/swagger/index.html', '/hubs/x'])(
    'bypasses %s so authenticated data is never cached',
    (path) => {
      expect(decideRoute(input({ url: origin + path }))).toBe('bypass')
      expect(decideRoute(input({ url: origin + path, mode: 'navigate' }))).toBe('bypass')
    },
  )

  it('bypasses the worker script and the build id probe so updates are always seen', () => {
    expect(decideRoute(input({ url: origin + '/sw.js' }))).toBe('bypass')
    expect(decideRoute(input({ url: origin + '/build-id.txt' }))).toBe('bypass')
  })

  it.each(['/signin-oidc', '/signout-callback-oidc', '/signout-oidc'])(
    'bypasses the identity provider return %s so the server completes it',
    (path) => {
      expect(decideRoute(input({ url: origin + path + '?code=c&state=s', mode: 'navigate' }))).toBe(
        'bypass',
      )
    },
  )

  it('bypasses other origins and range requests', () => {
    expect(decideRoute(input({ url: 'https://cdn.example/assets/a.js' }))).toBe('bypass')
    expect(decideRoute(input({ hasRange: true }))).toBe('bypass')
  })

  it('bypasses an unknown subresource that is neither an asset nor precached', () => {
    expect(decideRoute(input({ url: origin + '/icons/add-1.png' }))).toBe('bypass')
  })

  it('treats the method case insensitively', () => {
    expect(decideRoute(input({ method: 'get' }))).toBe('cache-first')
  })

  const typeModelPaths = [
    '/api/WireSchema',
    '/api/FormModel',
    '/api/GridModel',
    '/api/GridModel/Case',
  ]

  it.each(typeModelPaths)('V-W1 bypasses %s', (path) => {
    expect(decideRoute(input({ url: origin + path }))).toBe('bypass')
  })

  it.each(typeModelPaths)('V-W2 bypasses a navigation to %s', (path) => {
    expect(decideRoute(input({ url: origin + path, mode: 'navigate' }))).toBe('bypass')
  })
})
