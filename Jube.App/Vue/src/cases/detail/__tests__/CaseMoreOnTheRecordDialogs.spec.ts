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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useConfirmStore } from '../../../stores/confirm'
import {
  installDialogStubs,
  type Harness,
  type StubRoute,
  type stubApi,
} from '../../checklist/__tests__/support'
import { mountActions } from './caseActionsSupport'

const keyed = { caseKey: 'AccountId', caseKeyValue: 'A-1' }
const guid = 'f0000000-0000-0000-0000-000000000001'
const other = 'f0000000-0000-0000-0000-000000000002'
const heldGuid = '33333333-3333-3333-3333-333333333333'
const otherHeld = '44444444-4444-4444-4444-444444444444'

function report(patch: Record<string, unknown> = {}): Record<string, unknown> {
  return {
    guid,
    caseId: 9041,
    profileName: 'STR',
    profileVersion: 1,
    reportCode: 'STR-1',
    stateId: 1,
    currentVersion: 1,
    fiuReference: null,
    createdUser: 'sam',
    createdDate: '2026-11-01T10:00:00Z',
    fieldsJson: '{"a":1}',
    versions: [],
    approvals: [],
    feedback: [],
    issues: [],
    ...patch,
  }
}

function held(entry: string, patch: Record<string, unknown> = {}): Record<string, unknown> {
  return {
    entityAnalysisModelInstanceEntryGuid: entry,
    entryKeyValue: null,
    referenceDate: null,
    stateId: 1,
    rangeName: 'High',
    rangeMinimum: 1,
    rangeMaximum: 2,
    elevation: 1,
    stampedDate: '2026-11-01T10:00:00Z',
    deadlineDate: null,
    decision: null,
    legs: [],
    releaseHookName: 'hook',
    refuseCallsHook: false,
    ...patch,
  }
}

let links: object[] = []
let reports: object[] = []
let holds: object[] = []
let refuse = false
let closeRefusal = false

function reply(body: unknown): { status: number; body?: unknown } {
  return refuse ? { status: 400, body: { title: 'No' } } : { status: 200, body }
}

const routes: StubRoute[] = [
  ['GET', /^\/api\/CaseLink\/ByCaseId\/9041$/, () => ({ status: 200, body: links })],
  ['POST', /^\/api\/CaseLink\/Link$/, () => reply(null)],
  ['GET', /^\/api\/CaseReport\/ByCaseId\/9041$/, () => ({ status: 200, body: reports })],
  [
    'GET',
    /^\/api\/CaseReportProfile$/,
    () => ({ status: 200, body: [{ name: 'STR', version: 1, description: null }] }),
  ],
  ['POST', /^\/api\/CaseReport\/Save$/, () => reply(report())],
  ['POST', /^\/api\/CaseReport\/Approve$/, () => reply(report({ stateId: 4 }))],
  ['POST', /^\/api\/CaseReport\/Reject$/, () => reply(report({ stateId: 7 }))],
  ['GET', /^\/api\/CaseHold\/ByCaseId\/9041$/, () => ({ status: 200, body: holds })],
  [
    'PUT',
    /^\/api\/Case$/,
    () =>
      closeRefusal
        ? { status: 409, body: { message: 'The case cannot be closed yet.' } }
        : { status: 200, body: {} },
  ],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  links = []
  reports = []
  holds = []
  refuse = false
  closeRefusal = false
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(
  options: {
    permissions?: number[]
    detail?: Record<string, unknown>
    url?: string
    props?: Record<string, unknown>
  } = {},
): Promise<Harness> {
  const mounted = await mountActions(options.props ?? {}, {
    routes,
    permissions: options.permissions ?? [1, 18, 68, 75, 76],
    detail: { ...keyed, ...options.detail },
    url: options.url,
  })

  harness = mounted.harness
  stub = mounted.stub
  await harness.settle()
  await harness.settle()

  return harness
}

function isOpen(testid: string): boolean {
  return harness!.byTestId(testid)?.hasAttribute('open') ?? false
}

function tile(id: string): HTMLButtonElement | null {
  return harness!.byTestId(`case-decide-tab-${id}`) as HTMLButtonElement | null
}

async function type(testid: string, value: string): Promise<void> {
  const field = harness!.byTestId(testid) as HTMLInputElement | HTMLTextAreaElement

  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

async function press(testid: string): Promise<void> {
  ;(harness!.byTestId(testid) as HTMLButtonElement).click()
  await harness!.settle()
}

async function refetch(): Promise<void> {
  await harness!.client.invalidateQueries()
  await harness!.settle()
}

function escape(testid: string): void {
  harness!
    .byTestId(testid)!
    .dispatchEvent(new Event('cancel', { bubbles: false, cancelable: true }))
}

function ask(): ReturnType<typeof vi.spyOn> {
  return vi.spyOn(useConfirmStore(harness!.pinia), 'ask').mockResolvedValue(false)
}

function problem(testid: string): string {
  return harness!.byTestId(testid)!.querySelector('[role="alert"]')?.textContent ?? ''
}

function posted(suffix: string): unknown {
  return stub!.calls.find((call) => call.path.endsWith(suffix))?.body
}

async function openClose(): Promise<void> {
  harness!.byTestId('case-close')!.click()
  await harness!.settle()
}

describe('Close lightbox', () => {
  it('opens from the tile on the shared shell and from a deep link, with the same test ids', async () => {
    await mount()
    await openClose()

    expect(isOpen('case-close-dialog')).toBe(true)
    expect(harness!.byTestId('case-close-dialog-subtitle')).not.toBeNull()
    expect(harness!.byTestId('case-close-reason-select')).not.toBeNull()
    expect(harness!.byTestId('case-close-note')).not.toBeNull()
    expect(harness!.byTestId('case-close-cancel')).not.toBeNull()
    expect((harness!.byTestId('case-close-confirm') as HTMLButtonElement).disabled).toBe(false)

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=close' })

    expect(isOpen('case-close-dialog')).toBe(true)
  })

  it('sends the reason and the trimmed note, then closes the lightbox', async () => {
    await mount()
    await openClose()

    const select = harness!.byTestId('case-close-reason-select') as HTMLSelectElement

    select.value = '4'
    select.dispatchEvent(new Event('change', { bubbles: true }))
    await type('case-close-note', '  Nothing found  ')
    await press('case-close-confirm')

    expect(posted('/api/Case')).toMatchObject({
      closedStatusId: 3,
      closedReasonId: 4,
      closedReasonNote: 'Nothing found',
    })
    expect(isOpen('case-close-dialog')).toBe(false)
  })

  it('closes from Ctrl+Enter', async () => {
    await mount()
    await openClose()
    harness!.byTestId('case-close-dialog')!.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: 'Enter',
        ctrlKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )
    await harness!.settle()

    expect(posted('/api/Case')).toMatchObject({ closedStatusId: 3 })
  })

  it('stays open with what was typed and the problem line when the server refuses', async () => {
    await mount()
    await openClose()
    await type('case-close-note', 'Because')
    closeRefusal = true
    await press('case-close-confirm')

    expect(isOpen('case-close-dialog')).toBe(true)
    expect(problem('case-close-dialog')).toContain('The case cannot be closed yet.')
    expect((harness!.byTestId('case-close-note') as HTMLTextAreaElement).value).toBe('Because')
  })

  it('asks before discarding a typed note, keeps it through a refresh and forgets it on Cancel', async () => {
    await mount()
    await openClose()

    const asked = ask()

    await type('case-close-note', 'Draft')
    await refetch()
    escape('case-close-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect(isOpen('case-close-dialog')).toBe(true)
    expect((harness!.byTestId('case-close-note') as HTMLTextAreaElement).value).toBe('Draft')

    await press('case-close-cancel')
    expect(asked).toHaveBeenCalledTimes(2)
    expect(isOpen('case-close-dialog')).toBe(true)

    asked.mockResolvedValue(true)
    await press('case-close-cancel')
    expect(isOpen('case-close-dialog')).toBe(false)

    await openClose()
    expect((harness!.byTestId('case-close-note') as HTMLTextAreaElement).value).toBe('')
  })

  it('closes without asking when nothing was typed', async () => {
    await mount()
    await openClose()

    const asked = ask()

    escape('case-close-dialog')
    await harness!.settle()

    expect(asked).not.toHaveBeenCalled()
  })

  it('does not open for a closed case', async () => {
    await mount({ detail: { closedStatusId: 3 } })

    expect(harness!.byTestId('case-close')).toBeNull()
    expect(isOpen('case-close-dialog')).toBe(false)
  })
})

describe('Linked cases lightbox', () => {
  it('states the count on the tile and opens from the tile and from a deep link', async () => {
    links = [
      {
        otherCaseId: 12,
        caseKey: 'AccountId',
        caseKeyValue: 'ACC-12',
        closedStatusId: 1,
        reason: null,
        createdUser: 'a',
        createdDate: '2026-11-01T10:00:00Z',
      },
    ]
    await mount()

    expect(tile('links')!.textContent).toContain('1 linked case')

    tile('links')!.click()
    await harness!.settle()

    expect(isOpen('case-links-dialog')).toBe(true)
    expect(harness!.byTestId('case-link-12')).not.toBeNull()

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=links' })

    expect(isOpen('case-links-dialog')).toBe(true)
  })

  it('links, closes and ends on the new state line', async () => {
    await mount()
    tile('links')!.click()
    await harness!.settle()
    await type('case-links-number', 'C-12')
    await type('case-links-reason', 'same scam')
    links = [
      {
        otherCaseId: 12,
        caseKey: null,
        caseKeyValue: null,
        closedStatusId: 1,
        reason: 'same scam',
        createdUser: 'a',
        createdDate: '2026-11-01T10:00:00Z',
      },
    ]
    await press('case-links-add')

    expect(posted('/api/CaseLink/Link')).toEqual({
      caseId: 9041,
      otherCaseId: 12,
      reason: 'same scam',
    })
    expect(isOpen('case-links-dialog')).toBe(false)
    expect(tile('links')!.textContent).toContain('1 linked case')
  })

  it('stays open with the typed number and the problem line when refused', async () => {
    await mount()
    tile('links')!.click()
    await harness!.settle()
    await type('case-links-number', '12')
    refuse = true
    await press('case-links-add')

    expect(isOpen('case-links-dialog')).toBe(true)
    expect(problem('case-links-dialog')).not.toBe('')
    expect((harness!.byTestId('case-links-number') as HTMLInputElement).value).toBe('12')
  })

  it('asks before discarding a typed number and keeps it through a refresh', async () => {
    await mount()
    tile('links')!.click()
    await harness!.settle()

    const asked = ask()

    await type('case-links-number', '12')
    await refetch()
    escape('case-links-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect((harness!.byTestId('case-links-number') as HTMLInputElement).value).toBe('12')
  })
})

describe('Regulatory reports lightbox', () => {
  it('is hidden without a report permission and shown with one', async () => {
    await mount({ permissions: [1] })

    expect(tile('reports')).toBeNull()

    harness!.unmount()
    stub!.restore()
    await mount({ permissions: [1, 77] })

    expect(tile('reports')).not.toBeNull()
  })

  it('states the reports and those awaiting approval on the tile', async () => {
    reports = [report({ stateId: 3 }), report({ guid: other, stateId: 1 })]
    await mount()

    expect(tile('reports')!.textContent).toContain('1 awaiting approval')
  })

  it('opens from the tile and from a deep link, the referenced report first', async () => {
    reports = [report({ guid: other, reportCode: 'STR-2' }), report()]
    await mount()
    tile('reports')!.click()
    await harness!.settle()

    expect(isOpen('case-reports-dialog')).toBe(true)

    harness!.unmount()
    stub!.restore()
    await mount({ url: `/?action=reports&ref=${guid}` })

    expect(isOpen('case-reports-dialog')).toBe(true)

    const first = harness!
      .byTestId('case-reports-dialog')!
      .querySelector('[data-testid^="case-report-f"]')

    expect(first?.getAttribute('data-testid')).toBe(`case-report-${guid}`)
  })

  it('does not open for a reference that does not exist', async () => {
    reports = [report()]
    await mount({ url: `/?action=reports&ref=${other}` })

    expect(isOpen('case-reports-dialog')).toBe(false)
  })

  it('saves the fields and stays open on its list', async () => {
    reports = [report()]
    await mount()
    tile('reports')!.click()
    await harness!.settle()
    await type(`case-report-fields-${guid}`, '{"a":2}')
    await press(`case-report-save-${guid}`)

    expect(posted('/api/CaseReport/Save')).toEqual({ guid, fieldsJson: '{"a":2}' })
    expect(isOpen('case-reports-dialog')).toBe(true)
  })

  it('keeps typed fields through a refresh and asks before discarding them', async () => {
    reports = [report()]
    await mount()
    tile('reports')!.click()
    await harness!.settle()

    const asked = ask()

    await type(`case-report-fields-${guid}`, '{"a":3}')
    reports = [report({ fieldsJson: '{"a":9}' })]
    await refetch()

    expect((harness!.byTestId(`case-report-fields-${guid}`) as HTMLTextAreaElement).value).toBe(
      '{"a":3}',
    )

    escape('case-reports-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect(isOpen('case-reports-dialog')).toBe(true)
  })

  it('stays open with the problem line when the server refuses', async () => {
    reports = [report()]
    await mount()
    tile('reports')!.click()
    await harness!.settle()
    await type(`case-report-fields-${guid}`, '{"a":2}')
    refuse = true
    await press(`case-report-save-${guid}`)

    expect(isOpen('case-reports-dialog')).toBe(true)
    expect(problem('case-reports-dialog')).not.toBe('')
    expect((harness!.byTestId(`case-report-fields-${guid}`) as HTMLTextAreaElement).value).toBe(
      '{"a":2}',
    )
  })

  it('draws the shared Decision card for an approver and approves with the note', async () => {
    reports = [report({ stateId: 3 })]
    await mount()
    tile('reports')!.click()
    await harness!.settle()
    await type(`case-report-note-${guid}`, 'Looks right')
    await press(`case-report-approve-${guid}`)

    expect(posted('/api/CaseReport/Approve')).toEqual({ guid, note: 'Looks right' })
    expect(isOpen('case-reports-dialog')).toBe(true)
  })

  it('closes after a decision when opened on one report by a deep link', async () => {
    reports = [report({ stateId: 3 })]
    await mount({ url: `/?action=reports&ref=${guid}` })
    await press(`case-report-approve-${guid}`)

    expect(isOpen('case-reports-dialog')).toBe(false)
  })

  it('refuses to reject without a note on the problem line and sends nothing', async () => {
    reports = [report({ stateId: 3 })]
    await mount()
    tile('reports')!.click()
    await harness!.settle()
    await press(`case-report-reject-${guid}`)

    expect(problem('case-reports-dialog')).toContain('note is required')
    expect(posted('/api/CaseReport/Reject')).toBeUndefined()

    await type(`case-report-note-${guid}`, 'Wrong profile')
    await press(`case-report-reject-${guid}`)

    expect(posted('/api/CaseReport/Reject')).toEqual({ guid, note: 'Wrong profile' })
  })

  it('draws no Decision card without the approval permission and no editor without 75', async () => {
    reports = [report({ stateId: 3 }), report({ guid: other, stateId: 1 })]
    await mount({ permissions: [1, 77] })
    tile('reports')!.click()
    await harness!.settle()

    expect(harness!.byTestId(`case-report-approve-${guid}`)).toBeNull()
    expect(harness!.byTestId(`case-report-fields-${other}`)).toBeNull()
    expect(harness!.byTestId('case-report-start')).toBeNull()
  })
})

describe('Held payment lightbox', () => {
  it('opens from the tile and from the launcher beside the payment with the same lightbox', async () => {
    holds = [held(otherHeld), held(heldGuid)]
    await mount({
      props: { launcher: 'hold', launcherArgs: { guid: heldGuid }, density: 'button' },
    })

    const launcher = harness!.byTestId('case-launch-hold-test') as HTMLButtonElement

    expect(launcher).not.toBeNull()
    launcher.click()
    await harness!.settle()

    expect(isOpen('case-hold-dialog')).toBe(true)

    const rows = [
      ...harness!.byTestId('case-hold-dialog')!.querySelectorAll('li[data-testid^="case-hold-"]'),
    ]

    expect(rows[0]!.getAttribute('data-testid')).toBe(`case-hold-${heldGuid}`)

    harness!.unmount()
    stub!.restore()
    await mount()
    tile('hold')!.click()
    await harness!.settle()

    expect(isOpen('case-hold-dialog')).toBe(true)
  })

  it('opens from a deep link on that payment and ignores a payment that is not there', async () => {
    holds = [held(otherHeld), held(heldGuid)]
    await mount({ url: `/?action=hold&ref=${heldGuid}` })

    expect(isOpen('case-hold-dialog')).toBe(true)

    const first = harness!
      .byTestId('case-hold-dialog')!
      .querySelector('li[data-testid^="case-hold-"]')

    expect(first?.getAttribute('data-testid')).toBe(`case-hold-${heldGuid}`)

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=hold&ref=99999999-9999-9999-9999-999999999999' })

    expect(isOpen('case-hold-dialog')).toBe(false)
  })

  it('offers nothing when no payment is held', async () => {
    await mount()

    expect(tile('hold')).toBeNull()
  })
})
