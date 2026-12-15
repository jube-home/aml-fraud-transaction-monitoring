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

import {expect, password, signIn, test} from './stack'

test.describe('the server answers the client shell for the routes of the client only', () => {
  test('a deep link opens the page it names', async ({page}) => {
    await signIn(page, 'Administrator', password)

    const response = await page.goto('/administration/hubs/platform')

    expect(response?.status()).toBe(200)
    await expect(page).toHaveURL(/\/administration\/hubs\/platform/)
    await expect(page.getByTestId('account-button')).toBeVisible()
  })

  test('a deep link with a parameter reaches the client, which signs an anonymous visitor in first', async ({
                                                                                                              page,
                                                                                                            }) => {
    const response = await page.goto('/cases/42')

    expect(response?.status()).toBe(200)
    await expect(page.getByLabel('User name')).toBeVisible()
  })

  test('an address that is not a client route is a plain 404, whatever the Referer', async ({
                                                                                              request,
                                                                                            }) => {
    for (const path of ['/anything', '/cases/not-a-number']) {
      const response = await request.get(path, {headers: {Referer: '/api/CaseWorkflow'}})

      expect(response.status(), path).toBe(404)
      expect(await response.text(), path).not.toContain('<html')
    }
  })

  test('an address the client does not know, reached inside the application, shows its not found page', async ({
                                                                                                                 page,
                                                                                                               }) => {
    await signIn(page, 'Administrator', password)
    await page.evaluate(() => {
      window.history.pushState({}, '', '/no-such-deep/path')
      window.dispatchEvent(new PopStateEvent('popstate'))
    })

    await expect(page).toHaveURL(/\/no-such-deep\/path$/)
    await expect(page.getByRole('heading', {name: 'Page not found'})).toBeVisible()
  })
})
