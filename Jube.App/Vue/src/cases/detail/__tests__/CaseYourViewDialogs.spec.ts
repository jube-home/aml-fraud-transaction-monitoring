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

let assessment: object = { current: null, history: [] }
let tags: object[] = [{ id: 1, caseId: 9041, name: 'Mule' }]
let legalHold: object = { hold: false, reason: null, user: null, date: null }
let rating: object = { current: null, history: [] }
let proposals: object[] = []
let refuse = false

const evidence = {
  closedCases: 2,
  confirmedCases: 1,
  openCases: 1,
  distanceToConfirmed: null,
  sanctionMatchesNotExempted: 0,
  suggestedTierId: 3,
  factorIds: [1],
}

function reply(body: unknown): { status: number; body?: unknown } {
  return refuse ? { status: 400, body: { title: 'No' } } : { status: 200, body }
}

const routes: StubRoute[] = [
  [
    'GET',
    /^\/api\/CaseAnalystAssessment\/ByCaseId\/9041$/,
    () => ({ status: 200, body: assessment }),
  ],
  ['POST', /^\/api\/CaseAnalystAssessment\/Record$/, () => reply({})],
  ['POST', /^\/api\/CaseAnalystAssessment\/Withdraw$/, () => reply({})],
  ['GET', /^\/api\/CaseTag\/ByCaseId\/9041$/, () => ({ status: 200, body: tags })],
  [
    'GET',
    /^\/api\/CaseTag\/Choices\/9041$/,
    () => ({ status: 200, body: ['Mule', 'Victim', 'Reviewed'] }),
  ],
  [
    'POST',
    /^\/api\/CaseTag\/Merge$/,
    (call) =>
      reply((call.body as { tags: string[] }).tags.map((name, id) => ({ id, caseId: 9041, name }))),
  ],
  ['GET', /^\/api\/CaseSupervision\/LegalHold\/9041$/, () => ({ status: 200, body: legalHold })],
  ['POST', /^\/api\/CaseSupervision\/LegalHold$/, () => reply(null)],
  ['POST', /^\/api\/EntityRiskRating\/ByKey$/, () => ({ status: 200, body: rating })],
  ['POST', /^\/api\/EntityRiskRating\/Evidence$/, () => ({ status: 200, body: evidence })],
  ['GET', /^\/api\/EntityRiskRating\/Requests$/, () => ({ status: 200, body: proposals })],
  ['POST', /^\/api\/EntityRiskRating\/Set$/, () => reply({})],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  assessment = { current: null, history: [] }
  tags = [{ id: 1, caseId: 9041, name: 'Mule' }]
  legalHold = { hold: false, reason: null, user: null, date: null }
  rating = { current: null, history: [] }
  proposals = []
  refuse = false
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(
  options: { permissions?: number[]; detail?: Record<string, unknown>; url?: string } = {},
): Promise<Harness> {
  const mounted = await mountActions(
    {},
    {
      routes,
      permissions: options.permissions ?? [1, 18],
      detail: { ...keyed, ...options.detail },
      url: options.url,
    },
  )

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

async function choose(testid: string, value: string): Promise<void> {
  const field = harness!.byTestId(testid) as HTMLSelectElement

  field.value = value
  field.dispatchEvent(new Event('change', { bubbles: true }))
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

describe('Your view tiles', () => {
  it('draws a read-only tile with its state line for each card and no field in the pane', async () => {
    assessment = { current: { guid: 'g', likelihoodId: 3, reason: 'r', mine: true }, history: [] }
    legalHold = { hold: true, reason: 'Regulator', user: 'sam', date: null }
    rating = { current: { tierId: 3, reason: null }, history: [] }
    await mount()

    expect(tile('assessment')!.textContent).toContain('High')
    expect(tile('tags')!.textContent).toContain('1 tag')
    expect(tile('rating')!.textContent).toContain('High')
    expect(tile('legalHold')!.textContent).toContain('Under legal hold')
    expect(
      harness!.byTestId('case-decide-view-card')!.querySelectorAll('textarea, input, select'),
    ).toHaveLength(0)
  })

  it('names a missing assessment and an unrated key', async () => {
    await mount()

    expect(tile('assessment')!.textContent).toContain('No view recorded')
    expect(tile('rating')!.textContent).toContain('Not rated')
  })

  it('hides legal hold and entity rating without permission 18', async () => {
    await mount({ permissions: [1] })

    expect(tile('legalHold')).toBeNull()
    expect(tile('rating')).toBeNull()
    expect(tile('assessment')).not.toBeNull()
    expect(tile('tags')).not.toBeNull()
  })

  it('hides entity rating on a case without a key', async () => {
    await mount({ detail: { caseKey: null, caseKeyValue: null } })

    expect(tile('rating')).toBeNull()
  })

  it('disables entity rating with the reason when the case is closed or a change is waiting', async () => {
    await mount({ detail: { closedStatusId: 3 } })

    expect(tile('rating')!.disabled).toBe(true)
    expect(tile('rating')!.parentElement!.getAttribute('data-tip')).toBe('The case is closed.')

    harness!.unmount()
    stub!.restore()
    proposals = [{ stateId: 1, keyName: 'AccountId', keyValue: 'A-1' }]
    await mount()

    expect(tile('rating')!.disabled).toBe(true)
    expect(tile('rating')!.parentElement!.getAttribute('data-tip')).toBe(
      'Change waiting for approval',
    )
    expect(tile('rating')!.textContent).toContain('Change waiting for approval')
  })

  it('does not open a disabled entity rating from a deep link', async () => {
    await mount({ detail: { closedStatusId: 3 }, url: '/?action=rating' })

    expect(isOpen('case-entity-rating-dialog')).toBe(false)
  })
})

describe('Your assessment lightbox', () => {
  it('opens from the tile with the radio choices, the reason and the same test ids', async () => {
    await mount()
    tile('assessment')!.click()
    await harness!.settle()

    expect(isOpen('case-assessment-dialog')).toBe(true)

    const choices = [...harness!.root.querySelectorAll<HTMLInputElement>('input[type="radio"]')]

    expect(choices).toHaveLength(3)
    for (const choice of choices) {
      expect(choice.classList).toContain('join-item')
      expect(choice.className).not.toMatch(/(^|\s)(bg|text)-/)
      expect(choice.getAttribute('aria-label')).toBeTruthy()
    }
    expect((harness!.byTestId('case-assessment-save') as HTMLButtonElement).disabled).toBe(true)
  })

  it('opens from a deep link', async () => {
    await mount({ url: '/?action=assessment' })

    expect(isOpen('case-assessment-dialog')).toBe(true)
  })

  it('records, closes and ends on the new state line', async () => {
    await mount()
    tile('assessment')!.click()
    await harness!.settle()
    ;(harness!.byTestId('case-assessment-choice-3') as HTMLInputElement).click()
    await type('case-assessment-reason', 'Known mule pattern')
    await press('case-assessment-save')

    const post = stub!.calls.find((call) => call.path.endsWith('/Record'))

    expect(post?.body).toEqual({ caseId: 9041, likelihoodId: 3, reason: 'Known mule pattern' })

    assessment = { current: { guid: 'g', likelihoodId: 3, reason: 'x', mine: true }, history: [] }
    await refetch()

    expect(isOpen('case-assessment-dialog')).toBe(false)
    expect(tile('assessment')!.textContent).toContain('High')
  })

  it('stays open with what was typed and the problem line when the server refuses', async () => {
    await mount()
    tile('assessment')!.click()
    await harness!.settle()
    ;(harness!.byTestId('case-assessment-choice-1') as HTMLInputElement).click()
    await type('case-assessment-reason', 'Because')
    refuse = true
    await press('case-assessment-save')

    expect(isOpen('case-assessment-dialog')).toBe(true)
    expect(problem('case-assessment-dialog')).not.toBe('')
    expect((harness!.byTestId('case-assessment-reason') as HTMLTextAreaElement).value).toBe(
      'Because',
    )
  })

  it('withdraws an own view', async () => {
    assessment = { current: { guid: 'g1', likelihoodId: 2, reason: 'x', mine: true }, history: [] }
    await mount()
    tile('assessment')!.click()
    await harness!.settle()
    await press('case-assessment-withdraw')

    expect(stub!.calls.find((call) => call.path.endsWith('/Withdraw'))?.body).toEqual({
      guid: 'g1',
    })
    expect(isOpen('case-assessment-dialog')).toBe(false)
  })

  it('asks before discarding a draft and keeps it through a refresh', async () => {
    await mount()
    tile('assessment')!.click()
    await harness!.settle()

    const asked = ask()

    ;(harness!.byTestId('case-assessment-choice-2') as HTMLInputElement).click()
    await harness!.settle()
    assessment = { current: { guid: 'g', likelihoodId: 1, reason: 'x', mine: true }, history: [] }
    await refetch()
    escape('case-assessment-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect(isOpen('case-assessment-dialog')).toBe(true)
    expect((harness!.byTestId('case-assessment-choice-2') as HTMLInputElement).checked).toBe(true)
  })
})

describe('Tags lightbox', () => {
  it('opens from the tile and from a deep link', async () => {
    await mount()
    tile('tags')!.click()
    await harness!.settle()

    expect(isOpen('case-tags-dialog')).toBe(true)
    expect(harness!.byTestId('case-tag-Mule')).not.toBeNull()
    expect((harness!.byTestId('case-tags-save') as HTMLButtonElement).disabled).toBe(true)

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=tags' })

    expect(isOpen('case-tags-dialog')).toBe(true)
  })

  it('merges the whole list on save, closes and toasts', async () => {
    await mount()
    tile('tags')!.click()
    await harness!.settle()
    await choose('case-tags-choice', 'Reviewed')
    await press('case-tags-add')
    await press('case-tags-save')

    expect(stub!.calls.find((call) => call.path.endsWith('/Merge'))?.body).toEqual({
      caseId: 9041,
      tags: ['Mule', 'Reviewed'],
    })
    expect(isOpen('case-tags-dialog')).toBe(false)
  })

  it('removes a tag and refuses to save an unchanged list', async () => {
    await mount()
    tile('tags')!.click()
    await harness!.settle()
    await press('case-tag-remove-Mule')

    expect(harness!.byTestId('case-tags-empty')).not.toBeNull()
    expect((harness!.byTestId('case-tags-save') as HTMLButtonElement).disabled).toBe(false)
  })

  it('stays open with the problem line when the server refuses', async () => {
    await mount()
    tile('tags')!.click()
    await harness!.settle()
    await press('case-tag-remove-Mule')
    refuse = true
    await press('case-tags-save')

    expect(isOpen('case-tags-dialog')).toBe(true)
    expect(problem('case-tags-dialog')).not.toBe('')
    expect(harness!.byTestId('case-tags-empty')).not.toBeNull()
  })

  it('asks before discarding a changed list and keeps the draft through a refresh', async () => {
    await mount()
    tile('tags')!.click()
    await harness!.settle()

    const asked = ask()

    await choose('case-tags-choice', 'Victim')
    await press('case-tags-add')
    tags = [
      { id: 1, caseId: 9041, name: 'Mule' },
      { id: 2, caseId: 9041, name: 'Reviewed' },
    ]
    await refetch()

    expect(harness!.byTestId('case-tag-Victim')).not.toBeNull()

    escape('case-tags-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect(isOpen('case-tags-dialog')).toBe(true)
  })

  it('closes without asking when nothing changed', async () => {
    await mount()
    tile('tags')!.click()
    await harness!.settle()

    const asked = ask()

    escape('case-tags-dialog')
    await harness!.settle()

    expect(asked).not.toHaveBeenCalled()
  })
})

describe('Legal hold lightbox', () => {
  it('opens from the tile and from a deep link', async () => {
    await mount()
    tile('legalHold')!.click()
    await harness!.settle()

    expect(isOpen('case-legal-hold-dialog')).toBe(true)
    expect(harness!.byTestId('case-legal-hold-state')!.textContent).toContain(
      'Not under legal hold',
    )

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=legalHold' })

    expect(isOpen('case-legal-hold-dialog')).toBe(true)
  })

  it('needs a reason, places the hold and closes', async () => {
    await mount()
    tile('legalHold')!.click()
    await harness!.settle()

    expect((harness!.byTestId('case-legal-hold-place') as HTMLButtonElement).disabled).toBe(true)

    await type('case-legal-hold-reason', 'Regulator request')
    await press('case-legal-hold-place')

    expect(
      stub!.calls.find((call) => call.method === 'POST' && call.path.endsWith('/LegalHold'))?.body,
    ).toEqual({ caseId: 9041, hold: true, reason: 'Regulator request' })
    expect(isOpen('case-legal-hold-dialog')).toBe(false)
  })

  it('lifts a hold that is in place', async () => {
    legalHold = { hold: true, reason: 'Regulator request', user: 'sam', date: null }
    await mount()
    tile('legalHold')!.click()
    await harness!.settle()

    expect(harness!.byTestId('case-legal-hold-state')!.textContent).toContain('Regulator request')

    await press('case-legal-hold-lift')

    expect(
      stub!.calls.find((call) => call.method === 'POST' && call.path.endsWith('/LegalHold'))?.body,
    ).toEqual({ caseId: 9041, hold: false, reason: null })
    expect(isOpen('case-legal-hold-dialog')).toBe(false)
  })

  it('stays open with the problem line when the server refuses', async () => {
    await mount()
    tile('legalHold')!.click()
    await harness!.settle()
    await type('case-legal-hold-reason', 'Because')
    refuse = true
    await press('case-legal-hold-place')

    expect(isOpen('case-legal-hold-dialog')).toBe(true)
    expect(problem('case-legal-hold-dialog')).not.toBe('')
  })

  it('asks before discarding a typed reason and keeps it through a refresh', async () => {
    await mount()
    tile('legalHold')!.click()
    await harness!.settle()
    await type('case-legal-hold-reason', 'Because')

    const asked = ask()

    await refetch()
    escape('case-legal-hold-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect((harness!.byTestId('case-legal-hold-reason') as HTMLInputElement).value).toBe('Because')
  })
})

describe('Entity rating lightbox', () => {
  it('opens from the tile and from a deep link with the evidence', async () => {
    await mount()
    tile('rating')!.click()
    await harness!.settle()

    expect(isOpen('case-entity-rating-dialog')).toBe(true)
    expect(harness!.byTestId('case-entity-evidence')).not.toBeNull()
    expect((harness!.byTestId('case-entity-propose') as HTMLButtonElement).disabled).toBe(true)

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=rating' })

    expect(isOpen('case-entity-rating-dialog')).toBe(true)
  })

  it('proposes the tier with the reason and closes', async () => {
    await mount()
    tile('rating')!.click()
    await harness!.settle()
    await choose('case-entity-tier', '3')
    await type('case-entity-reason', 'Adverse media')
    await press('case-entity-propose')

    expect(stub!.calls.find((call) => call.path.endsWith('/Set'))?.body).toMatchObject({
      keyName: 'AccountId',
      keyValue: 'A-1',
      tierId: 3,
      reason: 'Adverse media',
    })
    expect(isOpen('case-entity-rating-dialog')).toBe(false)
  })

  it('stays open with the problem line when the server refuses', async () => {
    await mount()
    tile('rating')!.click()
    await harness!.settle()
    await type('case-entity-reason', 'Adverse media')
    refuse = true
    await press('case-entity-propose')

    expect(isOpen('case-entity-rating-dialog')).toBe(true)
    expect(problem('case-entity-rating-dialog')).not.toBe('')
  })

  it('shows why it cannot be sent when a change turns up waiting while it is open', async () => {
    await mount()
    tile('rating')!.click()
    await harness!.settle()
    await type('case-entity-reason', 'Adverse media')
    proposals = [{ stateId: 1, keyName: 'AccountId', keyValue: 'A-1' }]
    await refetch()

    expect(problem('case-entity-rating-dialog')).toContain('Change waiting for approval')
    expect((harness!.byTestId('case-entity-propose') as HTMLButtonElement).disabled).toBe(true)
    expect((harness!.byTestId('case-entity-reason') as HTMLInputElement).value).toBe(
      'Adverse media',
    )
  })

  it('asks before discarding a typed reason', async () => {
    await mount()
    tile('rating')!.click()
    await harness!.settle()
    await type('case-entity-reason', 'Adverse media')

    const asked = ask()

    escape('case-entity-rating-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect(isOpen('case-entity-rating-dialog')).toBe(true)
  })
})
