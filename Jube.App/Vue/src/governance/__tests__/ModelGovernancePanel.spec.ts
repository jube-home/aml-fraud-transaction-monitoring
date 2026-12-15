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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { useConfirmStore } from '../../stores/confirm'
import ModelGovernancePanel from '../ModelGovernancePanel.vue'

vi.mock('vue-router', async (original) => ({
  ...(await original<typeof import('vue-router')>()),
  RouterLink: { render: () => null },
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
  vi.restoreAllMocks()
})

function sized(): void {
  for (const name of ['offsetHeight', 'offsetWidth', 'clientHeight', 'clientWidth'] as const) {
    vi.spyOn(HTMLElement.prototype, name, 'get').mockReturnValue(900)
  }
}

const row = {
  sourceId: 5,
  name: 'StructuringBroad',
  month: '',
  modelKindId: null,
  modelGuid: null,
  threshold: null,
  transactions: 1000,
  observed: 1000,
  fired: 40,
  held: 4,
  declined: 1,
  untagged: 20,
  tagCounts: [5, 15],
}

const signals = {
  days: 90,
  from: '2026-09-01T00:00:00Z',
  tags: ['ConfirmedFraud', 'CustomerVerified'],
  rows: [
    { ...row, sourceId: 0, name: '', fired: 1000, held: 30, declined: 2, tagCounts: [9, 31] },
    row,
    { ...row, month: '2026-11', transactions: 600, observed: 600, fired: 25, tagCounts: [3, 9] },
    {
      ...row,
      sourceId: 1,
      name: 'FraudScore',
      modelKindId: 2,
      modelGuid: 'e1',
      threshold: 0.5,
      observed: 300,
      fired: 60,
      tagCounts: [30, 4],
    },
    {
      ...row,
      sourceId: 1,
      name: 'FraudScore',
      month: '2026-11',
      modelKindId: 2,
      modelGuid: 'e1',
      threshold: 0.5,
      transactions: 600,
      observed: 200,
      fired: 44,
      tagCounts: [20, 2],
    },
  ],
}

function stubbed(observations: object[] = []) {
  return stubApi([
    [
      'GET',
      /^\/api\/ModelGovernance$/,
      () => ({
        status: 200,
        body: [model, { ...model, kindId: 2, modelGuid: 'e1', name: 'FraudScore' }],
      }),
    ],
    [
      'GET',
      /\/api\/ModelGovernance\/ByKindIdModelGuid\//,
      () => ({ status: 200, body: { current: null, history: [] } }),
    ],
    ['GET', /\/api\/ModelGovernance\/Owners$/, () => ({ status: 200, body: ['Administrator'] })],
    ['GET', /\/api\/ModelGovernance\/Monitoring\//, () => ({ status: 200, body: observations })],
    ['GET', /\/api\/ModelGovernance\/Signals\/By/, () => ({ status: 200, body: signals })],
    ['POST', /\/api\/ModelGovernance\/Signals\/Chart/, () => ({ status: 200, body: '' })],
  ])
}

const model = {
  kindId: 1,
  modelGuid: 'm1',
  name: 'Model',
  recorded: false,
  ownerUser: null,
  riskTierId: null,
  nextReviewDate: null,
  reviewStatusId: 5,
  parentModelGuid: 'm1',
}

describe('ModelGovernancePanel', () => {
  it('shows the statement, the totals with a figure per tag, and rules and scores as separate grids', async () => {
    sized()
    stub = stubbed()
    harness = await mountWith(ModelGovernancePanel, { modelGuid: 'm1' })
    await harness.settle()

    expect(harness.byTestId('governance-triggered')).not.toBeNull()
    expect(harness.byTestId('governance-no-statement')).not.toBeNull()

    const totals = harness.byTestId('governance-totals')!.textContent ?? ''

    expect(totals).toContain('1,000')
    expect(totals).toContain('ConfirmedFraud')
    expect(totals).toContain('CustomerVerified')

    const rules = harness.byTestId('governance-rules')!.textContent ?? ''
    const scores = harness.byTestId('governance-scores')!.textContent ?? ''

    expect(rules).toContain('StructuringBroad')
    expect(rules).toContain('Activated')
    expect(rules).toContain('CustomerVerified')
    expect(rules).not.toContain('FraudScore')
    expect(scores).toContain('FraudScore')
    expect(scores).toContain('Breached threshold')
    expect(scores).toContain('≥ 0.50')
    expect(scores).not.toContain('StructuringBroad')
  })

  it('opens the focused score with its months by tag, its threshold figure and its statement', async () => {
    sized()
    stub = stubbed()
    harness = await mountWith(ModelGovernancePanel, { modelGuid: 'm1', focus: 'e1' })
    await harness.settle()

    const months = harness.byTestId('governance-signal-months')!
    const cells = [...months.querySelectorAll('tbody tr td')].map((cell) =>
      cell.textContent?.replace(/\s+/g, ' ').trim(),
    )

    expect([...months.querySelectorAll('thead th')].map((cell) => cell.textContent)).toEqual([
      'Month',
      'Transactions',
      'Scored',
      'Breached threshold',
      'ConfirmedFraud',
      'CustomerVerified',
      'Untagged',
      'Held',
      'Declined',
    ])
    expect(cells.slice(0, 5)).toEqual(['2026-11', '600', '200', '44 22%', '20 45%'])
    expect(harness.byTestId('governance-threshold')).toBeNull()
    expect(harness.byTestId('governance-save-hint')).not.toBeNull()
    expect(
      [...harness.byTestId('governance-owner')!.querySelectorAll('option')].map(
        (option) => option.value,
      ),
    ).toEqual(['', 'Administrator'])
  })

  it('reports an edited score statement as unsaved and asks before its row is collapsed', async () => {
    sized()
    stub = stubbed()
    harness = await mountWith(ModelGovernancePanel, { modelGuid: 'm1', focus: 'e1' }, ['dirty'])
    await harness.settle()

    const drawn = () => new Promise((resolve) => setTimeout(resolve, 80))
    const purpose = () =>
      harness!
        .byTestId('governance-scores')!
        .querySelector<HTMLTextAreaElement>('[data-testid="governance-purpose"]')
    const collapse = async () => {
      harness!
        .byTestId('governance-scores')!
        .querySelector<HTMLButtonElement>('[data-testid="grid-expand"]')!
        .click()
      await drawn()
    }

    purpose()!.value = 'Scores fraud'
    purpose()!.dispatchEvent(new Event('input', { bubbles: true }))
    await drawn()

    expect(harness.mounted.emitted.dirty).toEqual([[true]])

    const confirm = useConfirmStore(harness.pinia)

    await collapse()
    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await drawn()
    expect(purpose()?.value).toBe('Scores fraud')

    await collapse()
    confirm.answer(true)
    await drawn()
    expect(purpose()).toBeNull()
  })
})
