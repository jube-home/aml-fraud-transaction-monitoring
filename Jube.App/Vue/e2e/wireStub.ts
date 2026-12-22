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

import { encode } from '@msgpack/msgpack'
import { expect, type Page, type Request, type Route } from '@playwright/test'

export async function fulfilPacked(
  route: Route,
  shape: string,
  value: unknown,
  hash: string,
): Promise<void> {
  await route.fulfill({
    status: 200,
    body: Buffer.from(encode(value)),
    headers: {
      'Content-Type': 'application/x-msgpack',
      'X-Wire-Shape': shape,
      'X-Wire-Schema': hash,
    },
  })
}

export async function stubSchema(page: Page, schema: () => object | number): Promise<void> {
  await page.route('**/api/WireSchema**', (route) => {
    const answer = schema()

    return typeof answer === 'number'
      ? route.fulfill({ status: answer, json: {} })
      : route.fulfill({ json: answer })
  })
}

export function counter(page: Page) {
  const seen: { path: string; method: string; headers: Record<string, string> }[] = []

  page.on('request', (request) =>
    seen.push({
      path: new URL(request.url()).pathname,
      method: request.method(),
      headers: request.headers(),
    }),
  )

  return {
    seen,
    quiet: watchQuiet(page),
    count: (path: string) => seen.filter((request) => request.path === path).length,
    under: (prefix: string) => seen.filter((request) => request.path.startsWith(prefix)),
  }
}

export function watchQuiet(page: Page): () => Promise<void> {
  const inFlight = new Set<Request>()
  let last = Date.now()

  const finished = (request: Request) => {
    inFlight.delete(request)
    last = Date.now()
  }

  page.on('request', (request) => {
    if (request.isNavigationRequest()) inFlight.clear()

    if (request.url().endsWith('/api/ServiceChange/Stream')) return

    inFlight.add(request)
    last = Date.now()
  })
  page.on('requestfinished', finished)
  page.on('requestfailed', finished)

  return async () => {
    last = Date.now()

    await expect
      .poll(() => inFlight.size === 0 && Date.now() - last > 750, { timeout: 30_000 })
      .toBe(true)
  }
}
