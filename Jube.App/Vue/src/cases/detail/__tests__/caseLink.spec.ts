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

import { readFileSync } from 'node:fs'
import { afterEach, describe, expect, it } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, stubApi, type Harness } from '../../checklist/__tests__/support'
import { gridReady, gridTable } from '../../../components/__tests__/waitingGridSupport'
import CasesApprovalsPanel from '../../CasesApprovalsPanel.vue'
import {
  caseActionLocation,
  caseLinkArgs,
  carriesCaseLink,
  parseCaseLink,
  strippedQuery,
} from '../caseLink'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('caseLink', () => {
  it('builds the address shape with and without a reference', () => {
    expect(caseActionLocation(9041, 'overrides', 5)).toEqual({
      name: 'caseDetail',
      params: { caseId: 9041 },
      query: { action: 'overrides', ref: '5' },
    })
    expect(caseActionLocation(9041, 'note').query).toEqual({ action: 'note' })
    expect(caseActionLocation(9041)).toEqual({ name: 'caseDetail', params: { caseId: 9041 } })
  })

  it('reads action and ref, and the suppression alias', () => {
    expect(parseCaseLink({ action: 'step', ref: 't1' })).toEqual({ id: 'step', ref: 't1' })
    expect(parseCaseLink({ suppression: '5' })).toEqual({ id: 'overrides', ref: '5' })
    expect(parseCaseLink({ action: ['note', 'x'] })).toEqual({ id: 'note', ref: '' })
    expect(parseCaseLink({ section: 'journal' })).toBeNull()
  })

  it('turns a reference into the launch arguments', () => {
    expect(caseLinkArgs({ id: 'step', ref: 't1' })).toEqual({ taskId: 't1' })
    expect(caseLinkArgs({ id: 'form', ref: '4' })).toEqual({ id: 4 })
    expect(caseLinkArgs({ id: 'form', ref: 'x' })).toBeNull()
    expect(caseLinkArgs({ id: 'process', ref: 'k' })).toEqual({ key: 'k' })
    expect(caseLinkArgs({ id: 'overrides', ref: '' })).toBeUndefined()
    expect(caseLinkArgs({ id: 'overrides', ref: '5' })).toEqual({ id: 5 })
    expect(caseLinkArgs({ id: 'note', ref: '' })).toBeUndefined()
  })

  it('strips only the link parameters', () => {
    const query = { action: 'note', ref: '1', suppression: '2', section: 'journal' }

    expect(carriesCaseLink(query)).toBe(true)
    expect(carriesCaseLink({ section: 'journal' })).toBe(false)
    expect(JSON.parse(JSON.stringify(strippedQuery(query)))).toEqual({ section: 'journal' })
  })

  it('leaves the Decide pane to its own show and hide state', () => {
    const page = readFileSync('src/pages/CaseDetailPage.vue', 'utf8')

    expect(page).not.toContain('route.query.suppression')
  })
})

describe('the Approvals panel on the Cases page', () => {
  it('links Review to the overrides lightbox of the request', async () => {
    stub = stubApi([
      [
        'POST',
        /CaseSuppression\/Awaiting\/Search$/,
        () => ({
          status: 200,
          body: [
            {
              id: 5,
              caseId: 9041,
              overrideKey: 'IpAddress',
              overrideKeyValue: '10.0.0.1',
              targets: [],
              createdUser: 'sam',
              createdDate: null,
            },
          ],
        }),
      ],
    ])

    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/', component: { template: '<div></div>' } },
        { path: '/cases/:caseId', name: 'caseDetail', component: { template: '<div></div>' } },
      ],
    })

    await router.push('/')
    await router.isReady()
    harness = await mountWith(CasesApprovalsPanel, {}, [], [router])
    await gridReady(harness.settle)

    const button = gridTable().getRows()[0]!.getCell('open').getElement().querySelector('button')

    expect(button).not.toBeNull()
    button!.click()
    await harness.settle()

    expect(router.currentRoute.value.path).toBe('/cases/9041')
    expect(router.currentRoute.value.query).toEqual({ action: 'overrides', ref: '5' })
  })
})
