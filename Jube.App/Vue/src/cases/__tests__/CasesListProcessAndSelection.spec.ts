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
import { row } from './fixtures'

vi.mock('../../components/DataGrid.vue', async () => {
  const { defineComponent, h } = await import('vue')

  interface DrawnColumn {
    draw?: (row: object) => Element
  }

  function draw(element: Element, columns: DrawnColumn[], row: object): void {
    element.replaceChildren(...columns.flatMap((column) => (column.draw ? [column.draw(row)] : [])))
  }

  return {
    default: defineComponent({
      props: {
        columns: { type: Array, default: () => [] },
        rows: { type: Array, default: () => [] },
      },
      setup: (props) => () => {
        const columns = props.columns as DrawnColumn[]

        return h(
          'div',
          { 'data-testid': 'grid-stub' },
          (props.rows as { caseId: number }[]).map((row) =>
            h('div', {
              key: row.caseId,
              onVnodeMounted: (node) => draw(node.el as Element, columns, row),
              onVnodeUpdated: (node) => draw(node.el as Element, columns, row),
            }),
          ),
        )
      },
    }),
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  document.body.innerHTML = ''
})

async function mountList(): Promise<void> {
  api = stubApi([
    ['GET', /\/api\/Me/, () => ({ status: 200, body: { permissions: [18, 82] } })],
    [
      'POST',
      /\/api\/ProcessMap\/CaseStates$/,
      () => ({ status: 200, body: [{ caseId: 11, running: 1, waitingOnMe: false }] }),
    ],
  ])

  harness = await mountWith(CasesList, {
    workflow: 'w1',
    page: {
      total: 2,
      take: 2,
      skip: 0,
      sort: 1,
      generatedAt: '2026-11-21T09:00:00Z',
      rows: [row({ caseId: 11 }), row({ caseId: 12 })],
      columns: [],
      filterSorted: false,
    },
    sort: 1,
    editable: false,
    exporting: false,
  })
  await harness.settle()
  await harness.settle()
}

describe('Cases list', () => {
  it('draws the process chip of a case when the answer about its processes comes after the rows', async () => {
    await mountList()

    expect(document.querySelectorAll('[data-testid="cases-process-chip"]')).toHaveLength(1)
  })

  it('unticks every box when the selection is cleared', async () => {
    await mountList()

    const boxes = [...document.querySelectorAll<HTMLInputElement>('[data-testid="cases-select"]')]

    expect(boxes.length).toBeGreaterThan(0)

    for (const box of boxes) {
      box.checked = true
      box.dispatchEvent(new Event('change'))
    }

    await harness!.settle()
    ;(harness!.byTestId('cases-bulk-clear') as HTMLElement).click()
    await harness!.settle()

    expect(
      [...document.querySelectorAll<HTMLInputElement>('[data-testid="cases-select"]')].some(
        (box) => box.checked,
      ),
    ).toBe(false)
    expect(harness!.byTestId('cases-bulk-clear')).toBeNull()
  })
})
