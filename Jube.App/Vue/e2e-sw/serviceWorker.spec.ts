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

import { expect, test, type Page } from '@playwright/test'

interface Hit {
  method: string
  path: string
}

async function state(page: Page): Promise<{ buildId: string; log: Hit[] }> {
  return (await page.request.get('/__state')).json()
}

async function reset(page: Page): Promise<void> {
  await page.request.get('/__reset')
}

async function cacheNames(page: Page): Promise<string[]> {
  return page.evaluate(() => caches.keys())
}

async function settled(page: Page): Promise<void> {
  await page.waitForFunction(() => document.getElementById('boot-status') === null)
}

function reportable(log: Hit[]): Hit[] {
  return log.filter((hit) => !hit.path.startsWith('/__'))
}

function assetHits(log: Hit[]): Hit[] {
  return reportable(log).filter((hit) => /^\/(assets|vendor|css)\//.test(hit.path))
}

test('the worker precaches a build and serves every later load from Cache Storage', async ({
  page,
}) => {
  await reset(page)
  await page.goto('/')
  await settled(page)

  await page.evaluate(() => navigator.serviceWorker.ready)
  const { buildId } = await state(page)
  await expect.poll(() => cacheNames(page)).toContain(`jube-build-${buildId}`)

  const cached = await page.evaluate(async (id) => {
    const cache = await caches.open(`jube-build-${id}`)
    return (await cache.keys()).map((request) => new URL(request.url).pathname)
  }, buildId)

  expect(cached).toContain('/')
  expect(cached.some((path) => /^\/assets\/index-.*\.js$/.test(path))).toBe(true)
  expect(cached.some((path) => /^\/assets\/index-.*\.css$/.test(path))).toBe(true)
  expect(cached).toContain('/vendor/query-builder/query-builder.standalone.min.js')

  await page.reload()
  await settled(page)
  expect(await page.evaluate(() => navigator.serviceWorker.controller !== null)).toBe(true)

  await reset(page)
  const started = Date.now()
  await page.reload({ waitUntil: 'load' })
  await settled(page)
  const elapsed = Date.now() - started

  const second = await state(page)
  const paths = reportable(second.log).map((hit) => hit.path)

  expect(assetHits(second.log)).toEqual([])
  expect(paths.filter((path) => !path.startsWith('/api/'))).toEqual(['/'])

  const resources = await page.evaluate(() =>
    performance
      .getEntriesByType('resource')
      .filter((entry) => /\/assets\//.test(entry.name))
      .map((entry) => ({
        name: entry.name,
        transfer: (entry as PerformanceResourceTiming).transferSize,
      })),
  )

  console.log(
    JSON.stringify({
      cachedFiles: cached.length,
      secondLoadMs: elapsed,
      secondLoadServerHits: paths,
      assetResourcesOnSecondLoad: resources.length,
      assetTransferBytesOnSecondLoad: resources.reduce((sum, entry) => sum + entry.transfer, 0),
    }),
  )
})

test('the shell loads with the network off', async ({ page, context }) => {
  await page.goto('/')
  await settled(page)
  await page.evaluate(() => navigator.serviceWorker.ready)
  await page.reload()
  await settled(page)

  await context.setOffline(true)
  await page.goto('/cases')
  await settled(page)

  expect(await page.title()).toBe('Jube')
  expect(
    await page.locator('#app').evaluate((element) => element.childElementCount),
  ).toBeGreaterThan(0)
  await context.setOffline(false)
})

test('a new build id replaces the cache and a later load takes nothing from the network', async ({
  page,
}) => {
  await page.request.get('/__swap?to=0')
  await page.goto('/')
  await settled(page)
  await page.evaluate(() => navigator.serviceWorker.ready)
  const before = (await state(page)).buildId
  await expect.poll(() => cacheNames(page)).toContain(`jube-build-${before}`)

  const after = await (await page.request.get('/__swap?to=1')).json()
  expect(after.buildId).not.toBe(before)

  await page.reload()
  await settled(page)

  await expect
    .poll(() => cacheNames(page), { timeout: 30000 })
    .toEqual([`jube-build-${after.buildId}`])

  await page.reload()
  await settled(page)
  expect(await page.locator('meta[name="jube-build-id"]').getAttribute('content')).toBe(
    after.buildId,
  )

  await reset(page)
  await page.reload()
  await settled(page)
  expect(assetHits((await state(page)).log)).toEqual([])
})

test('an api request is never stored in Cache Storage', async ({ page }) => {
  await page.goto('/')
  await settled(page)
  await page.evaluate(() => navigator.serviceWorker.ready)
  await page.reload()
  await settled(page)

  const stored = await page.evaluate(async () => {
    const paths: string[] = []
    for (const name of await caches.keys()) {
      for (const request of await (await caches.open(name)).keys())
        paths.push(new URL(request.url).pathname)
    }
    return paths
  })

  expect(stored.filter((path) => path.startsWith('/api'))).toEqual([])
})

async function storedPaths(page: Page): Promise<string[]> {
  return page.evaluate(async () => {
    const paths: string[] = []
    for (const name of await caches.keys()) {
      for (const request of await (await caches.open(name)).keys())
        paths.push(new URL(request.url).pathname)
    }
    return paths
  })
}

function apiHits(log: Hit[]): Hit[] {
  return reportable(log).filter((hit) => hit.path.startsWith('/api/'))
}

async function entriesOutside(page: Page, cacheName: string): Promise<string[]> {
  return page.evaluate(async (current) => {
    const entries: string[] = []
    for (const name of await caches.keys()) {
      if (name === current) continue
      for (const request of await (await caches.open(name)).keys())
        entries.push(`${name} ${new URL(request.url).pathname}`)
    }
    return entries
  }, cacheName)
}

async function installed(page: Page): Promise<void> {
  await page.goto('/')
  await settled(page)
  await page.evaluate(() => navigator.serviceWorker.ready)
  await page.reload()
  await settled(page)
}

test('W-1 every load reaches the server for its api calls and none is kept', async ({ page }) => {
  await page.request.get('/__swap?to=0')
  await installed(page)

  for (let load = 0; load < 2; load += 1) {
    await reset(page)
    await page.reload()
    await settled(page)

    await expect
      .poll(async () => apiHits((await state(page)).log).map((hit) => hit.path))
      .toContain('/api/Authentication/Methods')
  }

  expect((await storedPaths(page)).filter((path) => path.startsWith('/api'))).toEqual([])
})

test('W-2 after a new build the new bundle makes the next api call and nothing of the old build is kept', async ({
  page,
}) => {
  test.setTimeout(300_000)
  await page.request.get('/__swap?to=0')
  await installed(page)
  const before = (await state(page)).buildId
  const after = await (await page.request.get('/__swap?to=1')).json()

  await page.reload()
  await settled(page)
  await expect
    .poll(() => cacheNames(page), { timeout: 120000 })
    .toContain(`jube-build-${after.buildId}`)
  await expect
    .poll(
      () =>
        page.evaluate(async () => {
          const registration = await navigator.serviceWorker.getRegistration()

          const names = (await caches.keys()).join()

          return registration?.installing || registration?.waiting
            ? `installing=${registration.installing?.state} waiting=${registration.waiting?.state} active=${registration.active?.state} caches=${names}`
            : 'settled'
        }),
      { timeout: 120000 },
    )
    .toBe('settled')
  await expect
    .poll(() => entriesOutside(page, `jube-build-${after.buildId}`), { timeout: 120000 })
    .toEqual([])

  await reset(page)
  await page.reload()
  await settled(page)

  expect(await page.locator('meta[name="jube-build-id"]').getAttribute('content')).toBe(
    after.buildId,
  )
  await expect.poll(async () => apiHits((await state(page)).log).length).toBeGreaterThan(0)
  expect(await entriesOutside(page, `jube-build-${after.buildId}`)).toEqual([])
  expect(after.buildId).not.toBe(before)
})

test('W-3 with the network off the shell opens on sign-in with no api data', async ({
  page,
  context,
}) => {
  await page.request.get('/__swap?to=0')
  await installed(page)
  const failed: string[] = []
  const answered: string[] = []

  page.on('requestfailed', (request) => failed.push(new URL(request.url()).pathname))
  page.on('response', (response) => {
    const path = new URL(response.url()).pathname

    if (path.startsWith('/api/')) answered.push(path)
  })

  await context.setOffline(true)
  await page.reload()
  await settled(page)

  await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible()
  expect(answered).toEqual([])
  expect(failed.filter((path) => path.startsWith('/api/')).length).toBeGreaterThan(0)
  expect((await storedPaths(page)).filter((path) => path.startsWith('/api'))).toEqual([])
  await context.setOffline(false)
})
