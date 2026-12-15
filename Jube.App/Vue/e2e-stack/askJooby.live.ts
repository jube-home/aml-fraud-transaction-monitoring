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

import {askJoobyExamples} from './askJoobyExamples'
import {expect, password, signIn, test} from './stack'

test.describe('Ask Jooby switched on, against the inference backend', () => {
  for (const example of askJoobyExamples) {
    test(`an example chat about ${example.area} is answered from the platform itself`, async ({
                                                                                                page,
                                                                                              }) => {
      test.setTimeout(420_000)
      await signIn(page, 'Administrator', password)
      await page.goto('/ask-jooby')
      await expect(page.getByTestId('empty-welcome')).toContainText('What brings you in?')

      await page.getByTestId('composer-text').click()
      await page.keyboard.type(example.ask)
      await page.keyboard.press('Enter')

      const chat = page.locator('deep-chat')
      await expect(chat).toContainText(example.ask)
      const refused = /Something went wrong|That didn't reach Jooby/
      const finished = /Not what I asked/
      await expect(chat).toContainText(
        new RegExp(`${example.evidence.source}|${refused.source}|${finished.source}`, 'i'),
        {
          timeout: 360_000,
        },
      )
      await expect(chat).not.toContainText(refused)
      await expect(chat).toContainText(example.evidence)
      if (example.route) await expect(chat).toContainText(example.route)
    })
  }
})
