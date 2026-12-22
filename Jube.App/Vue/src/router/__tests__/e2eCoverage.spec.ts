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

import { readdirSync, readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it, vi } from 'vitest'
import { QueryClient } from '@tanstack/vue-query'
import { createMemoryHistory } from 'vue-router'
import { createAppRouter } from '..'

const notVisitedByASpec: Record<string, string> = {
  '/app':
    'The layout shell: it renders nothing of its own and only redirects to /ask-jooby, which is the route the specs visit.',
}

const e2eDirectory = join(__dirname, '..', '..', '..', 'e2e')

const notRun = new Set(['processScenarios.spec.ts'])

function specText(): string {
  return readdirSync(e2eDirectory)
    .filter((file) => file.endsWith('.spec.ts') && !notRun.has(file))
    .map((file) => readFileSync(join(e2eDirectory, file), 'utf8'))
    .join('\n')
}

function escaped(text: string): string {
  return text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}

function visited(path: string, text: string): boolean {
  const segments = path.split('/').filter((segment) => segment !== '')

  const pattern = segments
    .map((segment) =>
      segment.startsWith(':') ? '(?:[^/\'"`?#\\s]+|\\$\\{[^}]+\\})' : escaped(segment),
    )
    .join('/')

  return new RegExp(`(?:^|[^A-Za-z0-9_/-])/${pattern}(?![A-Za-z0-9_-])`, 'm').test(text)
}

describe('Playwright coverage of the router', () => {
  const router = createAppRouter(createMemoryHistory(), new QueryClient(), vi.fn())
  const routes = router.getRoutes().filter((route) => route.path !== '/:pathMatch(.*)*')
  const text = specText()

  it('finds the routes and the specs it is guarding', () => {
    expect(routes.length).toBeGreaterThan(40)
    expect(text.length).toBeGreaterThan(100_000)
  })

  it('has a spec that visits every route', () => {
    const unvisited = routes
      .map((route) => route.path.replace(/\(\\\\d\+\)/g, ''))
      .filter((path) => !visited(path, text) && !(path in notVisitedByASpec))

    expect(
      unvisited,
      `Add a Playwright spec that visits these routes (or allow-list them with a reason): ${unvisited.join(', ')}`,
    ).toEqual([])
  })

  it('has a spec that visits an address no route serves, for the not-found page', () => {
    expect(
      /page\.goto\(['"`]\/no-such-/.test(text),
      'No spec does page.goto("/no-such-...") to reach the not-found page',
    ).toBe(true)
  })

  it('keeps every allow-listed route real, so the list cannot go stale', () => {
    const paths = new Set(routes.map((route) => route.path))

    for (const path of Object.keys(notVisitedByASpec)) expect(paths.has(path), path).toBe(true)
  })
})
