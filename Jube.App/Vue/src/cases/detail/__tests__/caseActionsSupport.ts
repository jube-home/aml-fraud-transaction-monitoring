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

import { createMemoryHistory, createRouter, type Router } from 'vue-router'
import {
  mountWith,
  stubApi,
  view,
  type Harness,
  type StubRoute,
} from '../../checklist/__tests__/support'
import CaseActionsHarness from './CaseActionsHarness.vue'
import type { CaseDetail } from '../types'

export const record = {
  id: 9041,
  caseWorkflowGuid: 'workflow',
  caseWorkflowStatusGuid: 'a',
  locked: true,
  lockedUser: 'alex',
  closedStatusId: 0,
  rating: 0,
  diary: false,
  diaryDate: null,
}

export async function mountActions(
  props: Record<string, unknown> = {},
  options: {
    detail?: Partial<CaseDetail>
    routes?: StubRoute[]
    permissions?: number[]
    url?: string
  } = {},
): Promise<{ harness: Harness; stub: ReturnType<typeof stubApi>; router: Router }> {
  const stub = stubApi([
    ...(options.routes ?? []),
    ['GET', /^\/api\/CaseChecklist\/9041$/, () => ({ status: 200, body: view([]) })],
    [
      'GET',
      /^\/api\/Me$/,
      () => ({
        status: 200,
        body: { userName: 'alex', permissions: options.permissions ?? [], landlord: false },
      }),
    ],
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { template: '<div></div>' } }],
  })

  await router.push(options.url ?? '/')
  await router.isReady()

  const harness = await mountWith(
    CaseActionsHarness,
    {
      detail: { ...record, ...options.detail } as unknown as CaseDetail,
      row: null,
      userName: 'alex',
      ...props,
    },
    [],
    [router],
  )

  return { harness, stub, router }
}
