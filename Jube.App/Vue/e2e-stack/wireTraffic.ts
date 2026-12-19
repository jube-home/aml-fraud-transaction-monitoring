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

import type { Page, Response } from '@playwright/test'
import { watchQuiet } from '../e2e/wireStub'
import { expect, stamp } from './stack'

export interface Exchange {
  path: string
  method: string
  status: number
  request: Record<string, string>
  response: Record<string, string>
  raw: Response
}

export function traffic(page: Page) {
  const seen: Exchange[] = []
  const pending: Promise<void>[] = []

  page.on('response', (raw) => {
    const url = new URL(raw.url())

    if (!url.pathname.startsWith('/api/')) return

    pending.push(
      raw
        .request()
        .allHeaders()
        .then((request) => {
          seen.push({
            path: url.pathname,
            method: raw.request().method(),
            status: raw.status(),
            request,
            response: raw.headers(),
            raw,
          })
        })
        .catch(() => undefined),
    )
  })

  async function all(): Promise<Exchange[]> {
    await Promise.all(pending)

    return seen
  }

  return {
    all,
    quiet: watchQuiet(page),
    to: async (path: string) => (await all()).filter((exchange) => exchange.path === path),
    typeModels: async () =>
      (await all()).filter((exchange) =>
        /^\/api\/(WireSchema|FormModel|GridModel(\/.*)?)$/.test(exchange.path),
      ),
    clear: async () => {
      await all()
      seen.length = 0
    },
  }
}

export function problemsOf(page: Page): string[] {
  const problems: string[] = []

  page.on('console', (message) => {
    if (message.type() === 'error' && !message.text().startsWith('Failed to load resource'))
      problems.push(message.text())
  })
  page.on('requestfailed', (request) => {
    const failure = request.failure()?.errorText ?? ''

    if (!failure.includes('ERR_ABORTED')) problems.push(`${failure} ${request.url()}`)
  })

  return problems
}

export async function go(page: Page, path: string, quiet: () => Promise<void>): Promise<void> {
  await page.evaluate((target) => {
    window.history.pushState({}, '', target)
    window.dispatchEvent(new PopStateEvent('popstate'))
  }, path)
  await quiet()
}

export async function schemaHash(page: Page): Promise<string> {
  const response = await page.request.get('/api/WireSchema', {
    headers: { Accept: 'application/json' },
  })

  return ((await response.json()) as { hash: string }).hash
}

export async function packedAreas(page: Page): Promise<string[]> {
  const response = await page.request.get('/api/GridModel/All', {
    headers: { Accept: 'application/json' },
  })

  return ((await response.json()) as { area: string }[]).map((model) => model.area)
}

export function roleName(label: string): string {
  return `Wire ${label} ${stamp}`
}

export async function openNewRole(page: Page, name: string): Promise<void> {
  await page.goto('/administration/security?path=roles')
  await page.getByTestId('crud-new').click()
  await page.getByTestId('field-name').fill(name)
}

export async function saveRole(page: Page): Promise<void> {
  await page.getByTestId('crud-save').click()
  await expect(page.getByTestId('beat-record')).toBeVisible()
}

export async function rolesNamed(page: Page, name: string): Promise<number> {
  const response = await page.request.get('/api/RoleRegistry', {
    headers: { Accept: 'application/json' },
  })
  const roles = (await response.json()) as { name: string }[]

  return roles.filter((role) => role.name === name).length
}

export async function refuseFirstSave(page: Page): Promise<() => number> {
  let rewritten = 0

  await page.route('**/api/RoleRegistry', async (route) => {
    if (route.request().method() !== 'POST' || rewritten > 0) return route.fallback()

    rewritten += 1

    await route.continue({
      headers: { ...(await route.request().allHeaders()), 'x-wire-schema': 'stale' },
    })
  })

  return () => rewritten
}
