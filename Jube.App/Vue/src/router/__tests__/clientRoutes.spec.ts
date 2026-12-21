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

import { readFileSync } from 'node:fs'
import { describe, expect, it, vi } from 'vitest'
import { QueryClient } from '@tanstack/vue-query'
import { createMemoryHistory } from 'vue-router'
import { createAppRouter } from '..'
import { clientRouteManifestPath, invalidClientRoutes } from '../../../vite.config.clientRoutes.ts'

const catchAll = '/:pathMatch(.*)*'

function routerPaths(): string[] {
  const router = createAppRouter(createMemoryHistory(), new QueryClient(), vi.fn())

  return router
    .getRoutes()
    .map((route) => route.path)
    .filter((path) => path !== catchAll)
    .sort()
}

describe('the client route manifest the server answers the shell for', () => {
  it('is the route table of the router, written by this spec (run vitest -u after changing a route)', async () => {
    await expect(`${JSON.stringify(routerPaths(), null, 2)}\n`).toMatchFileSnapshot(
      clientRouteManifestPath,
    )
  })

  it('names every route once and only in the syntax the server matches', () => {
    const manifest = JSON.parse(readFileSync(clientRouteManifestPath, 'utf8')) as string[]

    expect(new Set(manifest).size).toBe(manifest.length)
    expect(invalidClientRoutes(manifest)).toEqual([])
    expect(manifest).toEqual(expect.arrayContaining(['/', '/cases/:caseId(\\d+)', '/ask-jooby']))
    expect(manifest).not.toContain(catchAll)
  })

  it('refuses a route that is not a literal or a single segment parameter', () => {
    expect(
      invalidClientRoutes([
        '/cases/:caseId(\\d+)',
        '/visualisation/:guid',
        catchAll,
        '/files/:path+',
        '/optional/:id?',
        'relative',
        '/a//b',
      ]),
    ).toEqual([catchAll, '/files/:path+', '/optional/:id?', 'relative', '/a//b'])
  })
})
