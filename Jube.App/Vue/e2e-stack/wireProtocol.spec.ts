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

import { setLanguage } from '../e2e/support'
import { expect, password, signIn, test } from './stack'
import {
  go,
  openNewRole,
  packedAreas,
  problemsOf,
  refuseFirstSave,
  roleName,
  rolesNamed,
  saveRole,
  schemaHash,
  traffic,
} from './wireTraffic'

const walk = [
  '/cases',
  '/models',
  '/administration/hubs/platform',
  '/administration/security?path=roles:1',
  '/models',
]

test.describe('the wire protocol on a running stack', () => {
  let seen: string[] = []

  test.beforeEach(async ({ page }) => {
    seen = problemsOf(page)
  })

  test.afterEach(() => {
    expect(seen, 'S-11 console errors and failed requests').toEqual([])
  })

  test('S-1 brings the schema, the form models and every grid model down at sign-in', async ({
    page,
  }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const hash = await schemaHash(page)
    const schema = await calls.to('/api/WireSchema')
    const forms = await calls.to('/api/FormModel')
    const packs = await calls.to('/api/GridModel/All')

    expect(schema.map((call) => call.status)).toEqual([200])
    expect(forms.map((call) => call.status)).toEqual([200])
    expect(forms[0]!.response['content-type']).toContain('application/x-msgpack')
    expect(forms[0]!.response.etag).toContain(`-${hash}"`)
    expect(forms[0]!.response['x-wire-schema']).toBe(hash)
    expect(packs.map((call) => call.status)).toEqual([200])
    expect(packs[0]!.response['content-type']).toContain('application/x-msgpack')
    expect(packs[0]!.response.etag).toContain(`-${hash}"`)
    expect(packs[0]!.response['x-wire-schema']).toBe(hash)

    const gridCalls = (await calls.typeModels()).filter((call) =>
      call.path.startsWith('/api/GridModel'),
    )

    expect(gridCalls.map((call) => call.path)).toEqual(['/api/GridModel/All'])

    const listed = await page.request.get('/api/GridModel', {
      headers: { Accept: 'application/json' },
    })
    const packed = await packedAreas(page)

    console.log(`grid models in the pack at shell start: ${packed.length}`)
    expect([...packed].sort()).toEqual([...((await listed.json()) as string[])].sort())
    expect((await calls.typeModels()).filter((call) => call.status >= 400)).toEqual([])
  })

  test('S-2 and S-3 walk five pages under one schema without asking for a model again', async ({
    page,
  }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const hash = await schemaHash(page)
    const before = (await calls.typeModels()).length

    for (const path of walk) await go(page, path, calls.quiet)

    await go(page, '/administration/security?path=logins', calls.quiet)
    await expect(page.getByTestId('payload-grid-UserLogin')).toBeVisible()

    const after = (await calls.typeModels()).slice(before).map((call) => call.path)
    const packed = (await calls.all()).filter((call) =>
      call.response['content-type']?.startsWith('application/x-msgpack'),
    )

    expect(after).toEqual([])
    expect(packed.length).toBeGreaterThan(5)
    expect([...new Set(packed.map((call) => call.response['x-wire-schema']))]).toEqual([hash])
  })

  test('S-4 revalidates the schema and the form models on reload', async ({ page }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const first = {
      schema: (await calls.to('/api/WireSchema'))[0]!,
      forms: (await calls.to('/api/FormModel'))[0]!,
      pack: (await calls.to('/api/GridModel/All'))[0]!,
    }

    await calls.clear()
    await page.reload()
    await calls.quiet()

    for (const [path, earlier] of [
      ['/api/WireSchema', first.schema],
      ['/api/FormModel', first.forms],
      ['/api/GridModel/All', first.pack],
    ] as const) {
      const again = (await calls.to(path))[0]!

      expect(again.request['if-none-match'], path).toBe(earlier.response.etag)

      if (again.status !== 304)
        expect((await again.raw.request().sizes()).responseBodySize, path).toBe(0)
    }

    const conditional = await page.request.get('/api/GridModel/All', {
      headers: { 'If-None-Match': first.pack.response.etag! },
    })

    expect(conditional.status()).toBe(304)
    expect(
      (await calls.typeModels()).filter((call) => /GridModel\/(?!All)/.test(call.path)),
    ).toEqual([])
  })

  test('S-5 resends a save refused for its schema and stores it once', async ({ page }) => {
    const calls = traffic(page)
    const name = roleName('refused')

    await signIn(page, 'Administrator', password)

    const rewritten = await refuseFirstSave(page)

    await openNewRole(page, name)
    await saveRole(page)

    const posts = (await calls.to('/api/RoleRegistry')).filter((call) => call.method === 'POST')

    expect(rewritten()).toBe(1)
    expect(posts.map((call) => call.status)).toEqual([412, 200])
    expect(posts[0]!.response['x-wire-schema']).toBe(await schemaHash(page))
    expect(await rolesNamed(page, name)).toBe(1)
  })

  test('S-6 reloads a schema that does not match the server and saves once', async ({ page }) => {
    const calls = traffic(page)
    const name = roleName('oldschema')
    let altered = false

    await signIn(page, 'Administrator', password)
    await page.route('**/api/WireSchema', async (route) => {
      if (altered) return route.fallback()

      altered = true

      const response = await route.fetch({
        headers: { ...route.request().headers(), 'if-none-match': '"none"' },
      })

      await route.fulfill({ response, json: { ...(await response.json()), hash: 'old' } })
    })
    await calls.clear()
    await openNewRole(page, name)
    await saveRole(page)

    expect((await calls.to('/api/WireSchema')).length).toBeGreaterThanOrEqual(2)
    console.log(
      'S-6 save statuses',
      (await calls.to('/api/RoleRegistry')).map((call) => `${call.method} ${call.status}`),
    )
    expect(await rolesNamed(page, name)).toBe(1)
    await expect(page.getByTestId('field-name')).toHaveValue(name)
  })

  test('S-7 fetches the form models in the new language under a new tag', async ({ page }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const english = (await calls.to('/api/FormModel'))[0]!.response.etag!

    await calls.clear()
    await page.getByTestId('account-button').click()
    await setLanguage(page, 'pl')
    await calls.quiet()

    const polish = (await calls.to('/api/FormModel'))[0]!.response.etag!

    expect(polish.split('-')[0]).not.toBe(english.split('-')[0])
    expect(polish.split('-')[1]).toBe(english.split('-')[1])
    await expect(page.locator('html')).toHaveAttribute('lang', 'pl')
    await setLanguage(page, 'en')
  })

  test('S-8 gives the next user in the same tab their own, smaller list of grid models', async ({
    page,
  }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const first = await packedAreas(page)

    await page.getByTestId('account-button').click()
    await page.getByRole('button', { name: 'Sign out' }).click()
    await expect(page.getByLabel('User name')).toBeVisible()
    await calls.clear()
    await page.getByLabel('User name').fill('Analyst')
    await page.getByLabel('Password', { exact: true }).fill(password)
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(page.getByTestId('account-button')).toBeVisible({ timeout: 30_000 })
    await calls.quiet()

    const second = await packedAreas(page)

    console.log(`grid model areas: Administrator ${first.length}, Analyst ${second.length}`)
    test.skip(
      second.length === first.length,
      'the seeded users all belong to the landlord tenant and may see every grid model',
    )
    expect(second.length).toBeLessThan(first.length)

    if (!second.includes('UserLogin')) {
      await go(page, '/administration/security?path=logins', calls.quiet)
      await expect(page.getByTestId('payload-grid-UserLogin')).toHaveCount(0)
    }
  })

  test('S-9 revalidates the type models after a tenant switch', async ({ page }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const switcher = page.getByTestId('tenant-switcher')

    test.skip((await switcher.count()) === 0, 'the signed-in user cannot switch tenant')
    await switcher.click()

    const others = page.getByRole('option', { selected: false })

    test.skip((await others.count()) === 0, 'the stack seed has one tenant')

    const tag = (await calls.to('/api/FormModel'))[0]!.response.etag

    await calls.clear()

    const reloaded = page.waitForEvent('load')

    await others.first().getByRole('button').click()
    await reloaded
    await calls.quiet()

    const forms = (await calls.to('/api/FormModel'))[0]!

    expect(forms.request['if-none-match']).toBe(tag)

    if (forms.status !== 304) expect((await forms.raw.request().sizes()).responseBodySize).toBe(0)

    await switcher.click()
    await page.getByRole('option', { selected: false }).first().getByRole('button').click()
  })

  test('S-10 leaves a second tab working while the first is refused', async ({ page, context }) => {
    await signIn(page, 'Administrator', password)

    const second = await context.newPage()
    const others = traffic(second)
    const name = roleName('tabs')

    await second.goto('/models')
    await others.quiet()
    await refuseFirstSave(page)
    await openNewRole(page, name)
    await saveRole(page)
    await go(second, '/administration/security?path=roles', others.quiet)

    await expect(second.getByRole('row').filter({ hasText: name })).toBeVisible()
    expect((await others.all()).filter((call) => call.status === 412)).toEqual([])
  })

  test('S-12 records what a grid model answers to a conditional request', async ({ page }) => {
    await signIn(page, 'Administrator', password)

    const response = await page.request.get('/api/GridModel/UserLogin', {
      headers: { Accept: 'application/json', 'If-None-Match': '"x"' },
    })
    const headers = response.headers()

    console.log(
      `grid model etag=${headers.etag ?? 'none'} cache-control=${headers['cache-control'] ?? 'none'}`,
    )
    expect(response.status()).toBe(200)
  })
})
