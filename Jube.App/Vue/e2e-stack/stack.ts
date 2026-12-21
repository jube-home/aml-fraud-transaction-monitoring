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
import type { Browser, BrowserContext, Page } from '@playwright/test'
import { expect, test as base } from '@playwright/test'

export const password = process.env.JUBE_STACK_PASSWORD ?? ''
export const stamp = `${Date.now()}`.slice(-7)
export const demoModelGuid = '90c425fd-101a-420b-91d1-cb7a24a969cc'

export async function signIn(page: Page, user: string, secret = password): Promise<void> {
  await page.context().clearCookies()
  await page.goto('/')
  await page.evaluate('window.localStorage.clear(); window.sessionStorage.clear()')
  await page.goto('/')
  await page.getByLabel('User name').fill(user)
  await page.getByLabel('Password', { exact: true }).fill(secret)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByTestId('account-button')).toBeVisible({ timeout: 30_000 })
}

export async function as(browser: Browser, user: string): Promise<Page> {
  const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } })
  await watchPolicy(context)
  const page = await context.newPage()
  await signIn(page, user)

  return page
}

export async function settled(page: Page): Promise<void> {
  await page.waitForLoadState('networkidle')
}

interface Problems {
  server: string[]
  scripts: string[]
  policy: string[]
}

interface PolicyViolation {
  disposition: string
  directive: string
  blocked: string
  source: string
  line: number
  column: number
  sample: string
  page: string
}

const policyViolations: PolicyViolation[] = []

export function describeViolation(violation: PolicyViolation): string {
  const where = violation.source
    ? `${violation.source}:${violation.line}:${violation.column}`
    : violation.page

  return `${violation.disposition} ${violation.directive} blocked ${violation.blocked || '(none)'} at ${where} sample ${JSON.stringify(violation.sample)}`
}

export async function watchPolicy(context: BrowserContext): Promise<void> {
  await context.exposeBinding(
    '__jubeStackPolicyViolation',
    (_source, violation: PolicyViolation) => {
      policyViolations.push(violation)
    },
  )
  await context.addInitScript(() => {
    document.addEventListener('securitypolicyviolation', (event) => {
      const report = (window as unknown as Record<string, (violation: unknown) => void>)[
        '__jubeStackPolicyViolation'
      ]

      report?.({
        disposition: event.disposition,
        directive: event.effectiveDirective,
        blocked: event.blockedURI,
        source: event.sourceFile,
        line: event.lineNumber,
        column: event.columnNumber,
        sample: event.sample,
        page: event.documentURI,
      })
    })
  })
}

export function takePolicyViolations(): PolicyViolation[] {
  return policyViolations.splice(0, policyViolations.length)
}

export const test = base.extend<{ problems: Problems }>({
  problems: [
    async ({ page, context }, use) => {
      const problems: Problems = { server: [], scripts: [], policy: [] }
      takePolicyViolations()
      await watchPolicy(context)
      page.on('pageerror', (error) => problems.scripts.push(error.message))
      page.on('response', (response) => {
        if (response.status() >= 500) problems.server.push(`${response.status()} ${response.url()}`)
      })
      await use(problems)
      problems.policy.push(...takePolicyViolations().map(describeViolation))
      expect(problems.scripts, 'page errors').toEqual([])
      expect(problems.server, 'server errors').toEqual([])
      expect(problems.policy, 'content security policy violations').toEqual([])
    },
    { auto: true },
  ],
})

export { expect }

export async function makeCase(page: Page, first = 1): Promise<string> {
  await openCreateCase(page)
  const panel = page.getByTestId('case-create')

  for (let account = first; account <= 99; account++) {
    await panel.getByTestId('case-create-value').fill(`ACC-S${String(account).padStart(4, '0')}`)
    const answered = page.waitForResponse('**/api/Case/CreateFromCaseKeyValue')
    await panel.getByTestId('case-create-submit').click()
    if ((await answered).ok()) {
      await expect(page).toHaveURL(/\/cases\/\d+/)

      return page.url()
    }

    await openCreateCase(page)
  }

  throw new Error('no archived account without an open case was left to make a case on')
}

export async function openCreateCase(page: Page): Promise<void> {
  await page.goto('/cases')
  await expect(page).toHaveURL(/\/cases\?wf=/)
  await settled(page)
  const key = page.getByTestId('case-create').getByTestId('case-create-key')
  await expect(async () => {
    if (!(await key.isVisible())) await page.getByTestId('cases-create').click({ timeout: 4000 })
    await expect(key).toBeVisible({ timeout: 3000 })
  }).toPass({ timeout: 40_000 })
  await key.selectOption('AccountId')
}
