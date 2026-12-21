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

import process from 'node:process'
import { expect, password, signIn, test } from './stack'
import {
  go,
  openNewRole,
  refuseFirstSave,
  roleName,
  rolesNamed,
  saveRole,
  traffic,
  type Exchange,
} from './wireTraffic'

const encrypted = 'application/x-jube-encrypted'
const clear = [
  '/api/WireSchema',
  '/api/AntiforgeryToken',
  '/api/Me',
  '/api/PlatformHold/Status',
  '/api/Authentication/Methods',
  '/api/Authentication/ByUserNamePassword',
  '/api/Authentication/Logout',
  '/api/Authentication/WirePasswordHash',
  '/api/ServiceChange/Stream',
]

function sealed(calls: Exchange[]): Exchange[] {
  return calls.filter((call) => call.request['x-wire-key'] !== undefined)
}

test.describe('the wire protocol with envelope encryption', () => {
  test.skip(
    process.env.JUBE_STACK_WIRE_ENCRYPTION !== 'true',
    'needs a stack started with WireEnvelopeEncryption=True',
  )

  test('S-E1 seals every signed-in call and every answer to it', async ({ page }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()
    await go(page, '/administration/security?path=roles', calls.quiet)

    const schema = await page.request.get('/api/WireSchema', {
      headers: { Accept: 'application/json' },
    })

    expect(((await schema.json()) as { encryption: boolean }).encryption).toBe(true)

    const all = await calls.all()
    const open = all.filter(
      (call) => call.request['x-wire-key'] === undefined && !clear.includes(call.path),
    )

    expect(open.map((call) => call.path)).toEqual([])
    expect(sealed(all).length).toBeGreaterThan(3)

    expect(all.filter((call) => /^\/api\/GridModel\/(?!All$)/.test(call.path))).toEqual([])

    const unsealed = sealed(all)
      .filter((call) => call.status !== 204)
      .filter(
        (call) =>
          call.request['x-wire-time'] === undefined ||
          (!call.response['content-type']?.includes(encrypted) &&
            !(call.status === 404 && call.response['content-type'] === undefined)) ||
          call.response['cache-control'] !== 'no-store' ||
          call.response.etag !== undefined,
      )

    expect(
      unsealed.map(
        (call) =>
          `${call.method} ${call.path} ${call.status} ${call.response['content-type'] ?? 'no type'}`,
      ),
    ).toEqual([])
  })

  test('S-E2 and S-E3 revalidate only the schema on reload', async ({ page }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const tag = (await calls.to('/api/WireSchema'))[0]!.response.etag

    await calls.clear()
    await page.reload()
    await calls.quiet()

    const forms = (await calls.to('/api/FormModel'))[0]!
    const schema = (await calls.to('/api/WireSchema'))[0]!

    expect(forms.request['if-none-match']).toBeUndefined()
    expect(forms.status).toBe(200)
    expect(forms.response['content-type']).toContain(encrypted)

    const pack = (await calls.to('/api/GridModel/All'))[0]!

    expect(pack.request['if-none-match']).toBeUndefined()
    expect(pack.status).toBe(200)
    expect(pack.response['content-type']).toContain(encrypted)
    expect(schema.response['content-type']).toContain('application/json')
    expect(schema.request['if-none-match']).toBe(tag)

    if (schema.status !== 304) expect((await schema.raw.request().sizes()).responseBodySize).toBe(0)
  })

  test('S-E4 renders pages and saves a record once', async ({ page }) => {
    const name = roleName('sealed')

    await signIn(page, 'Administrator', password)
    await openNewRole(page, name)
    await saveRole(page)

    await expect(page.getByTestId('field-name')).toHaveValue(name)
    expect(await rolesNamed(page, name)).toBe(1)
  })

  test('S-E5 reads the plain refusal and resends under a new key', async ({ page }) => {
    const calls = traffic(page)
    const name = roleName('sealedrefusal')

    await signIn(page, 'Administrator', password)
    await refuseFirstSave(page)
    await openNewRole(page, name)
    await saveRole(page)

    const posts = (await calls.to('/api/RoleRegistry')).filter((call) => call.method === 'POST')

    expect(posts.map((call) => call.status)).toEqual([412, 200])
    expect(posts[0]!.response['content-type'] ?? '').not.toContain(encrypted)
    expect(posts[0]!.response['x-wire-schema']).toBeDefined()
    expect(posts[1]!.request['x-wire-key']).not.toBe(posts[0]!.request['x-wire-key'])
    expect(await rolesNamed(page, name)).toBe(1)
  })

  test('S-E6 downloads a sample and uploads list values in clear', async ({ page }) => {
    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await page.goto('/models?path=EntityAnalysisModel:1,~sample')
    await expect(page.getByTestId('model-sample')).toBeVisible()

    const sample = page.waitForResponse((response) =>
      response.url().includes('/api/GetEntityAnalysisModelSample'),
    )

    await page.getByTestId('download-button').click()
    expect((await sample).status()).toBe(200)

    await page.goto('/models?path=EntityAnalysisModel:1')
    await page.getByTestId('hub-open-EntityAnalysisModelList').click()

    const rows = page.locator('.tabulator-row')

    await calls.quiet()
    test.skip((await rows.count()) === 0, 'the demonstration model has no list to upload to')
    await rows
      .first()
      .getByRole('button', { name: /^Values/ })
      .click()
    await page.getByTestId('file-upload-input').setInputFiles({
      name: 'values.csv',
      mimeType: 'text/csv',
      buffer: Buffer.from('ListValue\nwire-upload\n'),
    })

    const upload = page.waitForResponse(
      (response) =>
        response.request().method() === 'POST' &&
        response.request().headers()['content-type']?.startsWith('multipart/form-data') === true,
    )

    await page.getByTestId('file-upload-send').click()
    expect((await upload).ok()).toBe(true)

    const clearCalls = (await calls.all()).filter(
      (call) =>
        call.path.startsWith('/api/GetEntityAnalysisModelSample') ||
        call.request['content-type']?.startsWith('multipart/form-data'),
    )

    expect(clearCalls.length).toBeGreaterThanOrEqual(2)
    expect(sealed(clearCalls)).toEqual([])
  })

  test('S-E7 opens the change stream in clear', async ({ page }) => {
    const opened = page.waitForRequest('**/api/ServiceChange/Stream')

    await signIn(page, 'Administrator', password)

    const stream = await opened
    const response = await stream.response()

    expect(response?.status()).toBe(200)
    expect((await stream.allHeaders())['x-wire-key']).toBeUndefined()
  })

  test('S-E8 carries a compressed answer inside the envelope', async ({ page }) => {
    test.skip(
      process.env.JUBE_STACK_WIRE_LZ4 !== 'true',
      'needs a stack started with WireMessagePackCompression=Lz4',
    )

    const calls = traffic(page)

    await signIn(page, 'Administrator', password)
    await calls.quiet()

    const compressed = (await calls.all()).filter(
      (call) => call.response['x-wire-compression'] === 'lz4',
    )

    expect(compressed.map((call) => call.path)).toContain('/api/FormModel')
    expect(compressed.map((call) => call.path)).toContain('/api/GridModel/All')
    await go(page, '/models', calls.quiet)
    await expect(page.locator('.tabulator-row').first()).toBeVisible()
  })
})
