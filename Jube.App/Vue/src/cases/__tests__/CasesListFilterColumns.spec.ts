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
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../checklist/__tests__/support'
import CasesList from '../CasesList.vue'
import type { CaseColumn, CasePage } from '../types'
import { row } from './fixtures'

vi.mock('../../components/DataGrid.vue', async () => {
  const { defineComponent, h } = await import('vue')

  interface DrawnColumn {
    field: string
    title: string
    draw?: (row: object) => Element
  }

  return {
    default: defineComponent({
      props: {
        columns: { type: Array, default: () => [] },
        rows: { type: Array, default: () => [] },
      },
      setup: (props) => () => {
        const columns = props.columns as DrawnColumn[]

        return h('div', { 'data-testid': 'grid-stub' }, [
          h(
            'div',
            { 'data-testid': 'grid-titles' },
            columns.map((column) => h('span', { key: column.field }, column.title)),
          ),
          ...(props.rows as { caseId: number }[]).map((record) =>
            h('div', {
              key: record.caseId,
              'data-testid': 'grid-row',
              onVnodeMounted: (node) =>
                (node.el as Element).replaceChildren(
                  ...columns.flatMap((column) => (column.draw ? [column.draw(record)] : [])),
                ),
            }),
          ),
        ])
      },
    }),
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  api = stubApi([['GET', /\/api\/Me/, () => ({ status: 200, body: { permissions: [] } })]])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  document.body.innerHTML = ''
})

const stored: CaseColumn[] = [
  { field: 'CreatedDate', label: 'CreatedDate', kindId: 3 },
  { field: 'Payload.Amount', label: 'Payload.Amount', kindId: 2 },
]

function page(overrides: Partial<CasePage> = {}): CasePage {
  return {
    total: 1,
    take: 100,
    skip: 0,
    sort: 7,
    generatedAt: '2026-11-21T09:00:00Z',
    rows: [row({ caseId: 11, columnValues: ['2026-10-20T09:00:00Z', 1250] })],
    columns: stored,
    filterSorted: true,
    ...overrides,
  }
}

async function mountList(shown: CasePage, sort: number) {
  const picked = vi.fn()

  harness = await mountWith(CasesList, {
    workflow: 'w1',
    page: shown,
    sort,
    editable: false,
    exporting: false,
    onSort: picked,
  })
  await harness.settle()

  return picked
}

function titles(): string[] {
  return [...document.querySelectorAll('[data-testid="grid-titles"] span')].map(
    (title) => title.textContent ?? '',
  )
}

function sortSelect(): HTMLSelectElement {
  return harness!.byTestId('cases-sort') as HTMLSelectElement
}

describe('Cases list with a filter that stores columns', () => {
  it('puts the stored columns after the flow columns and before the actions, in the stored order', async () => {
    await mountList(page(), 7)

    const all = titles()
    const created = all.indexOf('CreatedDate')

    expect(created).toBeGreaterThan(all.indexOf('Status'))
    expect(all.slice(created, created + 2)).toEqual(['CreatedDate', 'Payload.Amount'])
    expect(all.at(-1)).toBe('Actions')
    expect(document.querySelectorAll('[data-testid="grid-row"] span')).not.toHaveLength(0)
  })

  it('selects As filter, which is offered only because the filter stores a sort', async () => {
    await mountList(page(), 7)

    const options = [...sortSelect().options].map((option) => option.value)

    expect(options).toContain('7')
    expect(sortSelect().value).toBe('7')
  })

  it('shows the sort that was picked and still offers As filter to go back to', async () => {
    const picked = await mountList(page({ sort: 3 }), 3)

    expect(sortSelect().value).toBe('3')
    expect([...sortSelect().options].map((option) => option.value)).toContain('7')

    sortSelect().value = '7'
    sortSelect().dispatchEvent(new Event('change'))

    expect(picked).toHaveBeenCalledWith(7)
  })

  it('offers no As filter and shows Triage for a filter that stores no sort', async () => {
    await mountList(page({ sort: 0, columns: [], filterSorted: false }), 7)

    expect([...sortSelect().options].map((option) => option.value)).not.toContain('7')
    expect(sortSelect().value).toBe('0')
    expect(titles()).not.toContain('CreatedDate')
  })

  it('keeps a stored sort that shows no column of its own selected as the filter', async () => {
    await mountList(page({ columns: [] }), 7)

    expect(sortSelect().value).toBe('7')
  })
})
