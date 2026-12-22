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

import { afterEach, describe, expect, it } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ProcessEngineGate from '../ProcessEngineGate.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

const page = defineComponent({
  setup: () => () => h('div', { 'data-testid': 'the-page' }, 'page'),
})

async function mount(processEngine: boolean): Promise<Harness> {
  const routes = [
    [
      'GET',
      /^\/api\/Me$/,
      () => ({
        status: 200,
        body: {
          userName: 'alex',
          tenantRegistryId: 1,
          permissions: [83],
          landlord: false,
          processEngine,
        },
      }),
    ],
  ] satisfies StubRoute[]

  stub = stubApi(routes)

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      {
        path: '/',
        component: { template: '<div></div>' },
        meta: { titleKey: 'processTasks.title' },
      },
    ],
  })

  await router.push('/')
  await router.isReady()

  return mountWith(
    ProcessEngineGate,
    { page: () => Promise.resolve({ __esModule: true, default: page }) },
    [],
    [router],
  )
}

describe('ProcessEngineGate', () => {
  it('explains that the engine is off and never loads the page', async () => {
    harness = await mount(false)

    expect(harness.byTestId('process-engine-off')!.textContent).toContain(
      'The process engine is off',
    )
    expect(harness.byTestId('the-page')).toBeNull()
  })

  it('shows the page when the engine is on', async () => {
    harness = await mount(true)
    await harness.settle()

    expect(harness.byTestId('the-page')).not.toBeNull()
    expect(harness.byTestId('process-engine-off')).toBeNull()
  })

  it('refuses a process request without sending it once the engine is known to be off', async () => {
    harness = await mount(false)

    const { useApi } = await import('../../api/useApi')

    await expect(useApi('/api/ProcessTask')).rejects.toMatchObject({ status: 404 })
    expect(stub!.calls.some((call) => call.path === '/api/ProcessTask')).toBe(false)
  })
  it('swaps the page when the route changes to another route that uses the gate', async () => {
    const other = defineComponent({
      setup: () => () => h('div', { 'data-testid': 'other-page' }, 'other'),
    })

    harness = await mount(true)
    await harness.settle()

    expect(harness.byTestId('the-page')).not.toBeNull()

    harness.mounted.setProps({ page: () => Promise.resolve({ __esModule: true, default: other }) })
    await harness.settle()

    expect(harness.byTestId('other-page')).not.toBeNull()
    expect(harness.byTestId('the-page')).toBeNull()
  })
})
