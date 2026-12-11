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
import { defineComponent, h } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { ApiError } from '../../api/useApi'
import GraphExplorer from '../GraphExplorer.vue'

const graphApi = vi.hoisted(() => ({
  registry: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  render: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  flow: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  timeStripSvg: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  node: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  paths: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  pattern: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  community: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  explode: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  patterns: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  communities: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  hubs: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
}))

const me = vi.hoisted(() => vi.fn<() => unknown>())

vi.mock('../api', () => ({ graphApi }))

vi.mock('vue-router', () => ({
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (props, { slots }) =>
      () =>
        h('a', { 'data-to': JSON.stringify(props.to) }, slots.default?.()),
  }),
  useRoute: () => ({ query: {} }),
  useRouter: () => ({
    resolve: () => ({ href: '/graph' }),
    push: vi.fn<() => void>(),
    replace: vi.fn<() => void>(),
  }),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-graph-explorer-test'], queryFn: () => me() },
}))

let harness: Harness | undefined

beforeEach(() => {
  Object.values(graphApi).forEach((mock) => mock.mockReset().mockResolvedValue({}))
  graphApi.registry.mockResolvedValue({ defaultWindowDays: 30, renderCap: 500, defaultLayoutId: 1 })
  me.mockResolvedValue({ userName: 'x', permissions: [50], landlord: false })
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

async function mountExplorer(): Promise<Harness> {
  return mountWith(GraphExplorer, {
    registryGuid: 'reg-1',
    seedKey: 'Account',
    seedValue: 'ACC-1',
  })
}

describe('GraphExplorer', () => {
  it('shows the message of the validation result when the server refuses the render as too large', async () => {
    const message = 'The neighbourhood has 4200 nodes and the render limit is 500.'

    graphApi.render.mockRejectedValue(
      new ApiError(400, {
        isValid: false,
        errors: [{ propertyName: 'Query', errorMessage: message, errorCode: 'RenderTooLarge' }],
      }),
    )
    harness = await mountExplorer()

    const failed = harness.byTestId('graph-failed')

    expect(failed).not.toBeNull()
    expect(failed?.textContent).toContain(message)
    expect(failed?.textContent).not.toContain('could not be drawn')
  })

  it('shows the generic failed text when the server answers with a fault', async () => {
    graphApi.render.mockRejectedValue(new ApiError(500, {}))
    harness = await mountExplorer()

    const failed = harness.byTestId('graph-failed')

    expect(failed).not.toBeNull()
    expect(failed?.textContent).toContain('The network could not be drawn.')
  })

  it('offers a retry that asks the server again', async () => {
    graphApi.render.mockRejectedValue(new ApiError(400, { errors: [] }))
    harness = await mountExplorer()

    const before = graphApi.render.mock.calls.length

    ;(harness.byTestId('graph-retry') as HTMLElement).click()
    await harness.settle()

    expect(graphApi.render.mock.calls.length).toBeGreaterThan(before)
  })
})
