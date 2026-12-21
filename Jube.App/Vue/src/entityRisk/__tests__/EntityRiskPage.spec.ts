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
import { defineComponent, h, ref } from 'vue'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import EntityRiskPage from '../EntityRiskPage.vue'

vi.mock('../../components/DataGrid.vue', () => ({
  default: defineComponent({
    props: { rows: { type: Array, default: () => [] } },
    emits: ['expand'],
    setup(props, { emit, slots }) {
      const open = ref<unknown[]>([])

      return () =>
        h(
          'div',
          (props.rows as { id: string }[]).map((row) =>
            h('div', { key: row.id }, [
              h('button', {
                type: 'button',
                'data-testid': 'grid-expand',
                onClick: () => {
                  const shown = !open.value.includes(row.id)

                  open.value = shown
                    ? [...open.value, row.id]
                    : open.value.filter((id) => id !== row.id)
                  emit('expand', {
                    id: row.id,
                    row,
                    host: shown ? document.body : undefined,
                  })
                },
              }),
              open.value.includes(row.id) ? slots.summary?.({ id: row.id, row }) : null,
            ]),
          ),
        )
    },
  }),
}))

vi.mock('vue-router', () => ({
  useRouter: () => ({ push: vi.fn<() => void>() }),
  onBeforeRouteLeave: vi.fn<() => void>(),
  onBeforeRouteUpdate: vi.fn<() => void>(),
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('EntityRiskPage register', () => {
  it('searches the rated keys and offers no proposal form', async () => {
    stub = stubApi([
      [
        'GET',
        /^\/api\/Me$/,
        () => ({ status: 200, body: { userName: 'alex', permissions: [18, 80], landlord: false } }),
      ],
      ['GET', /\/api\/EntityRiskRating\/Requests$/, () => ({ status: 200, body: [] })],
      ['GET', /\/api\/EntityRiskRating\/Due$/, () => ({ status: 200, body: [] })],
      ['POST', /\/api\/EntityRiskRating\/Search$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(EntityRiskPage, {})

    const input = harness.byTestId('entity-risk-key-value') as HTMLInputElement
    input.value = 'A-1'
    input.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    ;(harness.byTestId('entity-risk-lookup') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.root.querySelector('[data-testid="entity-risk-propose"]')).toBeNull()
    expect(
      stub.calls.some(
        (c) =>
          c.path.endsWith('/EntityRiskRating/Search') &&
          (c.body as { keyValue: string }).keyValue === 'A-1',
      ),
    ).toBe(true)
  })

  it('names the page for the case keys it rates', async () => {
    stub = stubApi([
      [
        'GET',
        /^\/api\/Me$/,
        () => ({ status: 200, body: { userName: 'alex', permissions: [18, 80], landlord: false } }),
      ],
      ['GET', /\/api\/EntityRiskRating\/Requests$/, () => ({ status: 200, body: [] })],
      ['GET', /\/api\/EntityRiskRating\/Due$/, () => ({ status: 200, body: [] })],
      ['POST', /\/api\/EntityRiskRating\/Search$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(EntityRiskPage, {})

    expect(harness.root.querySelector('h1')?.textContent).toContain('Case key risk ratings')
  })

  it('opens a rated key in place with its evidence and history, read only', async () => {
    const rating = {
      keyName: 'AccountId',
      keyValue: 'ACC-441',
      version: 2,
      tierId: 3,
      score: null,
      sourceId: 2,
      reason: 'Adverse media',
      reviewByDate: '2026-11-01T00:00:00Z',
      createdUser: 'reviewer',
      createdDate: '2026-10-01T09:00:00Z',
    }
    const other = { ...rating, keyValue: 'ACC-778', tierId: 1, version: 1 }

    stub = stubApi([
      [
        'GET',
        /^\/api\/Me$/,
        () => ({ status: 200, body: { userName: 'alex', permissions: [18, 80], landlord: false } }),
      ],
      ['GET', /\/api\/EntityRiskRating\/Requests$/, () => ({ status: 200, body: [] })],
      ['GET', /\/api\/EntityRiskRating\/Due$/, () => ({ status: 200, body: [] })],
      ['POST', /\/api\/EntityRiskRating\/Search$/, () => ({ status: 200, body: [rating, other] })],
      [
        'POST',
        /\/api\/EntityRiskRating\/Evidence$/,
        () => ({
          status: 200,
          body: {
            closedCases: 4,
            confirmedCases: 1,
            openCases: 1,
            distanceToConfirmed: 2,
            sanctionMatchesNotExempted: 0,
            suggestedTierId: 3,
            factorIds: [1],
            openCaseId: 9041,
          },
        }),
      ],
      [
        'POST',
        /\/api\/EntityRiskRating\/ByKey$/,
        () => ({
          status: 200,
          body: { current: rating, history: [rating, { ...rating, version: 1, tierId: 2 }] },
        }),
      ],
    ])
    harness = await mountWith(EntityRiskPage, {})
    await harness.settle()

    const asked = (path: string) => stub?.calls.filter((c) => c.path.endsWith(path)) ?? []

    expect(asked('/EntityRiskRating/Evidence')).toHaveLength(0)
    expect(asked('/EntityRiskRating/ByKey')).toHaveLength(0)

    const register = harness.byTestId('entity-risk-register') as HTMLElement
    const expanders = register.querySelectorAll<HTMLButtonElement>('[data-testid="grid-expand"]')

    expect(expanders).toHaveLength(2)

    expanders[0]?.click()
    await harness.settle()
    await harness.settle()

    const opened = harness.byTestId('entity-risk-opened') as HTMLElement

    expect(asked('/EntityRiskRating/Evidence')).toHaveLength(1)
    expect((asked('/EntityRiskRating/Evidence')[0]?.body as { keyValue: string }).keyValue).toBe(
      'ACC-441',
    )
    expect(asked('/EntityRiskRating/ByKey')).toHaveLength(1)
    expect(opened.textContent).toContain('ACC-441')
    expect(opened.textContent).toContain('Set by hand')
    expect(opened.textContent).toContain('2026-11-01')
    expect(opened.textContent).toContain('Adverse media')
    expect(harness.byTestId('entity-risk-opened-evidence')?.textContent).toContain(
      '1 confirmed of 4 closed cases, 1 open, 0 unexempted sanctions matches',
    )
    expect(harness.byTestId('entity-risk-opened-evidence')?.textContent).toContain(
      'Graph hops to a confirmed case: 2',
    )
    expect(harness.byTestId('entity-risk-opened-suggestion')?.textContent).toContain('High')
    expect(harness.byTestId('entity-risk-opened-evidence')?.textContent).toContain(
      'Confirmed case within a year',
    )
    expect(opened.querySelector('[data-testid="entity-rating-badge"]')?.textContent).toContain(
      'High',
    )
    expect(opened.querySelectorAll('[data-testid="entity-rating-history"] li')).toHaveLength(2)
    expect(harness.byTestId('entity-risk-opened-case')).not.toBeNull()
    expect(opened.querySelector('select, textarea, input')).toBeNull()
    expect(opened.textContent).not.toContain('Propose')
    expect(opened.textContent).not.toContain('Approve')

    expanders[0]?.click()
    await harness.settle()

    expect(harness.byTestId('entity-risk-opened')).toBeNull()
  })
})
