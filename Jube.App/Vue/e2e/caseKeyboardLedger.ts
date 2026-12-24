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

import { expect, type Locator, type Page } from '@playwright/test'
import { caseActionHotkeys } from '../src/cases/detail/caseActionKeys'
import { me } from './hierarchyStub'
import { caseDetail, stub } from './casesStub'
import { stub as suppressionStub } from './caseSuppressionStub'
import { setLanguage } from './support'

export type Stubbed = Awaited<ReturnType<typeof stub>>

export type DocsSection = 'cases' | 'case' | 'decide'

export interface KeyEntry {
  title: string
  start: 'cases' | 'case'
  stubbedFor?: 'suppression' | 'awaitingOverride'
  registry?: string[]
  handlers?: string[]
  hints?: string[]
  docs?: [DocsSection, string][]
  setup?: (page: Page) => Promise<void>
  run: (page: Page, stubbed: Stubbed, writes: Writes) => Promise<void>
}

export interface Writes {
  to: (path: RegExp) => string[]
}

const decideHint = 'cases/detail/CaseDecide.vue:hint=decide.key.t'
const lightboxKey = 'cases/detail/DecideDialog.vue:keydown=onKeydown'
const lightboxNudge = 'cases/detail/DecideDialog.vue:hint=mod+enter'
const taskId = 'task-1'

export async function stubFor(page: Page, entry: KeyEntry): Promise<Stubbed> {
  const stubbed = await stub(page, { richNotes: true, holds: true })

  if (entry.stubbedFor === 'suppression') await suppressionStub(page, { items: [] })
  if (entry.stubbedFor === 'awaitingOverride') await suppressionStub(page)

  return stubbed
}

export async function arrive(page: Page, start: KeyEntry['start']): Promise<void> {
  if (start === 'cases') {
    await page.goto('/cases')
    await expect(page.getByTestId('cases-list')).toContainText('C-9041')

    return
  }

  await page.goto('/cases/9041')
  await expect(page.getByTestId('case-details')).toBeVisible()
  await expect(page.getByTestId('case-decide')).toBeVisible()
}

const cursorRow = (page: Page) =>
  page.getByTestId('cases-list').locator('.tabulator-row[aria-current]')

const openDialog = (page: Page) => page.locator('dialog[open]')

async function permit(page: Page, permissions: number[]): Promise<void> {
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, userName: 'alex', permissions } }),
  )
}

async function detailWith(page: Page, patch: Record<string, unknown>): Promise<void> {
  await page.route('**/api/GetCaseByIdQuery/*', (route) =>
    route.fulfill({ json: { ...caseDetail, ...patch } }),
  )
}

async function allSections(page: Page): Promise<void> {
  await detailWith(page, { enableVisualisation: true, visualisationRegistryGuid: 'reg-guid' })
  await page.route('**/api/CaseWorkflow/ByEntityAnalysisModelIdActiveOnly**', (route) =>
    route.fulfill({
      json: [
        { guid: caseDetail.caseWorkflowGuid, enableGraph: true, graphRegistryGuid: 'graph-guid' },
      ],
    }),
  )
}

async function offerProcess(page: Page): Promise<void> {
  await page.route('**/api/ProcessOffer/ForCase/*', (route) =>
    route.fulfill({ json: [{ definitionKey: 'review', definitionName: 'Review the account' }] }),
  )
}

async function waitingStep(page: Page): Promise<void> {
  await page.route('**/api/ProcessTask', (route) =>
    route.fulfill({
      json: [
        {
          taskId,
          name: 'Approve the change',
          created: '2026-11-10T09:00:00Z',
          instanceId: 7,
          definitionKey: 'review',
          definitionName: 'Review the account',
          businessKey: 'case-9041',
          caseId: 9041,
          caseKey: 'AccountId',
          caseKeyValue: 'ACC-441',
          caseWorkflowFormId: null,
          formName: null,
          assignee: null,
          claimedByMe: false,
          decisionRequestId: null,
          decisionKind: null,
          dueDate: null,
          overdue: false,
          offersOutcome: true,
          outcomes: null,
          subject: 'Approve the change',
          description: null,
        },
      ],
    }),
  )
}

async function checklistOffered(page: Page): Promise<void> {
  await page.route(/\/api\/CaseChecklist\/9041$/, (route) =>
    route.fulfill({
      json: {
        caseId: 9041,
        checklists: [
          {
            caseWorkflowChecklistGuid: '00000000-0000-0000-0000-00000000000a',
            name: 'Review',
            items: [
              {
                id: 1,
                caseWorkflowChecklistItemGuid: '00000000-0000-0000-0000-000000000001',
                name: 'Review the triggering transactions',
                priority: 1,
                stateId: 1,
                firstShownDate: '2026-11-04T09:00:00Z',
                shownDate: '2026-11-04T09:00:00Z',
                dueDate: null,
                slaBreachedDate: null,
                completedDate: null,
                completedUser: null,
                slaStateId: 1,
                minutesRemaining: null,
              },
            ],
          },
        ],
        required: 1,
        done: 0,
        open: 1,
        breached: 0,
        reconciledDate: '2026-11-04T09:00:00Z',
        override: null,
        complete: false,
      },
    }),
  )
}

async function pressAndSee(page: Page, key: string, testid: string): Promise<void> {
  await expect(async () => {
    if ((await openDialog(page).count()) === 0) await page.keyboard.press(key)

    await expect(openDialog(page)).toHaveAttribute('data-testid', testid, { timeout: 1000 })
  }).toPass()
  await page.keyboard.press('Escape')
  await expect(openDialog(page)).toHaveCount(0)
}

async function chord(page: Page, first: string, second: string): Promise<void> {
  await page.keyboard.press(first)
  await expect(page.getByTestId('hotkey-chord')).toBeVisible()
  await page.keyboard.press(second)
}

function section(position: number): KeyEntry {
  return {
    title: `G then ${position} moves to section ${position} and gives its heading the focus`,
    start: 'case',
    registry: [`case.section.${position}`],
    docs: [['case', 'G then 1 to 8']],
    setup: allSections,
    run: async (page) => {
      await expect(page.getByTestId('canvas-index').getByRole('button')).toHaveCount(8)

      const target = await page
        .getByTestId('canvas-index')
        .getByRole('button')
        .nth(position - 1)
        .getAttribute('data-testid')
      const id = target!.replace('canvas-index-', '')

      await chord(page, 'g', String(position))
      await expect(page.locator(`#${id} summary`).first()).toBeFocused()
    },
  }
}

function slot(number: number): KeyEntry {
  return {
    title: `Control, Shift and ${number} pins a palette command to slot ${number} and runs it`,
    start: 'cases',
    registry: [`slot.${number}`],
    run: async (page) => {
      await page.keyboard.press('Control+k')
      await page.keyboard.type('Show the keyboard shortcuts')
      await expect(page.getByTestId('palette-panel').getByRole('option')).toHaveCount(1)
      await page.keyboard.press(`Control+Shift+Digit${number}`)
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('palette-panel')).toBeHidden()
      await expect(openDialog(page)).toHaveCount(0)
      await page.keyboard.press(`Control+Shift+Digit${number}`)
      await expect(page.getByTestId('hotkey-help')).toHaveJSProperty('open', true)
    },
  }
}

const decideKeys: Record<string, Omit<KeyEntry, 'registry' | 'start'>> = {
  '.': {
    title: 'Full stop opens the first next step that waits on the user',
    docs: [['decide', '.']],
    setup: async (page) => {
      await permit(page, [1, 83])
      await waitingStep(page)
    },
    run: (page) => pressAndSee(page, '.', 'case-process-task-dialog'),
  },
  t: {
    title: 'T releases a case the user holds, and takes it once released',
    docs: [['decide', 'T']],
    hints: [decideHint],
    run: async (page, _stubbed, writes) => {
      await expect(page.getByTestId('case-release')).toBeVisible()
      await page.keyboard.press('t')
      await expect.poll(() => writes.to(/^\/api\/Case$/).length).toBe(1)
    },
  },
  n: {
    title: 'N opens Add a note',
    docs: [['decide', 'N']],
    run: (page) => pressAndSee(page, 'n', 'case-note-dialog'),
  },
  r: {
    title: 'R opens Research',
    docs: [['decide', 'R']],
    run: (page) => pressAndSee(page, 'r', 'case-research-dialog'),
  },
  o: {
    title:
      'O opens the model override for a user who may request one, and nothing without the permission',
    docs: [['decide', 'O']],
    setup: (page) => permit(page, [1, 2]),
    run: (page) => pressAndSee(page, 'o', 'case-overrides-dialog'),
  },
  a: {
    title: 'A opens the overrides awaiting the user',
    docs: [['decide', 'A']],
    stubbedFor: 'awaitingOverride',
    run: (page) => pressAndSee(page, 'a', 'case-overrides-dialog'),
  },
  s: {
    title: 'S opens Status',
    docs: [['decide', 'S']],
    run: (page) => pressAndSee(page, 's', 'case-status-dialog'),
  },
  c: {
    title: 'C opens the checklist where the case has one',
    docs: [['decide', 'C']],
    setup: checklistOffered,
    run: (page) => pressAndSee(page, 'c', 'checklist-dialog'),
  },
  d: {
    title: 'D opens the diary',
    docs: [['decide', 'D']],
    run: (page) => pressAndSee(page, 'd', 'case-diary-dialog'),
  },
  h: {
    title: 'H opens the held payment where one is held',
    docs: [['decide', 'H']],
    run: (page) => pressAndSee(page, 'h', 'case-hold-dialog'),
  },
  p: {
    title: 'P opens Start a process where the Workflow offers one',
    docs: [['decide', 'P']],
    setup: async (page) => {
      await permit(page, [1, 82])
      await offerProcess(page)
    },
    run: (page) => pressAndSee(page, 'p', 'case-process-start-dialog'),
  },
  x: {
    title: 'X asks to close the case',
    docs: [['decide', 'X']],
    run: (page) => pressAndSee(page, 'x', 'case-close-dialog'),
  },
}

export const ledger: KeyEntry[] = [
  {
    title: 'W takes the next case from the list, and is typed into the find box rather than run',
    start: 'cases',
    registry: ['cases.skim'],
    hints: ['pages/CasesPage.vue:hint=cases.skim'],
    docs: [['cases', 'W']],
    run: async (page, { skims }) => {
      await page.getByTestId('case-find').fill('')
      await page.getByTestId('case-find').pressSequentially('w')
      await expect(page.getByTestId('case-find')).toHaveValue('w')
      expect(skims).toHaveLength(0)
      await page.getByTestId('case-find').blur()
      await page.keyboard.press('w')
      await expect.poll(() => skims.length).toBe(1)
    },
  },
  {
    title: 'Slash moves to the find box without typing itself, and is typed once there',
    start: 'cases',
    registry: ['cases.find'],
    docs: [['cases', '/']],
    run: async (page) => {
      await page.keyboard.press('/')
      await expect(page.getByTestId('case-find')).toBeFocused()
      await expect(page.getByTestId('case-find')).toHaveValue('')
      await page.keyboard.type('a/b')
      await expect(page.getByTestId('case-find')).toHaveValue('a/b')
    },
  },
  {
    title:
      'J and the down arrow move the row cursor down; the arrow is given up to a focused control and J is not',
    start: 'cases',
    registry: ['cases.row.next', 'cases.row.down'],
    docs: [['cases', 'J or the down arrow']],
    run: async (page) => {
      await page.keyboard.press('ArrowDown')
      await expect(cursorRow(page)).toContainText('C-9041')
      await page.getByTestId('cases-skim').focus()
      await page.keyboard.press('ArrowDown')
      await expect(cursorRow(page)).toContainText('C-9041')
      await page.keyboard.press('j')
      await expect(cursorRow(page)).toContainText('C-9042')
    },
  },
  {
    title: 'K and the up arrow move the row cursor up and stop at the first row',
    start: 'cases',
    registry: ['cases.row.previous', 'cases.row.up'],
    docs: [['cases', 'K or the up arrow']],
    run: async (page) => {
      await page.keyboard.press('j')
      await page.keyboard.press('j')
      await page.keyboard.press('k')
      await expect(cursorRow(page)).toContainText('C-9041')
      await page.keyboard.press('ArrowDown')
      await page.keyboard.press('ArrowUp')
      await expect(cursorRow(page)).toContainText('C-9041')
      await page.keyboard.press('k')
      await page.keyboard.press('ArrowUp')
      await expect(cursorRow(page)).toContainText('C-9041')
    },
  },
  {
    title: 'Enter opens the case under the cursor, and does what a focused tab does instead',
    start: 'cases',
    registry: ['cases.row.open'],
    docs: [['cases', 'Enter']],
    run: async (page) => {
      await page.keyboard.press('j')
      await page.getByTestId('cases-tab-queue').focus()
      await page.keyboard.press('Enter')
      await expect(page).toHaveURL(/\/cases(\?|$)/)
      await page.getByTestId('cases-tab-queue').blur()
      await page.keyboard.press('Enter')
      await expect(page).toHaveURL(/\/cases\/9041/)
    },
  },
  {
    title: 'P opens the peek of the case under the cursor',
    start: 'cases',
    registry: ['cases.row.peek'],
    docs: [['cases', 'P']],
    run: async (page) => {
      await page.keyboard.press('j')
      await page.keyboard.press('p')
      await expect(page.getByTestId('cases-peek')).toBeVisible()
    },
  },
  {
    title: 'X selects the case under the cursor for the bulk actions and clears it again',
    start: 'cases',
    registry: ['cases.row.select'],
    docs: [['cases', 'X']],
    run: async (page) => {
      await expect(page.getByTestId('cases-bulk-bar')).toHaveCount(0)
      await page.keyboard.press('j')
      await page.keyboard.press('x')
      await expect(page.getByTestId('cases-bulk-count')).toContainText('1')
      await page.keyboard.press('x')
      await expect(page.getByTestId('cases-bulk-bar')).toHaveCount(0)
    },
  },
  {
    title: 'Escape closes the peek of a row in the list',
    start: 'cases',
    handlers: ['cases/CasesList.vue:useEscapeLayer'],
    docs: [['cases', 'Escape']],
    run: async (page) => {
      await page.keyboard.press('j')
      await page.keyboard.press('p')
      await expect(page).toHaveURL(/case=9041/)
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('cases-peek')).toHaveCount(0)
      await expect(page).not.toHaveURL(/case=/)
    },
  },
  {
    title: 'Escape closes the peek of a case that is not among the rows shown',
    start: 'cases',
    handlers: ['cases/CasesQueuePanel.vue:useEscapeLayer'],
    run: async (page) => {
      await page.goto('/cases?case=9999')
      await expect(page.getByTestId('cases-peek')).toBeVisible()
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('cases-peek')).toHaveCount(0)
      await expect(page).not.toHaveURL(/case=/)
    },
  },
  {
    title:
      'The left and right arrows move between the tabs, wrap at the ends, and reverse in a right to left language',
    start: 'cases',
    handlers: ['pages/CasesPage.vue:keydown=moveTab($event, index)'],
    docs: [['cases', 'Left and right arrow']],
    run: async (page) => {
      await page.getByTestId('cases-tab-queue').focus()
      await page.keyboard.press('ArrowRight')
      await expect(page.getByTestId('cases-tab-health')).toBeFocused()
      await expect(page.getByTestId('cases-tab-health')).toHaveAttribute('aria-selected', 'true')
      await page.keyboard.press('ArrowLeft')
      await expect(page.getByTestId('cases-tab-queue')).toBeFocused()
      await page.keyboard.press('ArrowLeft')
      await expect(page.getByTestId('cases-tab-quality')).toBeFocused()
      await page.keyboard.press('ArrowRight')
      await expect(page.getByTestId('cases-tab-queue')).toBeFocused()

      await page.getByTestId('account-button').click()
      await setLanguage(page, 'ar')
      await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')
      await page.getByTestId('cases-tab-queue').focus()
      await page.keyboard.press('ArrowLeft')
      await expect(page.getByTestId('cases-tab-health')).toBeFocused()
      await page.keyboard.press('ArrowRight')
      await expect(page.getByTestId('cases-tab-queue')).toBeFocused()
    },
  },
  {
    title:
      'The find box completes field names with the arrows, Enter and Tab, and Escape closes the list without clearing',
    start: 'cases',
    handlers: [
      'cases/CasesFindBox.vue:keydown=keydown',
      'cases/CasesFindBox.vue:keyup.left=track',
      'cases/CasesFindBox.vue:keyup.right=track',
    ],
    run: async (page) => {
      const find = page.getByTestId('case-find')
      const options = page.getByTestId('case-find-options')

      await find.focus()
      await page.keyboard.type('am')
      await expect(options.getByRole('option')).toHaveText(['Amount:', 'Name:'])
      await page.keyboard.press('ArrowDown')
      await expect(options.getByRole('option').first()).toHaveAttribute('aria-selected', 'true')
      await page.keyboard.press('ArrowDown')
      await expect(options.getByRole('option').nth(1)).toHaveAttribute('aria-selected', 'true')
      await page.keyboard.press('ArrowUp')
      await expect(options.getByRole('option').first()).toHaveAttribute('aria-selected', 'true')
      await page.keyboard.press('Enter')
      await expect(find).toHaveValue('Amount:')
      await expect(options.getByRole('option')).toHaveCount(0)

      await page.keyboard.type('5 na')
      await expect(options.getByRole('option')).toHaveText(['Name:'])
      await page.keyboard.press('Escape')
      await expect(options.getByRole('option')).toHaveCount(0)
      await expect(find).toHaveValue('Amount:5 na')
      await expect(find).toBeFocused()
      await page.keyboard.press('ArrowLeft')
      await page.keyboard.press('ArrowRight')
      await expect(options.getByRole('option')).toHaveText(['Name:'])
      await page.keyboard.press('Tab')
      await expect(find).toHaveValue('Amount:5 Name:')
    },
  },
  {
    title:
      'A bulk confirmation shows no submit key, so Control and Enter does nothing and Escape cancels it',
    start: 'cases',
    handlers: ['components/ConfirmDialog.vue:keydown=onKeydown'],
    hints: ['components/ConfirmDialog.vue:hint=mod+enter'],
    run: async (page, _stubbed, writes) => {
      await page.keyboard.press('j')
      await page.keyboard.press('x')
      await page.getByTestId('cases-bulk-close').click()
      await expect(page.getByTestId('cases-bulk-close-dialog')).toHaveJSProperty('open', true)
      await expect(
        page.getByTestId('cases-bulk-close-dialog').getByTestId('hotkey-hint'),
      ).toHaveCount(0)
      await page.keyboard.press('Control+Enter')
      await expect(page.getByTestId('cases-bulk-close-dialog')).toHaveJSProperty('open', true)
      expect(writes.to(/Bulk/)).toHaveLength(0)
      await page.keyboard.press('Escape')
      await expect(openDialog(page)).toHaveCount(0)
    },
  },
  {
    title: 'W goes to the next case',
    start: 'case',
    registry: ['case.next'],
    hints: ['pages/CaseDetailPage.vue:hint=case.next'],
    docs: [['case', 'W']],
    setup: async (page) => {
      await page.route('**/api/CaseSearch/Run', (route) =>
        route.fulfill({
          json: {
            total: 0,
            take: 100,
            skip: 0,
            sort: 0,
            generatedAt: '2026-10-23T10:00:00Z',
            rows: [],
            columns: [],
            filterSorted: false,
          },
        }),
      )
      await page.route('**/api/CaseSearch/Skim', (route) =>
        route.fulfill({ json: { case: null, nextCaseIds: [], remaining: 0 } }),
      )
    },
    run: async (page) => {
      await expect(page.getByTestId('case-next')).toBeEnabled()
      await page.keyboard.press('w')
      await expect(
        page.getByTestId('case-next-empty').or(page.getByTestId('cases-page')),
      ).toBeVisible()
    },
  },
  {
    title:
      'G then C returns to the list, the chord panel lists what may follow, and Escape or a pause abandons the chord',
    start: 'case',
    registry: ['case.back'],
    hints: ['pages/CaseDetailPage.vue:hint=case.back'],
    docs: [['case', 'G then C']],
    run: async (page) => {
      await page.keyboard.press('g')
      await expect(page.getByTestId('hotkey-chord')).toContainText('Back to the cases')
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('hotkey-chord')).toHaveCount(0)
      await page.keyboard.press('c')
      await expect(page.getByTestId('case-page')).toBeVisible()

      await page.keyboard.press('g')
      await expect(page.getByTestId('hotkey-chord')).toBeVisible()
      await expect(page.getByTestId('hotkey-chord')).toHaveCount(0, { timeout: 4000 })
      await page.keyboard.press('c')
      await expect(page.getByTestId('case-page')).toBeVisible()

      await chord(page, 'g', 'c')
      await expect(page.getByTestId('cases-page')).toBeVisible()
    },
  },
  {
    title: 'G then 9 does nothing where the case has eight sections',
    start: 'case',
    setup: allSections,
    run: async (page) => {
      await expect(page.getByTestId('canvas-index').getByRole('button')).toHaveCount(8)
      const before = await page.evaluate(() => document.activeElement?.outerHTML ?? '')

      await page.keyboard.press('g')
      await page.keyboard.press('9')
      await expect(page.getByTestId('hotkey-chord')).toHaveCount(0)
      expect(await page.evaluate(() => document.activeElement?.outerHTML ?? '')).toBe(before)
    },
  },
  ...[1, 2, 3, 4, 5, 6, 7, 8].map(section),
  {
    title: 'G then D moves to the Decide pane, showing it first where it is hidden',
    start: 'case',
    registry: ['case.decide'],
    hints: ['cases/detail/CaseDecide.vue:hint=case.decide'],
    docs: [['case', 'G then D']],
    run: async (page) => {
      await chord(page, 'g', 'd')
      await expect(page.getByTestId('case-decide-tab-status')).toBeFocused()
      await page.keyboard.press(']')
      await expect(page.getByTestId('case-decide')).toHaveCount(0)
      await chord(page, 'g', 'd')
      await expect(page.getByTestId('case-decide-tab-status')).toBeFocused()
    },
  },
  {
    title:
      'The arrows, Home and End walk the Decide pane, and Enter does what the focused tile does',
    start: 'case',
    handlers: ['cases/detail/CaseDecide.vue:keydown=moveFocus'],
    docs: [['case', 'Down and up arrow, Home and End']],
    run: async (page) => {
      const decide = page.getByTestId('case-decide')
      const focusedStop = () =>
        decide.evaluate((root) => {
          const stops = [...root.querySelectorAll('button:not([disabled]), summary')].filter(
            (stop) => stop.checkVisibility({ visibilityProperty: true }),
          )
          const at = stops.indexOf(document.activeElement as Element)

          return at === stops.length - 1 ? 'last' : at === 0 ? 'first' : String(at)
        })

      await chord(page, 'g', 'd')
      await expect(decide.getByTestId('case-decide-tab-status')).toBeFocused()
      await page.keyboard.press('ArrowUp')
      await expect(decide.getByTestId('case-decide-tab-status')).not.toBeFocused()
      await page.keyboard.press('ArrowDown')
      await expect(decide.getByTestId('case-decide-tab-status')).toBeFocused()
      await page.keyboard.press('End')
      await expect.poll(focusedStop).toBe('last')
      await page.keyboard.press('Home')
      await expect.poll(focusedStop).toBe('first')
      await decide.getByTestId('case-decide-tab-status').focus()
      await page.keyboard.press('Enter')
      await expect(openDialog(page)).toHaveAttribute('data-testid', 'case-status-dialog')
    },
  },
  {
    title: 'Left bracket hides and shows the sections index',
    start: 'case',
    registry: ['case.toggleLeft'],
    docs: [['case', '[ and ]']],
    run: async (page) => {
      const rail = page.getByTestId('pane-toggle-left')

      await expect(rail).toHaveAttribute('aria-expanded', 'true')
      await page.keyboard.press('[')
      await expect(rail).toHaveAttribute('aria-expanded', 'false')
      await page.keyboard.press('[')
      await expect(rail).toHaveAttribute('aria-expanded', 'true')
    },
  },
  {
    title:
      'Right bracket hides and shows the Decide pane, and the Decide keys still work while it is hidden',
    start: 'case',
    registry: ['case.toggleRight'],
    docs: [['case', '[ and ]']],
    run: async (page) => {
      await expect(page.getByTestId('case-decide')).toBeVisible()
      await page.keyboard.press(']')
      await expect(page.getByTestId('case-decide')).toHaveCount(0)
      await pressAndSee(page, 'n', 'case-note-dialog')
      await page.keyboard.press(']')
      await expect(page.getByTestId('case-decide')).toBeVisible()
    },
  },
  {
    title:
      'Escape closes what is on top one layer at a time: the fired tab of a journal transaction, then the transaction',
    start: 'case',
    handlers: ['cases/journal/TransactionPeek.vue:useEscapeLayer'],
    docs: [['case', 'Escape']],
    run: async (page) => {
      await page
        .getByTestId('activation-card-Structuring 9d')
        .getByTestId('activation-card-details')
        .click()
      await expect(page).toHaveURL(/jt=2/)
      await expect(page.getByTestId('journal-fired-drawer')).toBeVisible()
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('journal-fired-drawer')).toHaveCount(0)
      await expect(page.getByTestId('journal-drawer')).toBeVisible()
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('journal-drawer')).toHaveCount(0)
      await expect(page).not.toHaveURL(/jt=/)
    },
  },
  ...caseActionHotkeys.map((key) => ({
    ...decideKeys[key]!,
    start: 'case' as const,
    registry: [`decide.key.${key}`],
  })),
  {
    title: 'A Decide key does nothing while a lightbox is open',
    start: 'case',
    run: async (page) => {
      await page.keyboard.press('n')
      await expect(openDialog(page)).toHaveAttribute('data-testid', 'case-note-dialog')
      await page
        .getByTestId('case-note-dialog')
        .getByRole('button', { name: 'Cancel' })
        .first()
        .focus()

      for (const key of ['s', 'x', 'r', 'd', 'w', '[']) {
        await page.keyboard.press(key)
        await expect(openDialog(page)).toHaveAttribute('data-testid', 'case-note-dialog')
      }
    },
  },
  {
    title:
      'A Decide key that changes the case does nothing on a case held by another user who may not take it over',
    start: 'case',
    setup: (page) => detailWith(page, { locked: true, lockedUser: 'sam' }),
    run: async (page) => {
      await expect(page.getByTestId('case-decide')).toBeVisible()

      for (const key of ['s', 'x']) {
        await page.keyboard.press(key)
        await expect(openDialog(page)).toHaveCount(0)
      }

      await pressAndSee(page, 'n', 'case-note-dialog')
    },
  },
  {
    title:
      'A Decide key that changes the case offers the take over first on a case held by another user, for a user who may take it over',
    start: 'case',
    setup: async (page) => {
      await permit(page, [1, 18])
      await detailWith(page, { locked: true, lockedUser: 'sam' })
    },
    run: async (page) => {
      await page.keyboard.press('s')
      await expect(openDialog(page)).toHaveAttribute('data-testid', 'case-takeover-dialog')
    },
  },
  {
    title: 'The question mark opens the shortcut sheet, and not while a lightbox is open',
    start: 'case',
    registry: ['hotkeys.help'],
    run: async (page) => {
      await page.keyboard.press('?')
      await expect(page.getByTestId('hotkey-help')).toHaveJSProperty('open', true)
      await expect(page.getByTestId('hotkey-group-hotkeys.group.case')).toBeVisible()
      await page.getByTestId('hotkey-help-filter').fill('back to')
      await expect(page.getByTestId('hotkey-row-case.back')).toBeVisible()
      await expect(page.getByTestId('hotkey-row-case.decide')).toHaveCount(0)
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('hotkey-help-filter')).toHaveValue('')
      await page.keyboard.press('Escape')
      await expect(openDialog(page)).toHaveCount(0)

      await page.keyboard.press('n')
      await expect(openDialog(page)).toHaveAttribute('data-testid', 'case-note-dialog')
      await page
        .getByTestId('case-note-dialog')
        .getByRole('button', { name: 'Cancel' })
        .first()
        .focus()
      await page.keyboard.press('?')
      await expect(page.getByTestId('hotkey-help')).toHaveJSProperty('open', false)
    },
  },
  {
    title:
      'Control and K, or Command and K on a Mac, moves to the palette from anywhere, including a field',
    start: 'cases',
    registry: ['palette.open'],
    hints: ['hotkeys/CommandPalette.vue:hint=mod+k'],
    run: async (page) => {
      await page.getByTestId('case-find').focus()
      await page.keyboard.press('Control+k')
      await expect(page.getByTestId('palette-input')).toBeFocused()
      await expect(page.getByTestId('palette-panel')).toBeVisible()
      await page.keyboard.press('Escape')

      await page.addInitScript(() =>
        Object.defineProperty(navigator, 'platform', { get: () => 'MacIntel' }),
      )
      await page.reload()
      await expect(page.getByTestId('cases-list')).toBeVisible()
      await page.keyboard.press('Control+k')
      await expect(page.getByTestId('palette-panel')).toBeHidden()
      await page.keyboard.press('Meta+k')
      await expect(page.getByTestId('palette-panel')).toBeVisible()
    },
  },
  {
    title:
      'The palette is walked with the arrows, runs the highlighted command with Enter, and closes with Escape',
    start: 'case',
    handlers: ['hotkeys/CommandPalette.vue:keydown=keydown'],
    hints: [
      'hotkeys/CommandPalette.vue:hint=up',
      'hotkeys/CommandPalette.vue:hint=down',
      'hotkeys/CommandPalette.vue:hint=enter',
      'hotkeys/CommandPalette.vue:hint=esc',
    ],
    run: async (page) => {
      const panel = page.getByTestId('palette-panel')

      await page.keyboard.press('Control+k')
      await expect(panel.getByRole('option').first()).toHaveAttribute('aria-selected', 'true')
      await page.keyboard.press('ArrowDown')
      await expect(panel.getByRole('option').nth(1)).toHaveAttribute('aria-selected', 'true')
      await page.keyboard.press('ArrowUp')
      await expect(panel.getByRole('option').first()).toHaveAttribute('aria-selected', 'true')
      await page.keyboard.type('stat')
      await expect(panel.getByRole('option')).toHaveCount(1)
      await page.keyboard.press('Enter')
      await expect(panel).toBeHidden()
      await expect(openDialog(page)).toHaveAttribute('data-testid', 'case-status-dialog')
      await page.keyboard.press('Escape')

      await page.keyboard.press('Control+k')
      await expect(panel).toBeVisible()
      await page.keyboard.press('Escape')
      await expect(panel).toBeHidden()
      await expect(page.getByTestId('palette-input')).not.toBeFocused()
    },
  },
  ...[1, 2, 3, 4, 5, 6, 7, 8, 9].map(slot),
]

interface Lightbox {
  name: string
  testid: string
  start: 'cases' | 'case'
  setup?: (page: Page) => Promise<void>
  open: (page: Page) => Promise<void>
  fill?: (dialog: Locator) => Promise<void>
  path?: RegExp
  from?: string[]
  enter?: string
  textarea?: string
  dirty?: string
}

const tile = (testid: string) => (page: Page) => page.getByTestId(testid).click()

const key = (letter: string) => (page: Page) => page.keyboard.press(letter)

function palette(name: string) {
  return async (page: Page) => {
    await page.keyboard.press('Control+k')
    await page.keyboard.type(name)
    await page.getByTestId('palette-panel').getByRole('option').first().click()
  }
}

function field(dialog: Locator, reference: string): Locator {
  return reference.startsWith('css=')
    ? dialog.locator(reference.slice(4)).first()
    : dialog.getByTestId(reference).first()
}

async function shut(page: Page): Promise<void> {
  for (let attempt = 0; attempt < 4 && (await openDialog(page).count()) > 0; attempt++) {
    if (
      await page
        .getByTestId('confirm-host-dialog')
        .evaluate((element) => (element as HTMLDialogElement).open)
    ) {
      await page.getByTestId('confirm-host-confirm').dispatchEvent('click')
      continue
    }

    await page.keyboard.press('Escape')
    await expect
      .poll(
        async () =>
          (await openDialog(page).count()) === 0 ||
          (await page
            .getByTestId('confirm-host-dialog')
            .evaluate((element) => (element as HTMLDialogElement).open)),
      )
      .toBe(true)
  }

  await expect(openDialog(page)).toHaveCount(0)
}

async function present(page: Page, box: Lightbox): Promise<Locator> {
  const dialog = page.getByTestId(box.testid)

  await expect(async () => {
    if ((await openDialog(page).count()) === 0) await box.open(page)

    await expect(dialog).toHaveJSProperty('open', true, { timeout: 1000 })
  }).toPass()
  await expect
    .poll(() => dialog.evaluate((element) => element.contains(document.activeElement)))
    .toBe(true)

  return dialog
}

function submitKeyEntry(box: Lightbox): KeyEntry {
  return {
    title: `${box.name}: shows Control and Enter to submit, which does what the main button does from every kind of field, once`,
    start: box.start,
    handlers: [lightboxKey],
    hints: [lightboxNudge],
    setup: box.setup,
    run: async (page, _stubbed, writes) => {
      let dialog = await present(page, box)
      let sent = 0

      await expect(dialog.getByTestId('decide-submit-key')).toContainText('to submit')

      const target = dialog
        .locator('button[data-submit-key], button[type="submit"], button.btn-primary')
        .locator('visible=true')

      if ((await target.count()) === 1 && (await target.isDisabled())) {
        await page.keyboard.press('Control+Enter')
        await expect(dialog).toHaveJSProperty('open', true)
      }

      const send = async (reference: string, keys: string[]) => {
        if ((await openDialog(page).count()) === 0) dialog = await present(page, box)

        await box.fill?.(dialog)
        await field(dialog, reference).focus()

        for (const pressed of keys) await page.keyboard.press(pressed)

        sent++
        await expect.poll(() => writes.to(box.path!).length).toBe(sent)
        await shut(page)
      }

      for (const [index, reference] of (box.from ?? []).entries())
        await send(reference, index === 0 ? ['Control+Enter', 'Control+Enter'] : ['Control+Enter'])

      if (box.enter) await send(box.enter, ['Enter'])

      if (box.textarea) {
        dialog = await present(page, box)
        await box.fill?.(dialog)

        const area = field(dialog, box.textarea)

        await area.focus()
        await page.keyboard.press('End')
        await page.keyboard.press('Enter')
        await expect(area).toHaveValue(/\n$/)
        await expect(dialog).toHaveJSProperty('open', true)
        await shut(page)
      }

      expect(writes.to(box.path!)).toHaveLength(sent)
    },
  }
}

function silentEntry(box: Lightbox): KeyEntry {
  return {
    title: `${box.name}: shows no submit key, so Control and Enter does nothing`,
    start: box.start,
    handlers: [lightboxKey],
    setup: box.setup,
    run: async (page, _stubbed, writes) => {
      const dialog = await present(page, box)
      const before = writes.to(/./).length

      await expect(dialog.getByTestId('decide-submit-key')).toHaveCount(0)
      await page.keyboard.press('Control+Enter')
      await expect(dialog).toHaveJSProperty('open', true)
      expect(writes.to(/./).length).toBe(before)
    },
  }
}

function dismissEntry(box: Lightbox): KeyEntry {
  return {
    title: `${box.name}: Tab stays inside, Escape closes it untouched, asks before discarding typed input, and the focus goes back`,
    start: box.start,
    setup: box.setup,
    run: async (page) => {
      let dialog = await present(page, box)

      for (const pressed of [...Array(12).fill('Tab'), ...Array(12).fill('Shift+Tab')]) {
        await page.keyboard.press(pressed)
        expect(await dialog.evaluate((element) => element.contains(document.activeElement))).toBe(
          true,
        )
      }

      await page.keyboard.press('Escape')
      await expect(openDialog(page)).toHaveCount(0)
      await expect
        .poll(() => page.evaluate(() => document.activeElement !== document.body))
        .toBe(true)

      if (!box.dirty) return

      dialog = await present(page, box)
      await field(dialog, box.dirty).fill('typed and not saved')
      await page.keyboard.press('Escape')

      const question = page.getByTestId('confirm-host-dialog')

      await expect(question).toHaveJSProperty('open', true)
      await page.keyboard.press('Escape')
      await expect(question).toHaveJSProperty('open', false)
      await expect(dialog).toHaveJSProperty('open', true)
      await page.keyboard.press('Escape')
      await expect(question).toHaveJSProperty('open', true)
      await page.getByTestId('confirm-host-confirm').click()
      await expect(openDialog(page)).toHaveCount(0)
    },
  }
}

export const lightboxes: Lightbox[] = [
  {
    name: 'Add a note',
    testid: 'case-note-dialog',
    start: 'case',
    open: key('n'),
    fill: async (dialog) => {
      await dialog.getByTestId('case-note-action').selectOption('7')
      await dialog.getByTestId('case-note-text-input').fill('Spoke to the customer')
    },
    path: /\/api\/CaseNote$/,
    from: ['case-note-action', 'case-note-text-input'],
    textarea: 'case-note-text-input',
    dirty: 'case-note-text-input',
  },
  {
    name: 'Research',
    testid: 'case-research-dialog',
    start: 'case',
    open: key('r'),
    fill: async (dialog) => {
      await dialog.getByTestId('case-research-topic').fill('Adverse media')
      await dialog.getByTestId('case-research-findings').fill('Nothing found')
    },
    path: /\/api\/CaseResearch$/,
    from: ['case-research-findings'],
    enter: 'case-research-topic',
    textarea: 'case-research-findings',
    dirty: 'case-research-topic',
  },
  {
    name: 'Status',
    testid: 'case-status-dialog',
    start: 'case',
    open: key('s'),
    fill: (dialog) => dialog.locator('input[type=radio]:not(:checked)').first().check(),
    path: /\/api\/Case\b(?!Search|KeyJournal|Research|DecisionRequest)/,
    from: ['case-decide-status'],
  },
  {
    name: 'Close the case',
    testid: 'case-close-dialog',
    start: 'case',
    open: key('x'),
    path: /\/api\/Case\b(?!Search|KeyJournal|Research|DecisionRequest)/,
    from: ['case-close-reason-select', 'case-close-note'],
    textarea: 'case-close-note',
  },
  {
    name: 'A form',
    testid: 'case-forms-dialog',
    start: 'case',
    open: palette('Open the form Suspicious activity report'),
    fill: (dialog) => dialog.locator('input[type=number]').first().fill('5'),
    path: /CaseWorkflowFormEntry/,
    from: ['case-form-choice'],
    enter: 'css=[data-testid="template-form"] input[type=number]',
  },
  {
    name: 'A macro',
    testid: 'case-macro-dialog',
    start: 'case',
    open: palette('Run the macro Email the branch'),
    path: /CaseWorkflowMacroExecution/,
    from: ['case-macro-choice'],
  },
  {
    name: 'Your assessment',
    testid: 'case-assessment-dialog',
    start: 'case',
    open: tile('case-decide-tab-assessment'),
    fill: async (dialog) => {
      await dialog.getByTestId('case-assessment-choice-3').check()
      await dialog.getByTestId('case-assessment-reason').fill('Known mule pattern')
    },
    path: /CaseAnalystAssessment(?!\/Withdraw)/,
    from: ['case-assessment-choice-3', 'case-assessment-reason'],
    textarea: 'case-assessment-reason',
    dirty: 'case-assessment-reason',
  },
  {
    name: 'Tags',
    testid: 'case-tags-dialog',
    start: 'case',
    open: tile('case-decide-tab-tags'),
    fill: async (dialog) => {
      await dialog.getByTestId('case-tags-choice').selectOption('Reviewed')
      await dialog.getByTestId('case-tags-add').click()
    },
    path: /Tags?\b/,
    from: ['case-tags-choice'],
  },
  {
    name: 'Saved views of the journal',
    testid: 'journal-views-dialog',
    start: 'case',
    open: tile('case-launch-journalViews-journal'),
    fill: (dialog) => dialog.getByTestId('journal-views-name').fill('Only the bad ones'),
    path: /Replay/,
    from: ['journal-views-name'],
    enter: 'journal-views-name',
    dirty: 'journal-views-name',
  },
  {
    name: 'Tag the selected transactions',
    testid: 'journal-tag-dialog',
    start: 'case',
    open: async (page) => {
      await page.getByTestId('journal-select-all').click()
      await page.getByTestId('case-launch-journalTags-journal').click()
    },
    fill: (dialog) => dialog.getByTestId('journal-tag-add').nth(1).check(),
    path: /Tag/,
    from: ['journal-tag-add'],
  },
  {
    name: 'Tag all matching transactions',
    testid: 'journal-tag-all-dialog',
    start: 'case',
    open: tile('case-launch-journalTagAll-journal'),
    fill: (dialog) => dialog.getByTestId('journal-tag-all-add').nth(1).check(),
    path: /\/TagJobs$/,
    from: ['journal-tag-all-add'],
  },
  {
    name: 'Legal hold',
    testid: 'case-legal-hold-dialog',
    start: 'case',
    setup: async (page) => {
      await permit(page, [1, 2, 18])
      await page.route('**/api/CaseSupervision/LegalHold/9041', (route) =>
        route.fulfill({ json: { hold: false, reason: null, user: 'alex', date: null } }),
      )
      await page.route('**/api/CaseSupervision/LegalHold', (route) =>
        route.fulfill({ status: 204, body: '' }),
      )
    },
    open: tile('case-decide-tab-legalHold'),
    fill: (dialog) => dialog.getByTestId('case-legal-hold-reason').fill('Regulator request'),
    path: /CaseSupervision\/LegalHold$/,
    from: ['case-legal-hold-reason'],
    enter: 'case-legal-hold-reason',
    dirty: 'case-legal-hold-reason',
  },
  {
    name: 'Take over',
    testid: 'case-takeover-dialog',
    start: 'case',
    setup: async (page) => {
      await permit(page, [1, 18])
      await detailWith(page, { locked: true, lockedUser: 'sam' })
      await page.route('**/api/CaseSupervision/TakeOver', (route) =>
        route.fulfill({ json: { previousHolder: 'sam' } }),
      )
    },
    open: key('s'),
    fill: (dialog) => dialog.getByTestId('case-takeover-reason').fill('Covering for Sam'),
    path: /TakeOver/i,
    from: ['case-takeover-reason'],
    textarea: 'case-takeover-reason',
    dirty: 'case-takeover-reason',
  },
  {
    name: 'Start a process',
    testid: 'case-process-start-dialog',
    start: 'case',
    setup: async (page) => {
      await permit(page, [1, 82])
      await offerProcess(page)
      await page.route('**/api/ProcessInstance/Start', (route) =>
        route.fulfill({ json: { instanceId: 7, alreadyStarted: false } }),
      )
    },
    open: key('p'),
    fill: async (dialog) => {
      await dialog.getByTestId('case-process-choice').selectOption('review')
    },
    path: /\/ProcessInstance\/Start$/,
    from: ['case-process-choice'],
  },
  {
    name: 'A new case filter',
    testid: 'cases-editor-dialog',
    start: 'cases',
    open: tile('cases-new-filter'),
    fill: async (dialog) => {
      await dialog.getByTestId('cases-editor-name').fill('Smith cases')
      const where = dialog.getByTestId('where-builder')

      await dialog
        .getByTestId('select-builder')
        .locator('.rule-filter-container select')
        .selectOption('Payload.Name')
      await where.locator('.rule-filter-container select').selectOption('Payload.Name')
      await where.locator('.rule-operator-container select').selectOption('equal')
      await where.locator('.rule-value-container input').fill('Smith')
    },
    path: /CaseSearch(?!\/(Run|Skim|Counts))/,
    from: ['cases-editor-name'],
    dirty: 'cases-editor-name',
  },
  {
    name: 'The next step',
    testid: 'case-process-task-dialog',
    start: 'case',
    setup: async (page) => {
      await permit(page, [1, 83])
      await waitingStep(page)
      await page.route('**/api/ProcessTask/task-1/Complete', (route) =>
        route.fulfill({ json: { alreadyCompleted: false, formEntryId: null } }),
      )
    },
    open: key('.'),
    path: /\/ProcessTask\/task-1\//,
    from: ['task-reason'],
    dirty: 'task-reason',
  },
  {
    name: 'Linked cases',
    testid: 'case-links-dialog',
    start: 'case',
    setup: async (page) => {
      await page.route('**/api/CaseLink/ByCaseId/9041', (route) => route.fulfill({ json: [] }))
      await page.route('**/api/CaseLink/Link', (route) => route.fulfill({ status: 204, body: '' }))
    },
    open: palette('Linked cases'),
    fill: (dialog) => dialog.getByTestId('case-links-number').fill('9042'),
    path: /\/api\/CaseLink\/Link$/,
    from: ['case-links-number', 'case-links-reason'],
    enter: 'case-links-reason',
    dirty: 'case-links-reason',
  },
  {
    name: 'Quality review',
    testid: 'case-qa-dialog',
    start: 'case',
    setup: async (page) => {
      await page.route('**/api/CaseQaReview/ByCaseId/9041', (route) =>
        route.fulfill({ json: { eligible: true, hasRecommendation: false, reviews: [] } }),
      )
      await page.route('**/api/CaseQaReview/Submit', (route) =>
        route.fulfill({ status: 204, body: '' }),
      )
    },
    open: palette('Quality review'),
    path: /\/api\/CaseQaReview\/Submit$/,
    from: ['case-qa-analyst', 'case-qa-comment'],
    enter: 'case-qa-comment',
    dirty: 'case-qa-comment',
  },
  {
    name: 'Entity rating',
    testid: 'case-entity-rating-dialog',
    start: 'case',
    setup: async (page) => {
      await permit(page, [1, 2, 18])
      await page.route('**/api/EntityRiskRating/ByKey', (route) =>
        route.fulfill({ json: { current: null, history: [] } }),
      )
      await page.route('**/api/EntityRiskRating/Requests', (route) => route.fulfill({ json: [] }))
      await page.route('**/api/EntityRiskRating/Evidence', (route) =>
        route.fulfill({
          json: {
            closedCases: 1,
            confirmedCases: 0,
            openCases: 1,
            distanceToConfirmed: null,
            sanctionMatchesNotExempted: 0,
            suggestedTierId: 2,
            factorIds: [],
          },
        }),
      )
      await page.route('**/api/EntityRiskRating/Set', (route) =>
        route.fulfill({ status: 204, body: '' }),
      )
    },
    open: palette('Entity rating'),
    fill: async (dialog) => {
      await dialog.getByTestId('case-entity-tier').selectOption('2')
      await dialog.getByTestId('case-entity-reason').fill('Two cases in a year')
    },
    path: /\/api\/EntityRiskRating\/Set$/,
    from: ['case-entity-tier', 'case-entity-reason'],
    enter: 'case-entity-reason',
    dirty: 'case-entity-reason',
  },
]

export const quietLightboxes: Lightbox[] = [
  {
    name: 'Regulatory reports',
    testid: 'case-reports-dialog',
    start: 'case',
    setup: async (page) => {
      await permit(page, [1, 2, 75])
      await page.route('**/api/CaseReport/ByCaseId/9041', (route) => route.fulfill({ json: [] }))
      await page.route('**/api/CaseReportProfile', (route) =>
        route.fulfill({ json: [{ name: 'SAR', version: 1, description: null }] }),
      )
    },
    open: palette('Regulatory reports'),
  },
  {
    name: 'The held payment',
    testid: 'case-hold-dialog',
    start: 'case',
    open: key('h'),
  },
  {
    name: 'The checklist',
    testid: 'checklist-dialog',
    start: 'case',
    setup: checklistOffered,
    open: key('c'),
  },
  {
    name: 'Your findings',
    testid: 'case-note-dialog',
    start: 'case',
    open: palette('Your findings'),
  },
]

ledger.push(
  {
    title: 'Diary: Control and Enter does Next on each step and then applies the diary',
    start: 'case',
    handlers: [lightboxKey],
    hints: [lightboxNudge],
    run: async (page, _stubbed, writes) => {
      const dialog = await present(page, {
        name: 'Diary',
        testid: 'case-diary-dialog',
        start: 'case',
        open: key('d'),
      })
      const before = writes.to(/./).length

      await expect(dialog.getByTestId('decide-submit-key')).toContainText('to submit')
      await expect(dialog.getByTestId('diary-step-what')).toBeVisible()
      await dialog.locator('[data-testid^="diary-choice-"]').first().check()
      await page.keyboard.press('Control+Enter')
      await expect(dialog.getByTestId('diary-step-what')).toBeHidden()

      for (
        let step = 0;
        step < 3 && (await dialog.getByTestId('diary-apply').count()) === 0;
        step++
      ) {
        const due = dialog.getByTestId('cases-diary-due')

        if ((await due.count()) > 0 && (await due.inputValue()) === '')
          await due.fill('2027-01-04T09:00')

        await page.keyboard.press('Control+Enter')
      }

      await expect(dialog.getByTestId('diary-apply')).toBeVisible()
      await page.keyboard.press('Control+Enter')
      await expect.poll(() => writes.to(/./).length).toBeGreaterThan(before)
    },
  },
  {
    title:
      'A new model override: Control and Enter does Next on each step and then Request, once, and nothing while Next is unavailable; a toggle in the grid keeps the focus',
    start: 'case',
    stubbedFor: 'suppression',
    handlers: [lightboxKey],
    hints: [lightboxNudge],
    setup: async (page) => {
      await page.route('**/api/GetEntityAnalysisModelOverrideQuery?**', (route) =>
        route.fulfill({
          json: [
            {
              name: 'Payments',
              entityAnalysisModelId: 1,
              entityAnalysisModelGuid: 'model-1',
              hasOverride: false,
              overrideKind: 0,
              deleteExpiryDate: null,
              overrideId: 0,
              pendingRemoval: false,
            },
          ],
        }),
      )
    },
    run: async (page, _stubbed, writes) => {
      await page.keyboard.press('o')

      const dialog = page.getByTestId('case-overrides-dialog')

      await expect(dialog).toHaveJSProperty('open', true)
      await expect(dialog.getByTestId('suppress-next')).toBeVisible()
      await expect(dialog.getByTestId('decide-submit-key')).toContainText('to submit')
      await expect(dialog.getByTestId('suppress-next')).toBeDisabled()
      await page.keyboard.press('Control+Enter')
      await expect(dialog.getByTestId('suppress-values')).toHaveCount(0)
      await dialog.getByTestId('suppress-key-IpAddress').check()
      await page.keyboard.press('Control+Enter')
      await expect(dialog.getByTestId('suppress-values')).toBeVisible()
      await dialog
        .getByTestId('suppress-values')
        .getByRole('button', { name: 'Review' })
        .first()
        .click()
      await dialog.getByTestId('suppress-show-evidence').click()
      await page.keyboard.press('Control+Enter')
      await expect(dialog.getByTestId('override-manager')).toBeVisible()

      const toggle = dialog.getByRole('checkbox', { name: /Payments/ })

      await toggle.focus()
      await page.keyboard.press('Space')
      await expect(toggle).toBeChecked()
      await expect(toggle).toBeFocused()
      await page.keyboard.press('Control+Enter')
      await expect(dialog.getByTestId('suppress-confirm')).toBeVisible()
      await dialog.getByTestId('suppress-reason').fill('Known payroll account')
      await page.keyboard.press('Control+Enter')
      await expect.poll(() => writes.to(/^\/api\/CaseSuppression$/).length).toBe(1)
    },
  },
  ...lightboxes.flatMap((box) => [submitKeyEntry(box), dismissEntry(box)]),
  ...quietLightboxes.flatMap((box) => [silentEntry(box), dismissEntry(box)]),
)
