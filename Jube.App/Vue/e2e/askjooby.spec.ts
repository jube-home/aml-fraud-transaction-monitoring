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

import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'
import { settleAnimations, setTheme, stubRuleBuilder } from './support'

const me = {
  userName: 'alex',
  landlord: false,
  permissions: [65],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

function frames(...items: object[]): string {
  return [
    ...items.map((item) => `event: item\ndata: ${JSON.stringify(item)}\n\n`),
    'event: complete\ndata: {}\n\n',
  ].join('')
}

interface Stubs {
  sent: unknown[]
  guidance: unknown[]
  started: number
}

async function stubJooby(
  page: Page,
  options: {
    reply?: object[] | ((call: number) => object[])
    greeting?: object[]
    me?: object
    delayMs?: number
  } = {},
): Promise<Stubs> {
  const stubs: Stubs = { sent: [], guidance: [], started: 0 }

  await stubRuleBuilder(page)
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...me, ...options.me } }))
  await page.route(/\/api\/AskJoobyConversation(\?.*)?$/, (route) => {
    if (route.request().method() === 'POST') {
      return route.fulfill({
        json: { id: 1, title: null, createdDate: new Date().toISOString(), updatedDate: null },
      })
    }

    return route.fulfill({
      json: {
        rows: [
          {
            id: 1,
            title: 'Velocity rules',
            createdDate: new Date().toISOString(),
            updatedDate: null,
          },
        ],
        hasMore: false,
        nextCursor: null,
      },
    })
  })
  await page.route('**/api/AskJoobyConversation/1/Messages', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/AskJoobyConversation/1/Summary', (route) =>
    route.fulfill({
      json: {
        id: 1,
        guid: '2f5d8d2e-2a3f-4a7c-9b1d-0c5a1c1f4e01',
        title: 'Velocity rules',
        createdUser: 'alex',
        runAsUser: 'alex',
        origin: 'User',
        createdDate: new Date().toISOString(),
        lastActivityDate: new Date().toISOString(),
        deleted: false,
        deletedDate: null,
        deletedUser: null,
        messages: 2,
        turns: 1,
        flagged: false,
        guardRejected: false,
        excerpt: null,
        caseId: null,
        processInstanceId: null,
        liveTurns: 0,
        healthLevel: null,
        healthEffort: null,
        health: [],
        inputTokens: 10,
        outputTokens: 5,
        cachedInputTokens: 0,
      },
    }),
  )
  await page.route('**/api/AskJoobyConversation/1/Start', (route) => {
    stubs.started += 1

    return route.fulfill({
      contentType: 'text/event-stream',
      body: frames(
        ...(options.greeting ?? [
          { kind: 'Text', text: 'Hello, I am Jooby.', messageId: 10 },
          { kind: 'Stats', inputTokens: 10, outputTokens: 5, durationMs: 1200 },
        ]),
      ),
    })
  })
  await page.route('**/api/AskJoobyConversation/1/SendMessage', async (route) => {
    stubs.sent.push(route.request().postDataJSON())

    if (options.delayMs) await new Promise((resolve) => setTimeout(resolve, options.delayMs))

    return route.fulfill({
      contentType: 'text/event-stream',
      body: frames(
        ...((typeof options.reply === 'function'
          ? options.reply(stubs.sent.length)
          : options.reply) ?? [
          { kind: 'Step', text: 'Searching the pasture', detail: 'query: velocity', iconId: 3 },
          { kind: 'Text', text: 'Three ' },
          { kind: 'Text', text: 'rules found.', messageId: 11 },
        ]),
      ),
    })
  })
  await page.route('**/api/AskJoobyConversation/1/Guidance', (route) => {
    stubs.guidance.push(route.request().postDataJSON())

    return route.fulfill({ status: 204 })
  })
  await page.route('**/api/AskJoobyConversation/1/Stop', (route) => route.fulfill({ status: 204 }))
  await page.route('**/api/AskJoobyConversation/1/Approvals', (route) =>
    route.fulfill({ json: [] }),
  )
  await page.route('**/api/AskJoobyConversation/1/Messages/*/Feedback', (route) =>
    route.fulfill({ json: 'Noted, thank you.' }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AskJoobyConversation/StartupStats', (route) =>
    route.fulfill({ json: { bites: 12, trails: 3, saltlicks: 4, joobriks: 5, yokes: 6 } }),
  )
  await page.route('**/api/AntiforgeryToken', (route) =>
    route.fulfill({ json: { token: 'a'.repeat(40) } }),
  )

  return stubs
}

async function type(page: Page, text: string): Promise<void> {
  await page.getByTestId('composer-text').click()
  await page.keyboard.type(text)
  await page.keyboard.press('Enter')
}

test.describe('Ask Jooby page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('starts a conversation with the static welcome and no model call, then streams a reply', async ({
    page,
  }) => {
    const stubs = await stubJooby(page)
    await page.goto('/ask-jooby')

    await expect(page.getByTestId('empty-welcome')).toContainText(
      '12 Bites, 3 Trails, 4 Saltlicks, 5 Joobriks on call, 6 Yokes ready, and counting. What brings you in?',
    )
    expect(stubs.started).toBe(0)

    await type(page, 'show velocity rules')
    await expect(page.locator('deep-chat')).toContainText('show velocity rules')
    await expect(page.locator('deep-chat')).toContainText('Three rules found.')
    await expect(page.locator('deep-chat')).toContainText('Searching the pasture')
    await expect(page.getByTestId('empty-welcome')).toHaveCount(0)

    expect(stubs.sent[0]).toMatchObject({ text: 'show velocity rules', attachmentFileIds: [] })
    expect(stubs.started).toBe(0)
  })

  test('holds a write back for approval, posts the decision and then asks Jooby to go ahead', async ({
    page,
  }) => {
    const stubs = await stubJooby(page, {
      reply: (call: number) =>
        call === 1
          ? [
              { kind: 'Text', text: 'I need your approval.', messageId: 11 },
              {
                kind: 'Approval',
                approvalId: 'abc123',
                text: 'Jooby wants to make a change using ListUpdate.',
                agentLabel: 'ListUpdate',
                detail: '{"name":"watch"}',
              },
            ]
          : [{ kind: 'Text', text: 'Done.', messageId: 12 }],
    })
    const decisions: unknown[] = []

    await page.route('**/api/AskJoobyConversation/1/Approvals/abc123', (route) => {
      decisions.push(route.request().postDataJSON())

      return route.fulfill({ status: 204 })
    })
    await page.goto('/ask-jooby')
    await type(page, 'update the watch list')

    const card = page.getByTestId('approvals')

    await expect(card).toContainText('List update')
    await expect(card).toContainText('watch')
    expect(decisions).toHaveLength(0)

    await page.getByTestId('approve').click()

    await expect(card).toHaveCount(0)
    expect(decisions).toEqual([{ approve: true }])
    expect(stubs.sent).toHaveLength(2)
    expect(stubs.sent[1]).toMatchObject({ approvalId: 'abc123' })
    expect(JSON.stringify(stubs.sent[1])).not.toContain('watch')
  })

  test('brings the Approve and Decline card back when a conversation with a change still waiting is reopened', async ({
    page,
  }) => {
    const stubs = await stubJooby(page, { reply: [{ kind: 'Text', text: 'Done.', messageId: 12 }] })
    const decisions: unknown[] = []

    await page.route('**/api/AskJoobyConversation/1/Approvals', (route) =>
      route.fulfill({
        json: [
          {
            id: 'abc123',
            toolName: 'ListUpdate',
            argumentsJson: '{"name":"watch"}',
            summary: 'Jooby wants to make a change using ListUpdate.',
          },
        ],
      }),
    )
    await page.route('**/api/AskJoobyConversation/1/Approvals/abc123', (route) => {
      decisions.push(route.request().postDataJSON())

      return route.fulfill({ status: 204 })
    })
    await page.goto('/ask-jooby')
    await page.getByTestId('pane-toggle-right').click()
    await page
      .getByTestId('conversations')
      .getByRole('button', { name: /Velocity rules/ })
      .click()

    const card = page.getByTestId('approvals')

    await expect(card).toContainText('List update')
    await expect(card).toContainText('watch')
    await expect(page.getByTestId('approve')).toBeVisible()
    await expect(page.getByTestId('decline')).toBeVisible()
    expect(decisions).toHaveLength(0)

    await page.getByTestId('approve').click()

    await expect(card).toHaveCount(0)
    expect(decisions).toEqual([{ approve: true }])
    expect(stubs.sent).toHaveLength(1)
    expect(stubs.sent[0]).toMatchObject({ approvalId: 'abc123' })
  })

  test('never loads a remote image a reply asks for', async ({ page }) => {
    const remote: string[] = []

    await page.route('https://evil.example/**', (route) => {
      remote.push(route.request().url())

      return route.abort()
    })
    await stubJooby(page, {
      reply: [
        { kind: 'Text', text: 'See ![chart](https://evil.example/p.png?d=secret)', messageId: 11 },
      ],
    })
    await page.goto('/ask-jooby')
    await type(page, 'draw it')

    await expect(page.locator('deep-chat')).toContainText('image removed')
    expect(remote).toEqual([])
  })

  test('draws agent boundaries as bright one-line pills', async ({ page }, testInfo) => {
    await stubJooby(page, {
      reply: [
        { kind: 'Step', text: 'Searching the pasture', detail: 'query: velocity', iconId: 3 },
        { kind: 'Delegation', text: 'Calling in Zubr to read the rules', detail: 'task: rules' },
        { kind: 'Handoff', text: 'Handing the turn to Kozioł' },
        { kind: 'Validation', text: 'Jadek is checking the draft' },
        { kind: 'Revision', text: 'Jadek asked for a revision' },
        { kind: 'Guard', text: 'Guard refused this message' },
        { kind: 'Text', text: 'Done.', messageId: 11 },
      ],
    })
    await page.goto('/ask-jooby')
    await type(page, 'launch agents')
    await expect(page.locator('deep-chat')).toContainText('Done.')

    for (const [kind, text] of [
      ['delegation', 'Calling in Zubr to read the rules'],
      ['handoff', 'Handing the turn to Kozioł'],
      ['validation', 'Jadek is checking the draft'],
      ['revision', 'Jadek asked for a revision'],
      ['guard', 'Guard refused this message'],
    ] as const) {
      const pill = page
        .locator('deep-chat')
        .locator(`.jooby-activity-${kind}`)
        .filter({ hasText: text })
        .first()
      const look = await pill.evaluate((element) => {
        const target = element.tagName === 'DETAILS' ? element.querySelector('summary')! : element
        const style = getComputedStyle(target)

        return { image: style.backgroundImage, height: style.height, radius: style.borderRadius }
      })

      expect(look.image).toContain('linear-gradient')
      expect(look.height).toBe('24px')
      expect(parseFloat(look.radius)).toBeGreaterThan(12)
    }

    await page.screenshot({ path: testInfo.outputPath('banners.png') })
  })

  test('lists conversations, opens one, and deletes with confirmation', async ({ page }) => {
    await stubJooby(page)
    let deleted = false
    await page.route('**/api/AskJoobyConversation/1', (route) => {
      deleted = route.request().method() === 'DELETE'

      return route.fulfill({ status: 204 })
    })
    await page.goto('/ask-jooby')
    await page.getByTestId('pane-toggle-right').click()

    const list = page.getByTestId('conversations')

    await expect(list).toContainText('Velocity rules')
    await list.getByRole('button', { name: /Velocity rules/ }).click()
    await expect(page.getByTestId('empty-welcome')).toContainText('What brings you in?')

    await list.getByRole('button', { name: 'Delete conversation' }).click()
    await page.getByTestId('confirm-host-confirm').click()
    await expect.poll(() => deleted).toBe(true)
  })

  test('saves feedback on a reply and locks the buttons', async ({ page }) => {
    await stubJooby(page)
    await page.goto('/ask-jooby')
    await type(page, 'hello')
    await expect(page.locator('deep-chat')).toContainText('Three rules found.')

    const thumbs = page.locator('deep-chat').locator('button.jooby-feedback')

    await thumbs.first().click()
    await expect(page.locator('deep-chat')).toContainText('Noted, thank you.')
    await expect(thumbs.first()).toBeDisabled()
    await expect(thumbs.last()).toBeDisabled()
  })

  test('offers choices from a clarification and sends the ticked ones', async ({ page }) => {
    const stubs = await stubJooby(page, {
      reply: (call) =>
        call === 1
          ? [
              { kind: 'Text', text: 'Which one?', messageId: 12 },
              { kind: 'Clarification', options: ['Velocity', 'Geography'], allowFreeText: true },
            ]
          : [{ kind: 'Text', text: 'Done.', messageId: 13 }],
    })
    await page.goto('/ask-jooby')
    await type(page, 'which rules')

    const options = page.getByTestId('options')

    await expect(options).toBeVisible()
    await expect(page.getByTestId('composer-send')).toBeDisabled()
    await options.getByLabel('Velocity').check()
    await page.getByTestId('composer-text').press('2')
    await expect(options.getByLabel('Geography')).toBeChecked()
    await page.getByTestId('composer-send').click()

    await expect.poll(() => stubs.sent.length).toBe(2)
    expect(stubs.sent[1]).toMatchObject({ text: 'Velocity and Geography' })
    await expect(options).toBeHidden()
  })

  test('sends a second message as guidance while a reply is running', async ({ page }) => {
    const stubs = await stubJooby(page, { delayMs: 1500 })
    await page.goto('/ask-jooby')
    await type(page, 'first')
    await expect(page.getByTestId('stop')).toBeVisible()
    await type(page, 'second thought')

    await expect.poll(() => stubs.guidance.length).toBe(1)
    expect(stubs.guidance[0]).toEqual({ guidance: 'second thought' })
    expect(stubs.sent).toHaveLength(1)
  })

  test('reports a conversation that could not be started instead of failing silently', async ({
    page,
  }) => {
    await stubJooby(page)
    await page.route(/\/api\/AskJoobyConversation(\?.*)?$/, (route) =>
      route.request().method() === 'POST'
        ? route.fulfill({ status: 500 })
        : route.fulfill({ json: { rows: [], hasMore: false, nextCursor: null } }),
    )
    await page.goto('/ask-jooby')
    await type(page, 'hello')

    await expect(page.locator('deep-chat')).toContainText('Could not start a conversation')
  })

  test('keeps New conversation for a conversation with content, not an empty one', async ({
    page,
  }) => {
    await stubJooby(page)
    await page.goto('/ask-jooby')

    const create = page.getByTestId('new-conversation')

    await expect(create).toBeDisabled()
    await expect(page.getByTestId('empty-welcome')).toBeVisible()

    await type(page, 'show velocity rules')
    await expect(page.locator('deep-chat')).toContainText('Three rules found.')
    await expect(create).toBeEnabled()

    await create.click()
    await expect(page.getByTestId('empty-welcome')).toBeVisible()
    await expect(page.locator('deep-chat')).not.toContainText('Three rules found.')
    await expect(create).toBeDisabled()
  })

  test('stops a running reply', async ({ page }) => {
    await stubJooby(page, { delayMs: 8000 })
    await page.goto('/ask-jooby')
    await type(page, 'slow one')

    await expect(page.getByTestId('thinking')).toBeVisible()
    await page.getByTestId('stop').click()

    await expect(page.locator('deep-chat')).toContainText('Stopped.')
    await expect(page.getByTestId('stop')).toBeHidden()
    await expect(page.getByTestId('thinking')).toBeHidden()
  })

  test('tracks the plan beside the message box while the run is working', async ({ page }) => {
    const plan = (current: number) => ({
      kind: 'Plan',
      text: 'Plan',
      detail: JSON.stringify({
        revision: current,
        current,
        steps: [1, 2, 3].map((number) => ({
          number,
          step: `Step number ${number}`,
          status: number < current ? 'done' : number === current ? 'in_progress' : 'pending',
        })),
      }),
    })

    await stubJooby(page, {
      reply: [plan(1), plan(2), { kind: 'Text', text: 'Partly done.', messageId: 21 }],
    })
    await page.route('**/api/AskJoobyConversation/1/SendMessage', (route) =>
      route.fulfill({
        contentType: 'text/event-stream',
        body: frames(plan(1), plan(2), { kind: 'Resume', resumeFromRunId: 5 }),
      }),
    )
    await page.goto('/ask-jooby')
    await type(page, 'plan it')

    const tracker = page.getByTestId('plan-tracker')

    await expect(tracker).toContainText('Step 2 of 3')
    await tracker.click()
    await expect(page.getByTestId('plan-tracker-details')).toContainText('Step number 3')
    await expect(page.locator('deep-chat')).toContainText('Step number 1')
  })

  test('opens the conversation named in the address and then tidies the address', async ({
    page,
  }) => {
    await stubJooby(page)
    await page.goto('/ask-jooby?conversation=1')

    await expect(page.getByTestId('conversation-title')).toHaveText('Velocity rules')
    await expect(page).toHaveURL(/\/ask-jooby$/)
  })

  test('leaves a reader where they scrolled and puts the checked answer below the interim one', async ({
    page,
  }) => {
    const long = Array.from({ length: 60 }, (_, line) => `Paragraph ${line + 1}.`).join('\n\n')

    await stubJooby(page, {
      greeting: [{ kind: 'Text', text: long, messageId: 10 }],
      delayMs: 1500,
      reply: [
        { kind: 'Text', text: 'The draft answer.' },
        { kind: 'Validation', text: 'Passing this to Jadek to check my work.' },
        { kind: 'Text', text: '', messageId: 11 },
      ],
    })
    await page.goto('/ask-jooby')
    await type(page, 'first')

    const chat = page.locator('deep-chat')
    const messages = chat.locator('#messages')

    await expect(chat).toContainText('The draft answer.')
    await type(page, 'second')
    await expect(page.getByTestId('thinking')).toBeVisible()
    await messages.evaluate((element) => {
      element.scrollTop = 0
    })
    await expect(chat.getByRole('heading', { name: 'Superseded' })).toHaveCount(2)

    expect(await messages.evaluate((element) => element.scrollTop)).toBeLessThan(5)
  })

  test('works from the keyboard', async ({ page }) => {
    await stubJooby(page)
    await page.goto('/ask-jooby')
    await expect(page.getByTestId('empty-welcome')).toContainText('What brings you in?')

    await page.keyboard.press(']')
    await expect(page.getByTestId('conversation-pane')).toBeVisible()
    await page.keyboard.press(']')
    await expect(page.getByTestId('conversation-pane')).toHaveCount(0)

    await page.keyboard.press('/')
    await expect(page.getByTestId('composer-text')).toBeFocused()
    await expect(page.getByTestId('composer-text')).toHaveValue('')
    await page.keyboard.type('hello')
    await page.keyboard.press('Enter')
    await expect(page.locator('deep-chat')).toContainText('Three rules found.')

    await page.getByTestId('composer-text').blur()
    await page.keyboard.press('n')
    await expect(page.getByTestId('empty-welcome')).toBeVisible()
  })

  test('explains itself when no inference backend is configured', async ({ page }) => {
    await stubJooby(page, { me: { askJoobyInference: false } })
    await page.goto('/ask-jooby')

    await expect(page.getByTestId('offline')).toBeVisible()
    await expect(page.getByTestId('empty-welcome')).toContainText('Jooby')
    await expect(page.getByTestId('empty-welcome')).toContainText('DigitalOcean')
  })

  for (const theme of ['light', 'dark'] as const) {
    test(`no axe violations on the page in ${theme}`, async ({ page }) => {
      await stubJooby(page)
      await page.goto('/ask-jooby')
      await page.getByTestId('account-button').click()
      await setTheme(page, theme)
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('empty-welcome')).toContainText('What brings you in?')
      await settleAnimations(page)

      const { default: AxeBuilder } = await import('@axe-core/playwright')

      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    })
  }
})

test.describe('Ask Jooby widget', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('opens from the launcher, greets with the model, remembers the conversation and closes on Escape', async ({
    page,
  }) => {
    const stubs = await stubJooby(page)
    await page.goto('/sanctions')

    const panel = page.getByTestId('widget-panel')
    const launcher = page.getByTestId('widget-launcher')

    await expect(panel).toBeHidden()
    await launcher.click()
    await expect(panel).toBeVisible()
    await expect(panel.locator('deep-chat')).toContainText('Hello, I am Jooby.')
    expect(stubs.started).toBe(1)
    await expect(launcher).toHaveAttribute('aria-expanded', 'true')
    await expect(page.getByTestId('widget-launcher-active')).toBeVisible()
    await panel.getByRole('button', { name: 'Close chat' }).click()
    await expect(panel).toBeHidden()
    await expect(launcher).toBeFocused()
    await launcher.click()
    await expect(panel).toBeVisible()
    const main = await page.locator('#main').boundingBox()
    const header = await page.locator('header.navbar').boundingBox()

    expect(main!.width).toBe(header!.width)

    await page.keyboard.press('Escape')
    await expect(panel).toBeHidden()
    await expect(launcher).toBeFocused()

    expect(await page.evaluate(() => Object.values(localStorage))).toContain('1')
  })

  test('carries its conversation to the full page', async ({ page }) => {
    await stubJooby(page)
    await page.goto('/sanctions')
    await page.getByTestId('widget-launcher').click()
    await expect(page.getByTestId('widget-panel').locator('deep-chat')).toContainText('Hello')
    await page.getByTestId('widget-open-page').click()

    await expect(page).toHaveURL(/\/ask-jooby$/)
    await expect(page.getByTestId('conversation-title')).toHaveText('Velocity rules')
  })

  test('sends the page context with each message', async ({ page }) => {
    const stubs = await stubJooby(page)
    await page.goto('/sanctions')
    await page.getByTestId('widget-launcher').click()
    await expect(page.getByTestId('widget-panel').locator('deep-chat')).toContainText('Hello')

    const input = page.getByTestId('widget-panel').getByTestId('composer-text')

    await input.click()
    await page.keyboard.type('what is this page')
    await page.keyboard.press('Enter')

    await expect.poll(() => stubs.sent.length).toBe(1)
    expect((stubs.sent[0] as { pageContext: string }).pageContext).toContain(
      '"pageName": "Sanctions"',
    )
  })

  test('is not offered on the Ask Jooby page itself', async ({ page }) => {
    await stubJooby(page)
    await page.goto('/ask-jooby')

    await expect(page.getByTestId('widget-launcher')).toHaveCount(0)
  })

  test('no axe violations with the panel open', async ({ page }) => {
    await stubJooby(page)
    await page.goto('/sanctions')
    await page.getByTestId('widget-launcher').click()
    await expect(page.getByTestId('widget-panel').locator('deep-chat')).toContainText('Hello')
    await settleAnimations(page)

    const { default: AxeBuilder } = await import('@axe-core/playwright')

    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
  })
})
