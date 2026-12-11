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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { startAppEvents, stopAppEvents } from '../../events/appEvents'
import { FakeEventSource, serviceChange } from '../../test-support/fakeEventSource'
import ModelSynchronisation from '../ModelSynchronisation.vue'

const nodeArea = 'EntityAnalysisModelSynchronisationNodeStatusEntries'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined
let nodes: object[] = []

function node(instance: string, pending: boolean, available = true): object {
  return {
    instance,
    heartbeatDate: '2026-12-02T10:00:00Z',
    synchronisedDate: '2026-12-02T09:59:00Z',
    synchronisationPending: pending,
    instanceAvailable: available,
  }
}

function server() {
  return stubApi([
    [
      'GET',
      /^\/api\/GetEntityAnalysisModelSynchronisationNodeStatusEntries$/,
      () => ({ status: 200, body: nodes }),
    ],
    [
      'GET',
      /^\/api\/EntityAnalysisModelSynchronisationSchedule\/ByCurrent/,
      () => ({ status: 200, body: { scheduleDate: null } }),
    ],
  ])
}

function nodeReads(): number {
  return (api?.calls ?? []).filter((call) =>
    call.path.startsWith('/api/GetEntityAnalysisModelSynchronisationNodeStatusEntries'),
  ).length
}

async function mountPage(): Promise<Harness> {
  api = server()

  return mountWith(ModelSynchronisation, {}, [])
}

function openStream(): FakeEventSource {
  const mounted = harness!
  startAppEvents({ client: mounted.client, onNotification: vi.fn(), onRevoked: vi.fn() })
  const stream = FakeEventSource.instances[0]!
  stream.open()

  return stream
}

beforeEach(() => {
  FakeEventSource.reset()
  nodes = [node('node-a', false), node('node-b', false)]
  vi.stubGlobal('EventSource', FakeEventSource)
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stopAppEvents()
  api?.restore()
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

describe('ModelSynchronisation', () => {
  it('has no Refresh button and keeps Synchronise now and the schedule', async () => {
    harness = await mountPage()

    expect(harness.byTestId('sync-refresh')).toBeNull()
    expect(harness.byTestId('sync-now')).not.toBeNull()
    expect(harness.byTestId('sync-schedule')).not.toBeNull()
  })

  it('reads the grid again when the engine publishes a synchronisation event', async () => {
    harness = await mountPage()
    const stream = openStream()
    await harness.settle()
    const before = nodeReads()

    nodes = [node('node-a', false), node('node-b', false), node('node-c', false)]
    stream.emit('serviceChange', serviceChange(nodeArea))
    await harness.settle()

    expect(nodeReads()).toBe(before + 1)
    expect(harness.byTestId('sync-status')!.textContent).toContain('3 of 3')
  })

  it('ignores a change in another area', async () => {
    harness = await mountPage()
    const stream = openStream()
    await harness.settle()
    const before = nodeReads()

    stream.emit('serviceChange', serviceChange('CaseNote'))
    await harness.settle()

    expect(nodeReads()).toBe(before)
  })

  it('announces progress in a polite live region', async () => {
    nodes = [node('node-a', false), node('node-b', true)]
    harness = await mountPage()

    const status = harness.byTestId('sync-status')!

    expect(status.getAttribute('role')).toBe('status')
    expect(status.getAttribute('aria-live')).toBe('polite')
    expect(status.textContent).toContain('Synchronising')
    expect(status.textContent).toContain('1 of 2')
  })

  it('polls while the stream is closed and stops when it is open and nothing is pending', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] })
    harness = await mountPage()
    const initial = nodeReads()

    await vi.advanceTimersByTimeAsync(10_000)
    expect(nodeReads()).toBeGreaterThan(initial)

    openStream()
    await harness.settle()
    await vi.advanceTimersByTimeAsync(10_000)
    const open = nodeReads()

    await vi.advanceTimersByTimeAsync(30_000)
    expect(nodeReads()).toBe(open)
  })

  it('keeps polling with the stream open while a row is pending', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] })
    nodes = [node('node-a', true)]
    harness = await mountPage()
    openStream()
    await harness.settle()
    const before = nodeReads()

    await vi.advanceTimersByTimeAsync(10_000)

    expect(nodeReads()).toBeGreaterThan(before)
  })
})
