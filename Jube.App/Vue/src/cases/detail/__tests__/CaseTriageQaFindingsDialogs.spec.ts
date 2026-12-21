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

const pendingRun = {
  guid: 'run-1',
  recommendedOutcomeId: 1,
  rationale: 'Three deposits just under the limit.',
  evidence: ['Deposit of 9,800 at 09:14'],
  stateId: 1,
  overrideReason: null,
  decidedUser: null,
  decidedDate: null,
  createdDate: '2026-12-01T09:00:00Z',
  modelName: 'triage-1',
}

const ownNote = (id: number, isFinding: boolean) => ({
  id,
  caseId: 9041,
  createdDate: '2026-12-01T09:00:00Z',
  createdUser: 'alex',
  note: `Own note ${id}`,
  action: null,
  priority: null,
  sourceId: 1,
  kindId: 1,
  isFinding,
})

let runs: object[] = []
let qa: object = { eligible: false, hasRecommendation: false, reviews: [] }
let notes: object[] = []
let refuse = false

function reply(body: unknown): { status: number; body?: unknown } {
  return refuse ? { status: 400, body: { title: 'No' } } : { status: 200, body }
}

const routes: StubRoute[] = [
  ['GET', /^\/api\/CaseAgentRun\/ByCaseId\/9041$/, () => ({ status: 200, body: runs })],
  ['POST', /^\/api\/CaseAgentRun\/Decide$/, () => reply({})],
  ['GET', /^\/api\/CaseQaReview\/ByCaseId\/9041$/, () => ({ status: 200, body: qa })],
  ['POST', /^\/api\/CaseQaReview\/Submit$/, () => reply({})],
  ['GET', /^\/api\/GetCaseNoteByCaseKeyValueQuery/, () => ({ status: 200, body: notes })],
  ['POST', /^\/api\/CaseNote\/Finding$/, () => reply({})],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  runs = []
  qa = { eligible: false, hasRecommendation: false, reviews: [] }
  notes = []
  refuse = false
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(options: { url?: string } = {}): Promise<Harness> {
  const mounted = await mountActions(
    {},
    { routes, permissions: [1], detail: { ...keyed }, url: options.url },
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

async function open(id: string): Promise<void> {
  tile(id)!.click()
  await harness!.settle()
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

function posted(suffix: string): unknown {
  return stub!.calls.find((call) => call.method === 'POST' && call.path.endsWith(suffix))?.body
}

describe('Triage, quality review and findings tiles', () => {
  it('draws a read-only tile with its state line and no field in the pane', async () => {
    runs = [pendingRun]
    qa = { eligible: true, hasRecommendation: true, reviews: [] }
    notes = [ownNote(1, true), ownNote(2, false)]
    await mount()

    expect(tile('triage')!.textContent).toContain('Recommends: confirmed, not decided')
    expect(tile('qa')!.textContent).toContain('Awaiting your review')
    expect(tile('findings')!.textContent).toContain('1 finding')
    expect(
      harness!.byTestId('case-decide-view-card')!.querySelectorAll('textarea, input, select'),
    ).toHaveLength(0)
  })

  it('states a decided recommendation', async () => {
    runs = [{ ...pendingRun, stateId: 2, decidedUser: 'sam' }]
    await mount()

    expect(tile('triage')!.textContent).toContain('Accepted')
  })

  it('hides triage without a run and quality review when not eligible and unreviewed', async () => {
    await mount()

    expect(tile('triage')).toBeNull()
    expect(tile('qa')).toBeNull()
    expect(tile('findings')).not.toBeNull()
  })

  it('keeps quality review for a reviewed case that is no longer eligible', async () => {
    qa = {
      eligible: false,
      hasRecommendation: false,
      reviews: [
        {
          caseId: 9041,
          analystVerdictId: 1,
          agentVerdictId: null,
          comment: null,
          reviewerUser: 'sam',
          createdDate: 'x',
        },
      ],
    }
    await mount()

    expect(tile('qa')!.textContent).toContain('1 review')
  })
})

describe('Triage recommendation lightbox', () => {
  it('opens from the tile and from a deep link', async () => {
    runs = [pendingRun]
    await mount()
    await open('triage')

    expect(isOpen('case-triage-dialog')).toBe(true)
    expect(harness!.byTestId('case-agent-outcome')!.textContent).toBe('Recommends: confirmed')
    expect(harness!.byTestId('case-agent-rationale')!.textContent).toContain('Three deposits')

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=triage' })

    expect(isOpen('case-triage-dialog')).toBe(true)
  })

  it('does not open from a deep link when there is no recommendation', async () => {
    await mount({ url: '/?action=triage' })

    expect(isOpen('case-triage-dialog')).toBe(false)
  })

  it('accepts, then opens Close with the note filled in', async () => {
    runs = [pendingRun]
    await mount()
    await open('triage')
    await press('case-agent-accept')

    expect(posted('/Decide')).toEqual({ guid: 'run-1', accept: true, reason: null })
    expect(isOpen('case-triage-dialog')).toBe(false)
    expect((harness!.byTestId('case-close-note') as HTMLTextAreaElement).value).toContain(
      'Triage recommendation accepted (confirmed)',
    )
  })

  it('overrides with a reason and closes', async () => {
    runs = [pendingRun]
    await mount()
    await open('triage')
    await press('case-agent-override')

    expect((harness!.byTestId('case-agent-confirm-override') as HTMLButtonElement).disabled).toBe(
      true,
    )

    await type('case-agent-reason', '   ')

    expect((harness!.byTestId('case-agent-confirm-override') as HTMLButtonElement).disabled).toBe(
      true,
    )

    await type('case-agent-reason', 'Known customer')
    await press('case-agent-confirm-override')

    expect(posted('/Decide')).toEqual({ guid: 'run-1', accept: false, reason: 'Known customer' })
    expect(isOpen('case-triage-dialog')).toBe(false)
  })

  it('stays open with the reason and the problem line when the server refuses', async () => {
    runs = [pendingRun]
    await mount()
    await open('triage')
    await press('case-agent-override')
    await type('case-agent-reason', 'Known customer')
    refuse = true
    await press('case-agent-confirm-override')

    expect(isOpen('case-triage-dialog')).toBe(true)
    expect(problem('case-triage-dialog')).not.toBe('')
    expect((harness!.byTestId('case-agent-reason') as HTMLInputElement).value).toBe(
      'Known customer',
    )
  })

  it('offers only Done on a recommendation that is already decided', async () => {
    runs = [{ ...pendingRun, stateId: 3, decidedUser: 'sam', overrideReason: 'Known' }]
    await mount()
    await open('triage')

    expect(harness!.byTestId('case-agent-overridden')!.textContent).toContain('Known')
    expect(harness!.byTestId('case-agent-accept')).toBeNull()
    expect(harness!.byTestId('case-agent-override')).toBeNull()
  })

  it('asks before discarding a typed reason and keeps it through a refresh', async () => {
    runs = [pendingRun]
    await mount()
    await open('triage')
    await press('case-agent-override')
    await type('case-agent-reason', 'Known customer')

    const asked = ask()

    runs = [{ ...pendingRun, rationale: 'Changed while open.' }]
    await refetch()
    escape('case-triage-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect(isOpen('case-triage-dialog')).toBe(true)
    expect((harness!.byTestId('case-agent-reason') as HTMLInputElement).value).toBe(
      'Known customer',
    )
  })
})

describe('Quality review lightbox', () => {
  it('opens from the tile and from a deep link', async () => {
    qa = { eligible: true, hasRecommendation: false, reviews: [] }
    await mount()
    await open('qa')

    expect(isOpen('case-qa-dialog')).toBe(true)
    expect(harness!.byTestId('case-qa-agent')).toBeNull()

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=qa' })

    expect(isOpen('case-qa-dialog')).toBe(true)
  })

  it('submits the verdicts and the comment, closes and toasts', async () => {
    qa = { eligible: true, hasRecommendation: true, reviews: [] }
    await mount()
    await open('qa')
    await choose('case-qa-analyst', '2')
    await choose('case-qa-agent', '1')
    await type('case-qa-comment', 'Rationale was thin')
    await press('case-qa-submit')

    expect(posted('/Submit')).toEqual({
      caseId: 9041,
      analystVerdictId: 2,
      agentVerdictId: 1,
      comment: 'Rationale was thin',
    })
    expect(isOpen('case-qa-dialog')).toBe(false)
  })

  it('shows earlier reviews and no form when the case is not eligible', async () => {
    qa = {
      eligible: false,
      hasRecommendation: false,
      reviews: [
        {
          caseId: 9041,
          analystVerdictId: 1,
          agentVerdictId: null,
          comment: 'Fine',
          reviewerUser: 'sam',
          createdDate: 'x',
        },
      ],
    }
    await mount()
    await open('qa')

    expect(harness!.byTestId('case-qa-reviews')!.textContent).toContain('sam')
    expect(harness!.byTestId('case-qa-submit')).toBeNull()
    expect(harness!.byTestId('case-qa-analyst')).toBeNull()
  })

  it('stays open with the problem line and the comment when the server refuses', async () => {
    qa = { eligible: true, hasRecommendation: false, reviews: [] }
    await mount()
    await open('qa')
    await type('case-qa-comment', 'Because')
    refuse = true
    await press('case-qa-submit')

    expect(isOpen('case-qa-dialog')).toBe(true)
    expect(problem('case-qa-dialog')).not.toBe('')
    expect((harness!.byTestId('case-qa-comment') as HTMLInputElement).value).toBe('Because')
  })

  it('asks before discarding a draft and keeps it through a refresh', async () => {
    qa = { eligible: true, hasRecommendation: false, reviews: [] }
    await mount()
    await open('qa')
    await choose('case-qa-analyst', '3')

    const asked = ask()

    await refetch()
    escape('case-qa-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect((harness!.byTestId('case-qa-analyst') as HTMLSelectElement).value).toBe('3')
  })

  it('closes without asking when nothing was entered', async () => {
    qa = { eligible: true, hasRecommendation: false, reviews: [] }
    await mount()
    await open('qa')

    const asked = ask()

    escape('case-qa-dialog')
    await harness!.settle()

    expect(asked).not.toHaveBeenCalled()
  })
})

describe('Your findings tab of the Note lightbox', () => {
  it('opens the Note lightbox on the findings tab from its tile', async () => {
    notes = [ownNote(1, true), ownNote(2, false)]
    await mount()
    await open('findings')

    expect(isOpen('case-note-dialog')).toBe(true)
    expect(harness!.byTestId('tab-findings')!.getAttribute('aria-selected')).toBe('true')
    expect(harness!.byTestId('case-decide-findings')).not.toBeNull()
    expect(harness!.root.querySelectorAll('[data-testid="case-decide-finding"]')).toHaveLength(2)
    expect(harness!.byTestId('case-note-add')).toBeNull()
  })

  it('opens on the first tab from the Note tile and from a deep link to findings', async () => {
    await mount()
    await open('note')

    expect(harness!.byTestId('tab-note')!.getAttribute('aria-selected')).toBe('true')
    expect(harness!.byTestId('case-note-add')).not.toBeNull()

    harness!.unmount()
    stub!.restore()
    await mount({ url: '/?action=findings' })

    expect(isOpen('case-note-dialog')).toBe(true)
    expect(harness!.byTestId('case-decide-findings')).not.toBeNull()
  })

  it('marks a finding in place, keeps the lightbox open and updates the tile', async () => {
    notes = [ownNote(2, false)]
    await mount()
    await open('findings')
    await press('case-note-finding-toggle')

    expect(posted('/Finding')).toEqual({ id: 2, isFinding: true })

    notes = [ownNote(2, true)]
    await refetch()

    expect(isOpen('case-note-dialog')).toBe(true)
    expect(tile('findings')!.textContent).toContain('1 finding')
  })

  it('shows the problem line and stays on the tab when the server refuses', async () => {
    notes = [ownNote(2, false)]
    await mount()
    await open('findings')
    refuse = true
    await press('case-note-finding-toggle')

    expect(isOpen('case-note-dialog')).toBe(true)
    expect(problem('case-note-dialog')).not.toBe('')
  })

  it('says so when you have written no notes', async () => {
    await mount()
    await open('findings')

    expect(harness!.byTestId('case-decide-findings-none')).not.toBeNull()
  })

  it('keeps a typed note when moving to the findings tab and back, and asks before discarding it', async () => {
    notes = [ownNote(2, false)]
    await mount()
    await open('note')
    await type('case-note-text-input', 'Draft text')
    await press('tab-findings')
    await press('tab-note')

    expect((harness!.byTestId('case-note-text-input') as HTMLTextAreaElement).value).toBe(
      'Draft text',
    )

    const asked = ask()

    await press('tab-findings')
    escape('case-note-dialog')
    await harness!.settle()

    expect(asked).toHaveBeenCalledTimes(1)
    expect(isOpen('case-note-dialog')).toBe(true)
  })

  it('keeps the findings tab through a refresh', async () => {
    notes = [ownNote(2, false)]
    await mount()
    await open('findings')
    notes = [ownNote(2, false), ownNote(3, false)]
    await refetch()

    expect(harness!.root.querySelectorAll('[data-testid="case-decide-finding"]')).toHaveLength(2)
    expect(harness!.byTestId('tab-findings')!.getAttribute('aria-selected')).toBe('true')
  })
})
