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
import { defineComponent, h } from 'vue'
import { ApiError } from '../../api/useApi'
import { mountWith, type Harness } from '../checklist/__tests__/support'
import CasesQueuePanel from '../CasesQueuePanel.vue'
import type { CasePage, CaseRow } from '../types'

const page = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({
  casesApi: {
    counts: () => Promise.resolve([]),
    analytics: () => Promise.resolve(undefined),
    page,
  },
}))

vi.mock('vue-router', () => ({
  useRoute: () => ({ query: {} }),
  useRouter: () => ({ push: () => Promise.resolve(), replace: () => Promise.resolve() }),
}))

vi.mock('../CasesList.vue', () => ({
  default: defineComponent({
    props: { page: { type: Object, default: undefined } },
    emits: ['more'],
    setup:
      (props, { emit }) =>
      () =>
        h('div', [
          h(
            'span',
            { 'data-testid': 'rows' },
            (props.page as CasePage).rows.map((r) => r.caseId).join(','),
          ),
          h('button', { 'data-testid': 'more', onClick: () => emit('more') }),
        ]),
  }),
}))

vi.mock('../CasesRail.vue', () => ({ default: defineComponent({ setup: () => () => h('div') }) }))
vi.mock('../CasesPulse.vue', () => ({ default: defineComponent({ setup: () => () => h('div') }) }))
vi.mock('../CasesFindBox.vue', () => ({
  default: defineComponent({ setup: () => () => h('div') }),
}))
vi.mock('../CaseSearchEditor.vue', () => ({
  default: defineComponent({ setup: () => () => h('div') }),
}))
vi.mock('../CasePeek.vue', () => ({ default: defineComponent({ setup: () => () => h('div') }) }))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  page.mockReset()
})

function rows(from: number, to: number): CaseRow[] {
  const made: CaseRow[] = []

  for (let id = from; id <= to; id++) made.push({ caseId: id } as CaseRow)

  return made
}

function answer(list: CaseRow[], total = 300): CasePage {
  return {
    total,
    take: 100,
    skip: 0,
    sort: 1,
    generatedAt: '2026-11-20T09:00:00Z',
    rows: list,
    columns: [],
    filterSorted: false,
  }
}

function deferred(): { promise: Promise<CasePage>; resolve: (value: CasePage) => void } {
  let resolve!: (value: CasePage) => void
  const promise = new Promise<CasePage>((done) => {
    resolve = done
  })

  return { promise, resolve }
}

async function shownRows(): Promise<string> {
  await harness!.settle()

  return harness!.byTestId('rows')?.textContent ?? ''
}

describe('CasesQueuePanel load more', () => {
  it('drops the rows of a page that arrive after the list was refetched underneath them', async () => {
    const late = deferred()

    page.mockResolvedValueOnce(answer(rows(1, 3)))
    harness = await mountWith(CasesQueuePanel, { workflow: 'wf-1' })

    expect(await shownRows()).toBe('1,2,3')

    page.mockReturnValueOnce(late.promise)
    ;(harness.byTestId('more') as HTMLElement).click()
    await harness.settle()

    page.mockResolvedValueOnce(answer(rows(1, 3)))
    await harness.client.invalidateQueries({ queryKey: ['service', 'Case', 'page'] })
    await harness.settle()

    late.resolve(answer(rows(4, 6)))

    expect(await shownRows()).toBe('1,2,3')
  })

  it('appends the next page when nothing changed while it loaded', async () => {
    page.mockResolvedValueOnce(answer(rows(1, 3)))
    harness = await mountWith(CasesQueuePanel, { workflow: 'wf-1' })
    await harness.settle()

    page.mockResolvedValueOnce(answer(rows(4, 6)))
    ;(harness.byTestId('more') as HTMLElement).click()

    expect(await shownRows()).toBe('1,2,3,4,5,6')
  })
})

describe('CasesQueuePanel refusals', () => {
  it('says the firewall refused the find rather than that the cases could not be loaded', async () => {
    page.mockRejectedValue(
      new ApiError(403, 'Request blocked by a web application firewall signature.'),
    )
    harness = await mountWith(CasesQueuePanel, { workflow: 'wf-1' })

    await vi.waitFor(
      () => {
        expect(harness!.byTestId('cases-list-failed')?.textContent).toContain('firewall')
      },
      { timeout: 4000 },
    )
  })
})
