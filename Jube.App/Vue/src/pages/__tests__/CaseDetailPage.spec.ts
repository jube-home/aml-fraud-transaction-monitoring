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
import CaseDetailPage from '../CaseDetailPage.vue'

vi.mock('vue-router', async (original) => ({
  ...(await original<typeof import('vue-router')>()),
  RouterLink: { render: () => null },
  useRoute: () => ({ query: {}, params: { caseId: '7' }, name: 'caseDetail', path: '/cases/7' }),
  useRouter: () => ({ push: vi.fn(), replace: vi.fn() }),
  onBeforeRouteLeave: () => {},
  onBeforeRouteUpdate: () => {},
}))

Object.defineProperty(document, 'scrollingElement', {
  configurable: true,
  value: document.documentElement,
})

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('CaseDetailPage', () => {
  it('keeps the case on screen when a later refresh fails', async () => {
    let failing = false

    stub = stubApi([
      [
        'GET',
        /\/api\/Me$/,
        () => ({ status: 200, body: { userName: 'u', landlord: false, permissions: [1] } }),
      ],
      [
        'GET',
        /\/api\/GetCaseByIdQuery\/7/,
        () =>
          failing
            ? { status: 500 }
            : { status: 200, body: { id: 7, formattedPayload: [], caseKey: 'k' } },
      ],
      ['GET', /./, () => ({ status: 404 })],
      ['POST', /./, () => ({ status: 404 })],
    ])
    harness = await mountWith(CaseDetailPage, {})
    await harness.settle()

    expect(harness.byTestId('case-header')).not.toBeNull()

    failing = true
    await harness.client.refetchQueries({ queryKey: ['service', 'Case', 'detail', 7] })
    await harness.settle()

    expect(harness.byTestId('case-header')).not.toBeNull()
    expect(harness.byTestId('case-stale')).not.toBeNull()
    expect(harness.byTestId('case-failed')).toBeNull()
  })
})
