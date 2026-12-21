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
import { mountWith, stubApi, type Harness } from '../checklist/__tests__/support'
import CasesList from '../CasesList.vue'
import { row } from './fixtures'

vi.mock('../../components/DataGrid.vue', () => ({
  default: defineComponent({
    props: { expandedKeys: { type: Array, default: () => [] } },
    emits: ['expand'],
    setup: (props, { emit }) => {
      const send = (open: boolean) =>
        emit('expand', { id: 11, row: {}, host: open ? document.createElement('div') : undefined })

      return () =>
        h('div', [
          h('span', { 'data-testid': 'initial' }, props.expandedKeys.join(',')),
          h('button', { 'data-testid': 'show', onClick: () => send(true) }),
          h('button', { 'data-testid': 'hide', onClick: () => send(false) }),
        ])
    },
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  api?.restore()
})

describe('the cases list peek expansion', () => {
  it('opens the linked case and reports each opening and closing once', async () => {
    api = stubApi([['GET', /\/api\/Me/, () => ({ status: 200, body: { permissions: [] } })]])

    const peek = vi.fn()
    const unpeek = vi.fn()

    harness = await mountWith(CasesList, {
      workflow: 'w1',
      page: {
        total: 1,
        take: 1,
        skip: 0,
        sort: 1,
        generatedAt: '2026-11-21T09:00:00Z',
        rows: [row({ caseId: 11 })],
        columns: [],
        filterSorted: false,
      },
      sort: 1,
      editable: false,
      exporting: false,
      openCase: 11,
      onPeek: peek,
      onUnpeek: unpeek,
    })
    await harness.settle()

    expect(harness.byTestId('initial')?.textContent).toBe('11')

    for (const id of ['show', 'show', 'hide', 'hide']) (harness.byTestId(id) as HTMLElement).click()

    expect(peek).toHaveBeenCalledTimes(1)
    expect(peek).toHaveBeenCalledWith(11)
    expect(unpeek).toHaveBeenCalledTimes(1)
  })
})
