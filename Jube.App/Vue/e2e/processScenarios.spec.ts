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

import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { join } from 'node:path'
import process from 'node:process'
import type { Locator, Page } from '@playwright/test'
import { expect, test } from '@playwright/test'

const docsRoot = join(
  process.cwd(),
  '..',
  '..',
  'docs',
  'Configuration',
  'Models',
  'Processes',
  'Scenarios',
)
const walkPassword = process.env.JUBE_WALK_PASSWORD ?? ''
const only = (process.env.JUBE_WALK_ONLY ?? '').split(',').filter((slug) => slug !== '')
const noRefresh = process.env.JUBE_WALK_NOREFRESH === '1'

const order = [
  'supervisor-view',
  'case-evidence-snapshot',
  'sanctions-hit-adjudication',
  'source-of-funds-request',
  'enhanced-due-diligence',
  'adverse-media-and-pep-review',
  'periodic-kyc-refresh',
  'suspicious-activity-report-filing',
  'card-fraud-customer-confirmation',
  'chargeback-handling',
  'dormant-account-reactivation',
  'rule-tuning-approval',
  'case-qa-sampling',
  'alert-backlog-escalation',
  'intake-form-routing',
  'triage-with-a-decision-table',
  'request-information-reply',
  'breach-escalation',
  'platform-health-review',
  'four-eyes-close',
  'reopen-review',
  'two-reviews-then-decide',
  'payment-hold-decision',
  'offered-processes-per-status',
  'model-change-approval',
  'model-change-control',
]

interface Report {
  scenario: string
  step: number
  text: string
  status: 'passed' | 'failed' | 'unautomated' | 'blocked'
  detail?: string
}

const reports: Report[] = []

function walkthrough(slug: string): { number: number; text: string }[] {
  const page = readFileSync(join(docsRoot, slug, 'index.md'), 'utf8').replace(/\r\n/g, '\n')
  const body = /## Walkthrough\n([\s\S]*?)(?=\n## )/.exec(page)?.[1] ?? ''

  return [...body.matchAll(/^(\d+)\. (.+)$/gm)].map((m) => ({ number: Number(m[1]), text: m[2]! }))
}

interface Gap {
  scenario: string
  step: number
  message: string
}

const gaps: Gap[] = []

class Walk {
  caseKey = ''
  caseId = 0
  user = ''
  pendingDecision: 'approve' | 'reject' | null = null
  chosenOutcome = false
  taskDescription = ''
  needsKey = ''
  timeBlocked = false

  constructor(
    readonly page: Page,
    readonly slug: string,
  ) {
    void this.slug
  }

  step = 0

  gap(message: string): void {
    gaps.push({ scenario: this.slug, step: this.step, message })
    expect.soft(false, `${this.slug} step ${this.step}: ${message}`).toBe(true)
  }

  async signOut(): Promise<void> {
    await this.page.context().clearCookies()
    await this.page.goto('/')
    await this.page.evaluate(
      'try { window.localStorage.clear(); window.sessionStorage.clear() } catch (e) { void e }',
    )
    await this.page.goto('/')
    await expect(this.page.getByLabel('User name')).toBeVisible()
  }

  async signIn(user: string): Promise<void> {
    await this.signOut()

    for (const password of [walkPassword, user]) {
      if (password === '') continue

      await this.page.getByLabel('User name').fill(user)
      await this.page.getByLabel('Password', { exact: true }).fill(password)
      await this.page.getByRole('button', { name: 'Sign in' }).click()

      const forced = this.page.getByText('Choose a new password')
      const nav = this.page.getByRole('navigation', { name: 'Main navigation' })

      await expect(forced.or(nav).or(this.page.getByRole('alert')).first()).toBeVisible()

      if (await forced.isVisible()) {
        await this.page.getByLabel('New password', { exact: true }).fill(walkPassword)
        await this.page.getByLabel('Confirm new password').fill(walkPassword)
        await this.page.getByRole('button', { name: 'Change password and sign in' }).click()
      }

      if (
        await nav.waitFor({ timeout: 20000 }).then(
          () => true,
          () => false,
        )
      ) {
        this.user = user

        return
      }

      await this.page.goto('/')
    }

    throw new Error(`could not sign in as ${user}`)
  }

  async openCases(): Promise<void> {
    await this.page.getByRole('link', { name: 'Cases' }).first().click()
    await expect(this.page.getByTestId('cases-page')).toBeVisible()
    await expect(
      this.page.getByTestId('cases-list').or(this.page.getByTestId('cases-needs-action')).first(),
    ).toBeVisible()
  }

  async resolve(key: string): Promise<number> {
    const response = await this.page.request.get(
      `/api/GetCaseByCaseKeyValueQuery?key=AccountId&value=${encodeURIComponent(key)}`,
      { headers: { Accept: 'application/json' } },
    )
    const rows = (await response.json()) as { id: number }[]

    expect(rows.length, `case ${key} exists`).toBeGreaterThan(0)

    return rows[0]!.id
  }

  async findCase(key: string): Promise<void> {
    await this.openCases()

    await this.page.getByTestId('case-find').fill(key)

    const row = this.page
      .getByTestId('cases-list')
      .locator('.tabulator-row')
      .filter({ hasText: key })
      .first()

    await expect(row).toBeVisible()
    await row.getByRole('button', { name: 'Open case' }).click()
    await expect(this.page.getByTestId('case-decide')).toBeVisible()

    this.caseKey = key
    this.caseId = Number(/\/cases\/(\d+)/.exec(this.page.url())?.[1] ?? 0)
  }

  async ensureCasePage(): Promise<void> {
    if (!this.page.url().includes('/cases/')) {
      if (this.caseId === 0 && this.caseKey !== '') this.caseId = await this.resolve(this.caseKey)

      if (this.caseId === 0) throw new Error('no case is open')

      await this.page.goto(`/cases/${this.caseId}`)
    }

    await expect(this.page.getByTestId('case-decide')).toBeVisible()
  }

  async needsAction(task: string, key: string): Promise<void> {
    await this.openCases()

    const row = this.page
      .getByTestId('cases-needs-action')
      .locator('.tabulator-row')
      .filter({ hasText: task })
      .filter({ hasText: key === '' ? this.caseKey : key })

    if (noRefresh) {
      await expect(row.first()).toBeVisible({ timeout: 45000 })
    } else {
      await expect(async () => {
        await this.page.reload()
        await expect(row.first()).toBeVisible({ timeout: 4000 })
      }).toPass({ timeout: 40000, intervals: [2000] })
    }

    this.needsKey = key === '' ? this.caseKey : key

    if (this.caseKey === '') this.caseKey = this.needsKey
  }

  async openCaseFromNeeds(key: string): Promise<void> {
    const wanted = key === '' ? this.needsKey || this.caseKey : key

    if (!this.page.url().includes('/cases') || this.page.url().match(/\/cases\/\d+/))
      await this.openCases()

    const link = this.page
      .getByTestId('cases-needs-action')
      .getByRole('link', { name: wanted })
      .first()

    if (noRefresh) {
      await expect(link).toBeVisible({ timeout: 60000 })
    } else {
      await expect(async () => {
        await this.page.reload()
        await expect(link).toBeVisible({ timeout: 4000 })
      }).toPass({ timeout: 60000, intervals: [3000] })
    }

    await link.click()
    await expect(this.page.getByTestId('case-decide')).toBeVisible()
    this.caseKey = wanted
    this.caseId = Number(/\/cases\/(\d+)/.exec(this.page.url())?.[1] ?? 0)
  }

  async nextStep(name: string): Promise<Locator> {
    await this.ensureCasePage()

    const tile = this.page
      .locator('[data-testid^="case-decide-tab-nextstep-"]')
      .filter({ hasText: name === '' ? /Next step/ : `Next step: ${name}` })

    if (noRefresh) {
      await expect(tile.first()).toBeVisible({ timeout: 45000 })
    } else {
      await expect(async () => {
        await this.page.reload()
        await expect(this.page.getByTestId('case-decide')).toBeVisible()
        await expect(tile.first()).toBeVisible({ timeout: 4000 })
      }).toPass({ timeout: 40000, intervals: [2000] })
    }

    await tile.first().click()

    const dialog = this.page.getByTestId('case-process-task-dialog')

    await expect(dialog).toBeVisible()
    this.pendingDecision = null
    this.chosenOutcome = false

    return dialog
  }

  dialog(): Locator {
    return this.page.getByTestId('case-process-task-dialog')
  }

  async choose(label: string): Promise<void> {
    const dialog = this.dialog()

    if (!(await dialog.isVisible())) await this.nextStep('')

    if (
      /^(Approve|Reject)$/i.test(label) &&
      (await dialog.getByTestId('task-approve').count()) > 0
    ) {
      this.pendingDecision = label.toLowerCase() as 'approve' | 'reject'

      return
    }

    const radio = dialog.getByRole('radio', { name: label })

    if (await radio.count()) {
      await radio.first().check()
      this.chosenOutcome = true

      return
    }

    const select = dialog.getByTestId('task-outcome-select')

    if (await select.count()) {
      const options = await select.locator('option').allInnerTexts()
      const match = options.find((o) => o.trim().toLowerCase() === label.trim().toLowerCase())

      if (!match) {
        this.gap(`outcome "${label}" is not among the outcomes offered: ${options.join(' | ')}`)

        return
      }

      await select.selectOption({ label: match })
      this.chosenOutcome = true

      return
    }

    const offered = await dialog.getByTestId('task-outcomes').allInnerTexts()

    this.gap(
      `outcome "${label}" is not offered by the task dialog (offers: ${offered.join(' | ') || 'none'})`,
    )
  }

  async reason(text: string): Promise<void> {
    const dialog = this.dialog()
    const box = dialog
      .getByTestId('task-reason')
      .or(dialog.getByRole('textbox', { name: /reason/i }))
      .or(dialog.locator('textarea'))
      .first()

    if (await box.count()) {
      await box.fill(text)
    } else {
      this.gap('the page says to write a reason but the dialog has no reason box')
    }
  }

  async press(label: string): Promise<void> {
    const dialog = this.dialog()

    if (/^Done$/i.test(label)) {
      if (this.pendingDecision !== null) {
        this.gap(
          'the page says to press Done after choosing Approve or Reject, but the decision task has no Done button: choosing Approve or Reject completes it',
        )
        await this.finishDecision()

        return
      }

      if (await dialog.getByTestId('task-done').count()) {
        await dialog.getByTestId('task-done').click()
      } else if (await dialog.getByTestId('task-complete').count()) {
        const label = (await dialog.getByTestId('task-complete').innerText()).trim()

        if (label !== 'Done')
          this.gap(`the page says to press Done, but the button reads "${label}"`)

        await dialog.getByTestId('task-complete').click()
      } else {
        throw new Error('no Done button in the task dialog')
      }
    } else if (/^Submit and complete$/i.test(label)) {
      await dialog.getByTestId('task-submit').click()
    } else {
      await this.page.getByRole('button', { name: label }).last().click()
    }

    await expect(dialog).toBeHidden({ timeout: 20000 })
  }

  async finishDecision(): Promise<void> {
    const dialog = this.dialog()

    if (this.pendingDecision === null) return

    await dialog
      .getByTestId(this.pendingDecision === 'approve' ? 'task-approve' : 'task-reject')
      .click()
    this.pendingDecision = null
    await expect(dialog).toBeHidden({ timeout: 20000 })
  }

  async startProcess(name: string): Promise<void> {
    await this.ensureCasePage()
    await this.page.getByTestId('case-decide-tab-process').click()

    const dialog = this.page.getByTestId('case-process-start-dialog')

    await expect(dialog).toBeVisible()

    const select = dialog.getByTestId('case-process-choice')
    const options = await select.locator('option').allInnerTexts()
    const match = options.find((o) => o.toLowerCase().includes(name.toLowerCase()))

    if (!match) {
      this.gap(
        `the process "${name}" is not offered by Start a process on this case (offers: ${options.join(' | ')})`,
      )
      await this.page.keyboard.press('Escape')

      return
    }

    await select.selectOption({ label: match })

    if (name === 'Platform health review') {
      await dialog.getByLabel('Email address or addresses to tell').fill('walk@example.com')
    }

    await dialog.getByRole('button', { name: 'Start', exact: true }).click()
    await expect(dialog).toBeHidden({ timeout: 20000 })
  }

  async note(text: string): Promise<void> {
    await this.ensureCasePage()
    await this.page.getByTestId('case-decide-tab-note').click()

    const dialog = this.page.getByTestId('case-note-dialog')

    await expect(dialog).toBeVisible()

    const action = dialog.getByTestId('case-note-action')

    if (await action.count()) {
      const options = await action.locator('option').all()

      if (options.length > 1) await action.selectOption({ index: 1 })
    }

    await dialog.locator('textarea').first().fill(text)
    await dialog.getByRole('button', { name: 'Add note' }).click()
    await expect(dialog).toBeHidden({ timeout: 20000 })
  }

  async ends(outcome: string): Promise<void> {
    await expect(async () => {
      await this.page.goto('/administration/processes/instances')
      await expect(this.page.getByTestId('adminProcessInstances-page')).toBeVisible()
      await this.page.getByTestId('search-state-completed').click()
      await this.page.getByTestId('search-case-key').fill(this.caseKey)
      await this.page.getByTestId('search-submit').click()
      await expect(
        this.page
          .getByTestId('search-table')
          .locator('.tabulator-row')
          .filter({ hasText: outcome })
          .first(),
      ).toBeVisible({ timeout: 5000 })
    }).toPass({ timeout: 90000, intervals: [3000] })
  }

  async statusMove(name: string): Promise<void> {
    await this.ensureCasePage()
    await this.page.getByTestId('case-decide-tab-status').click()

    const dialog = this.page.getByTestId('case-status-dialog')

    await expect(dialog).toBeVisible()
    await dialog.getByText(name, { exact: true }).first().click()
    await dialog.getByTestId('case-status-move').click()
    await expect(dialog).toBeHidden({ timeout: 20000 })
  }

  async holdOpen(): Promise<void> {
    await this.ensureCasePage()
    await this.page.getByTestId('case-decide-tab-hold').click()
    await expect(this.page.getByTestId('case-hold-dialog')).toBeVisible()
  }

  async holdChoose(verb: string): Promise<void> {
    await this.page.locator(`[data-testid^="case-hold-${verb.toLowerCase()}-"]`).first().click()
  }

  async holdConfirm(): Promise<void> {
    await this.page.getByTestId('case-hold-confirm').click()
    await expect(this.page.getByTestId('case-hold-dialog')).toBeHidden({ timeout: 20000 })
  }

  async holdReason(text: string): Promise<void> {
    await this.page.getByTestId('case-hold-reason').fill(text)
  }

  async intakeForm(): Promise<void> {
    const form = this.dialog()

    await expect(form).toBeVisible()
    await form.getByLabel('Was the customer reached?').selectOption({ label: 'Yes' })
    await form.getByLabel('How urgent is it?').selectOption({ label: 'Urgent' })
    await form.getByLabel('Summary of the intake').fill('Recorded by the documentation walk')
  }

  async adminNav(item: string): Promise<void> {
    const nav = this.page.getByRole('navigation', { name: 'Main navigation' })

    await nav.getByText('Administration', { exact: true }).click()
    await nav.getByRole('link', { name: 'Processes', exact: true }).click()
    await this.page.getByText(item, { exact: true }).first().click()
    await expect(
      this.page.getByTestId('adminProcessInstances-page').or(this.page.locator('main')).first(),
    ).toBeVisible()
  }

  async searchState(name: string): Promise<void> {
    await this.page.getByTestId(`search-state-${name.toLowerCase()}`).click()
  }

  async searchFor(key: string): Promise<void> {
    await this.page.getByTestId('search-case-key').fill(key)
    await this.page.getByTestId('search-submit').click()
    this.caseKey = key
  }

  async tick(label: string): Promise<void> {
    const toggle = this.page.getByTestId(
      label === 'Overdue only' ? 'search-overdue' : 'search-incident',
    )

    await toggle.check()
  }

  async openRow(): Promise<void> {
    await this.page.locator('[data-testid^="instance-open-"]').first().click()
    await expect(
      this.page.getByTestId('process-detail').or(this.page.locator('main')).first(),
    ).toBeVisible()
  }

  async closeCase(): Promise<void> {
    await this.ensureCasePage()
    await this.page.getByTestId('case-close').click()

    const select = this.page.getByTestId('case-close-reason-select')

    await expect(select).toBeVisible()
    await select.selectOption({ index: 1 })
    await this.page.getByTestId('case-close-confirm').click()
    await expect(this.page.getByTestId('decision-banner')).toBeVisible()
  }

  async reopenCase(): Promise<void> {
    await this.ensureCasePage()
    await this.page.getByTestId('case-reopen').click()

    const confirm = this.page.getByTestId('confirm-host-confirm')

    if (await confirm.isVisible().catch(() => false)) await confirm.click()

    await expect(this.page.getByTestId('decision-banner')).toBeVisible()
  }
}

const pattern = new RegExp(
  [
    String.raw`(?<timebound>Do nothing for)`,
    String.raw`(?<repeat>Repeat (?:the exercise|with))`,
    String.raw`(?<status>choose \*\*Status\*\*, choose \*(?<statusName>[^*]+)\*[^.]*?press \*\*Save changes\*\*)`,
    String.raw`(?<holdopen>choose \*\*Held payment\*\*)`,
    String.raw`(?<holdact>[Cc]hoose \*\*(?<holdVerb>Refuse|Release)\*\*)`,
    String.raw`(?<intake>The form opens in a window)`,
    String.raw`(?<addnote>Add a \*\*Note\*\*|in a case note|in a note)`,
    String.raw`(?<admin>Open \*\*Administration\*\*, then \*\*(?<hubItem>[^*]+)\*\*)`,
    String.raw`(?<state>[Cc]hoose \*\*(?<stateName>Running|Completed|All)\*\*)`,
    String.raw`(?<tick>Tick \*\*(?<toggle>Overdue only|With an incident only)\*\*)`,
    String.raw`(?<searchfor>search for \`(?<sfKey>[A-Z0-9-]+)\`)`,
    String.raw`(?<openrow>open the row)`,
    String.raw`(?<clear>with \*\*Clear filters\*\*)`,
    String.raw`(?<asuser>\b[Aa]s \`(?<asName>\w+)\`(?=[, ]))`,
    String.raw`(?<complete>complete \*(?<completeName>[^*]+)\*(?: again)?)`,
    String.raw`(?<sign>[Ss]ign in as \`(?<user>\w+)\`)`,
    String.raw`(?<search>search by case key for \`(?<searchKey>[A-Z0-9-]+)\`)`,
    String.raw`(?<needs>\*\*Needs your action\*\* lists \*(?<needsTask>[^*]+)\*(?: for \`(?<needsKey>[A-Z0-9-]+)\`)?)`,
    String.raw`(?<link>[Cc]hoose the case key(?: of \`(?<linkKey>[A-Z0-9-]+)\`)?)`,
    String.raw`(?<startp>\*\*Start a process\*\*[^.]*?choose \*(?<startName>[^*]+)\*[^.]*?press \*\*Start\*\*)`,
    String.raw`(?<next>choose \*\*Next step\*\*|Choose \*\*Next step\*\*|choose \*\*Next step\*\* \(\*(?<nextBare>[^*]+)\*\))`,
    String.raw`(?<tile>The tile reads \*Next step: (?<tileName>[^*]+)\*)`,
    String.raw`(?<pickBold>(?:[Cc]hoose|and) \*\*(?<boldChoice>Approve|Reject)\*\*)`,
    String.raw`(?<pick>(?:Under \*\*Outcome\*\* choose|Choose \*\*Outcome\*\*, then|[Cc]hoose) \*(?<choice>[^*]+)\*)`,
    String.raw`(?<why>write the (?:\*\*)?[Rr]eason(?:\*\*)?|with a reason|write a \*\*Reason\*\*)`,
    String.raw`(?<press>[Pp]ress \*\*(?<button>[^*]+)\*\*)`,
    String.raw`(?<ends>The process ends as \*(?<endsAs>[^*]+)\*)`,
    String.raw`(?<note>Under \*\*Decide\*\* choose \*\*Note\*\*)`,
    String.raw`(?<close>Under \*\*Decide\*\* choose \*\*Close\*\*)`,
    String.raw`(?<reopen>Under \*\*Decide\*\* choose \*\*Reopen\*\*)`,
  ].join('|'),
  'g',
)

async function runStep(walk: Walk, text: string): Promise<'passed' | 'unautomated'> {
  if (walk.timeBlocked) return 'unautomated'

  if (/\*\*Models\*\*|Waiting for you/.test(text)) return 'unautomated'

  const matches = [...text.matchAll(pattern)]
  const actions = matches.filter((m) => {
    const g = m.groups!

    return !(g.press && /^(Close case)$/.test(g.button ?? '') && false)
  })

  if (actions.length === 0) return 'unautomated'

  let tileName = /The tile reads \*Next step: ([^*]+)\*/.exec(text)?.[1] ?? ''
  const reasonText = 'Recorded by the documentation walk'
  let handled = 0
  let completed = false

  for (let i = 0; i < actions.length; i++) {
    const g = actions[i]!.groups!

    if (g.sign) {
      completed = false
      await walk.signIn(g.user!)
      handled++
    } else if (g.asuser) {
      completed = false

      const id = walk.caseId

      await walk.signIn(g.asName!)
      walk.caseId = id
      handled++
    } else if (g.complete) {
      await walk.nextStep(g.completeName!)
      await walk.press('Done')
      handled++
    } else if (g.timebound) {
      walk.timeBlocked = true

      return 'unautomated'
    } else if (g.repeat) {
      return 'unautomated'
    } else if (g.status) {
      await walk.statusMove(g.statusName!)
      handled++
    } else if (g.holdopen) {
      await walk.holdOpen()
      handled++
    } else if (g.holdact) {
      await walk.holdChoose(g.holdVerb!)
      handled++
    } else if (g.intake) {
      await walk.intakeForm()
      handled++
    } else if (g.addnote) {
      if (!(await walk.dialog().isVisible())) await walk.note(reasonText)

      handled++
    } else if (g.admin) {
      await walk.adminNav(g.hubItem!)
      handled++
    } else if (g.state) {
      await walk.searchState(g.stateName!)
      handled++
    } else if (g.tick) {
      await walk.tick(g.toggle!)
      handled++
    } else if (g.searchfor) {
      await walk.searchFor(g.sfKey!)
      handled++
    } else if (g.clear) {
      await walk.page.getByTestId('search-clear').click()
      handled++
    } else if (g.openrow) {
      await walk.openRow()
      handled++
    } else if (g.search) {
      await walk.findCase(g.searchKey!)
      handled++
    } else if (g.needs) {
      await walk.needsAction(g.needsTask!, g.needsKey ?? '')
      handled++
    } else if (g.link) {
      await walk.openCaseFromNeeds(g.linkKey ?? '')
      handled++
    } else if (g.startp) {
      await walk.startProcess(g.startName!)
      handled++
    } else if (g.next) {
      completed = false
      await walk.nextStep(tileName)
      handled++
    } else if (g.tile) {
      tileName = g.tileName!
    } else if (g.pickBold) {
      if (!completed) await walk.choose(g.boldChoice!)

      handled++
    } else if (g.pick) {
      if (!completed) await walk.choose(g.choice!)

      handled++
    } else if (completed && (g.why || g.press)) {
      continue
    } else if (g.why) {
      if (await walk.page.getByTestId('case-hold-dialog').isVisible()) {
        await walk.holdReason(reasonText)
      } else {
        await walk.reason(reasonText)
      }

      handled++
    } else if (g.press) {
      const button = g.button!
      const page = walk.page

      if (button === 'Refuse payment' || button === 'Release payment') {
        await walk.holdConfirm()
      } else if (button === 'Search') {
        await page.getByTestId('search-submit').click()
      } else if (button === 'Add note') {
        await walk.note(reasonText)
      } else if (button === 'Start') {
        continue
      } else if (/^(Done|Submit and complete)$/.test(button)) {
        await walk.press(button)
        completed = true
      } else {
        continue
      }

      handled++
    } else if (g.ends) {
      await walk.ends(g.endsAs!)
      handled++
    } else if (g.note) {
      continue
    } else if (g.close) {
      await walk.closeCase()
      handled++
    } else if (g.reopen) {
      await walk.reopenCase()
      handled++
    }
  }

  await walk.finishDecision()

  if (
    /\*\*(Done|Approve|Reject|Submit and complete)\*\*/.test(text) &&
    (await walk.dialog().isVisible())
  ) {
    throw new Error('the task dialog is still open after the step that completes it')
  }

  return handled > 0 ? 'passed' : 'unautomated'
}

const slugs = only.length > 0 ? only : order

async function walkSteps(
  page: Page,
  walk: Walk,
  slug: string,
  steps: { number: number; text: string }[],
): Promise<void> {
  let broken: string | null = null

  for (const step of steps) {
    walk.step = step.number

    if (broken !== null) {
      reports.push({
        scenario: slug,
        step: step.number,
        text: step.text,
        status: 'blocked',
        detail: broken,
      })

      continue
    }

    try {
      const status = await test.step(`${step.number}. ${step.text}`, () => runStep(walk, step.text))

      reports.push({ scenario: slug, step: step.number, text: step.text, status })

      if (process.env.JUBE_WALK_SHOTS)
        await page.screenshot({
          path: `test-results/process-walk/${slug}-step-${step.number}-ok.png`,
        })
    } catch (error) {
      broken = `step ${step.number}: ${(error as Error).message
        .replace(/\u001b\[[0-9;]*m/g, '')
        .split('\n')
        .filter((l) => l.trim() !== '')
        .slice(0, 4)
        .join(' / ')}`
      reports.push({
        scenario: slug,
        step: step.number,
        text: step.text,
        status: 'failed',
        detail: broken,
      })
      await page.screenshot({ path: `test-results/process-walk/${slug}-step-${step.number}.png` })
    }
  }
}

test.describe('the documentation walkthroughs of the process scenarios', () => {
  test.afterEach(({}, testInfo) => {
    const slug = testInfo.title

    mkdirSync('test-results/process-walk-steps', { recursive: true })
    writeFileSync(
      `test-results/process-walk-steps/${slug}.json`,
      JSON.stringify(
        {
          reports: reports.filter((r) => r.scenario === slug),
          gaps: gaps.filter((g) => g.scenario === slug),
        },
        null,
        2,
      ),
    )
  })

  for (const slug of slugs) {
    test(slug, async ({ page }) => {
      const walk = new Walk(page, slug)
      const steps = walkthrough(slug)

      expect(steps.length).toBeGreaterThan(0)

      await walkSteps(page, walk, slug, steps)

      const failed = reports.filter((r) => r.scenario === slug && r.status === 'failed')

      expect(failed.map((r) => `${r.step}: ${r.detail}`)).toEqual([])
    })
  }
})
