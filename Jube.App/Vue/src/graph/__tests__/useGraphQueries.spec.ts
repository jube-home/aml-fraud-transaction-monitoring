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
import { nextTick, ref, type Ref } from 'vue'
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createPinia } from 'pinia'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { defaultGraphAddress, type GraphAddress } from '../address'
import type { GraphWindow } from '../types'
import {
  discoveryLimit,
  patternsFrom,
  skeletonDelayMilliseconds,
  useDelayedPending,
  useGraphDiscoveryQueries,
  useGraphQueries,
} from '../useGraphQueries'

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

vi.mock('../api', () => ({ graphApi }))

let hosted: HostedSetup<unknown> | undefined

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] })
  Object.values(graphApi).forEach((mock) => mock.mockReset().mockResolvedValue({}))
  graphApi.render.mockResolvedValue({ positions: [], graph: { seed: null, definitions: [] } })
})

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  vi.useRealTimers()
})

function address(patch: Partial<GraphAddress> = {}): GraphAddress {
  return {
    ...defaultGraphAddress,
    registry: 'reg-1',
    seedKey: 'Account',
    seedValue: 'ACC-1',
    ...patch,
  }
}

function queries(
  addressValue: GraphAddress,
  extra: { enabled?: boolean; window?: GraphWindow | null; amount?: number; hubs?: boolean } = {},
) {
  const input = {
    registryGuid: ref('reg-1'),
    address: ref(addressValue) as Ref<GraphAddress>,
    window: ref(extra.window ?? null) as Ref<GraphWindow | null>,
    minimumAmount: ref(extra.amount ?? 0),
    includeHubs: ref(extra.hubs ?? false),
    enabled: ref(extra.enabled ?? true),
    aspectRatio: ref<number | undefined>(),
  }

  hosted = runInApp(
    () => useGraphQueries(input),
    [createPinia(), [VueQueryPlugin, { queryClient: new QueryClient() }]],
  )

  return { ...(hosted.result as ReturnType<typeof useGraphQueries>), input }
}

const settle = async () => {
  await vi.advanceTimersByTimeAsync(0)
  await nextTick()
}

describe('useDelayedPending', () => {
  function delayed(pending: Ref<boolean>) {
    hosted = runInApp(() => useDelayedPending(pending))

    return hosted.result as Ref<boolean>
  }

  it('shows only after the delay has passed and the work is still pending', async () => {
    const pending = ref(true)
    const shown = delayed(pending)

    expect(shown.value).toBe(false)

    await vi.advanceTimersByTimeAsync(skeletonDelayMilliseconds - 1)
    expect(shown.value).toBe(false)

    await vi.advanceTimersByTimeAsync(1)
    expect(shown.value).toBe(true)
  })

  it('never shows for work that finishes inside the delay', async () => {
    const pending = ref(true)
    const shown = delayed(pending)

    await vi.advanceTimersByTimeAsync(skeletonDelayMilliseconds - 10)
    pending.value = false
    await nextTick()
    await vi.advanceTimersByTimeAsync(skeletonDelayMilliseconds)

    expect(shown.value).toBe(false)
  })

  it('hides at once when the work finishes after it has shown', async () => {
    const pending = ref(true)
    const shown = delayed(pending)

    await vi.advanceTimersByTimeAsync(skeletonDelayMilliseconds)
    pending.value = false
    await nextTick()

    expect(shown.value).toBe(false)
  })
})

describe('useGraphQueries requests', () => {
  it('builds the neighbourhood request from the address, window, amount and hubs', () => {
    const { request } = queries(
      address({ hops: 2, edges: ['e1', 'e2'], expanded: ['n1'], view: 'relevance' }),
      { window: { from: '2026-01-01', to: '2026-02-01' } as GraphWindow, amount: 500, hubs: true },
    )

    expect(request.value).toEqual({
      registryGuid: 'reg-1',
      key: 'Account',
      value: 'ACC-1',
      hops: 2,
      from: '2026-01-01',
      to: '2026-02-01',
      minimumAmount: 500,
      edges: 'e1,e2',
      includeHubs: true,
      expanded: 'n1',
      relevance: true,
    })
  })

  it('leaves out empty options so the server uses its defaults', () => {
    const { request } = queries(address())

    expect(request.value).toMatchObject({
      hops: undefined,
      minimumAmount: undefined,
      edges: undefined,
      includeHubs: undefined,
      expanded: undefined,
      relevance: undefined,
    })
  })

  it('sends the measured canvas shape with the render and renders again when it changes', async () => {
    const { input } = queries(address())
    const sent = () => graphApi.render.mock.calls.at(-1)?.[0] as { aspectRatio?: number }

    await settle()
    expect(sent().aspectRatio).toBeUndefined()

    input.aspectRatio.value = 1.75
    await settle()

    expect(sent().aspectRatio).toBe(1.75)
  })

  it('has no flow request unless the view is flow with a numeric seed', () => {
    expect(queries(address()).flowRequest.value).toBeUndefined()
    expect(
      queries(address({ view: 'flow', flow: { seed: 'combo:3', direction: 'forward' } }))
        .flowRequest.value,
    ).toBeUndefined()
    expect(
      queries(address({ view: 'flow', flow: { seed: 'abc', direction: 'forward' } })).flowRequest
        .value,
    ).toBeUndefined()
  })

  it('builds a flow request with the defaults for window, tolerance and depth, and the direction', () => {
    const { flowRequest } = queries(
      address({ view: 'flow', flow: { seed: '12', direction: 'backward' } }),
    )

    expect(flowRequest.value).toMatchObject({
      registryGuid: 'reg-1',
      nodeId: 12,
      forward: false,
      hopWindowHours: 72,
      tolerance: 0.2,
      depth: 4,
    })
  })

  it('reads the selected node as a positive whole number only', () => {
    expect(queries(address({ selected: '42' })).selectedNodeId.value).toBe(42)
    expect(queries(address({ selected: '0' })).selectedNodeId.value).toBeNull()
    expect(queries(address({ selected: '-4' })).selectedNodeId.value).toBeNull()
    expect(queries(address({ selected: '1.5' })).selectedNodeId.value).toBeNull()
    expect(queries(address({ selected: null })).selectedNodeId.value).toBeNull()
  })
})

describe('useGraphQueries fetching', () => {
  it('fetches nothing for the graph until a seed key and value are present', async () => {
    queries(address({ seedKey: '' }))
    await settle()

    expect(graphApi.render).not.toHaveBeenCalled()
    expect(graphApi.timeStripSvg).not.toHaveBeenCalled()
    expect(graphApi.registry).toHaveBeenCalledWith('reg-1')
  })

  it('fetches nothing while disabled', async () => {
    queries(address(), { enabled: false })
    await settle()

    expect(graphApi.render).not.toHaveBeenCalled()
    expect(graphApi.node).not.toHaveBeenCalled()
  })

  it('renders a seeded graph with the light theme and hands the rendered positions back as anchors', async () => {
    graphApi.render.mockResolvedValue({
      positions: [{ id: '1', x: 2, y: 3 }],
      graph: { seed: null, definitions: [] },
    })
    const { anchors } = queries(address())

    await settle()

    expect(graphApi.render).toHaveBeenCalledTimes(1)
    expect(graphApi.render.mock.calls[0]![0]).toMatchObject({
      dark: false,
      measureId: 1,
      anchors: [],
      query: { key: 'Account', value: 'ACC-1' },
    })
    expect(anchors.value).toEqual([{ id: '1', x: 2, y: 3 }])
    expect(graphApi.timeStripSvg).toHaveBeenCalledTimes(1)
  })

  it('fetches the node, and the paths only when both ends are chosen', async () => {
    queries(address({ selected: '5' }))
    await settle()

    expect(graphApi.node).toHaveBeenCalledTimes(1)
    expect(graphApi.node.mock.calls[0]![0]).toEqual({ nodeId: 5 })
    expect(graphApi.paths).not.toHaveBeenCalled()

    hosted!.unmount()
    graphApi.node.mockClear()
    queries(address({ selected: '5', pathsTo: '9' }))
    await settle()

    expect(graphApi.paths).toHaveBeenCalledTimes(1)
    expect(graphApi.paths.mock.calls[0]![0]).toMatchObject({
      fromNodeId: 5,
      toNodeId: 9,
      maxHops: 4,
      k: 5,
    })
  })

  it('fetches the pattern and the community named in the address', async () => {
    queries(address({ pattern: '7', community: '8' }))
    await settle()

    expect(graphApi.pattern).toHaveBeenCalledWith(7)
    expect(graphApi.community).toHaveBeenCalledWith(8)
  })

  it('explodes only when asked, around the selected node', async () => {
    queries(address({ selected: '5' }))
    await settle()

    expect(graphApi.explode).not.toHaveBeenCalled()

    hosted!.unmount()
    queries(address({ selected: '5', explode: true }))
    await settle()

    expect(graphApi.explode.mock.calls[0]![0]).toMatchObject({ registryGuid: 'reg-1', nodeId: 5 })
  })
})

describe('useGraphDiscoveryQueries', () => {
  function discovery(enabled: boolean, state: number | null = null) {
    hosted = runInApp(
      () => useGraphDiscoveryQueries({ enabled: ref(enabled), patternState: ref(state) }),
      [[VueQueryPlugin, { queryClient: new QueryClient() }]],
    )
  }

  it('bounds decided states by the period and leaves the new queue unbounded', () => {
    const now = new Date('2026-12-04T15:30:00Z')

    expect(patternsFrom(1, 30, now)).toBeUndefined()
    expect(patternsFrom(2, 0, now)).toBeUndefined()
    expect(patternsFrom(2, 30, now)).toBe('2026-11-04T00:00:00.000Z')
    expect(patternsFrom(null, 7, now)).toBe('2026-11-27T00:00:00.000Z')
  })

  it('asks for the patterns in a state, the communities and the hubs up to the discovery limit', async () => {
    discovery(true, 2)
    await settle()

    expect(graphApi.patterns).toHaveBeenCalledWith({
      stateId: 2,
      kindId: undefined,
      limit: discoveryLimit,
      from: undefined,
    })
    expect(graphApi.communities).toHaveBeenCalledWith(discoveryLimit)
    expect(graphApi.hubs).toHaveBeenCalledTimes(1)
  })

  it('asks for nothing while disabled', async () => {
    discovery(false)
    await settle()

    expect(graphApi.patterns).not.toHaveBeenCalled()
    expect(graphApi.communities).not.toHaveBeenCalled()
    expect(graphApi.hubs).not.toHaveBeenCalled()
  })
})
