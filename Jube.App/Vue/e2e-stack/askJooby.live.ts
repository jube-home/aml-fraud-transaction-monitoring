import { askJoobyExamples } from './askJoobyExamples'
import { expect, password, signIn, test } from './stack'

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
      await expect(chat).toContainText(
        new RegExp(`${example.evidence.source}|${refused.source}`, 'i'),
        {
          timeout: 360_000,
        },
      )
      await expect(chat).not.toContainText(refused)
      await expect(chat).toContainText(example.evidence)
    })
  }
})
