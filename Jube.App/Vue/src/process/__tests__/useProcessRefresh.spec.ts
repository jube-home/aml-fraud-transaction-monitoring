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
import { nextTick } from 'vue'
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { eventStreamStatus } from '../../events/appEvents'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { safetyNetMilliseconds, useProcessRefresh } from '../liveRefresh'

let hosted: HostedSetup<ReturnType<typeof useProcessRefresh>> | undefined

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  eventStreamStatus.value = 'idle'
  vi.restoreAllMocks()
})

function mount(caseId?: () => number | null) {
  const client = new QueryClient()
  const invalidate = vi.spyOn(client, 'invalidateQueries').mockResolvedValue()

  hosted = runInApp(() => useProcessRefresh(caseId), [[VueQueryPlugin, { queryClient: client }]])

  return { refresh: hosted.result.refresh, refreshing: hosted.result.refreshing, invalidate }
}

const keysOf = (invalidate: { mock: { calls: unknown[][] } }) =>
  invalidate.mock.calls.map((call) => (call[0] as { queryKey: readonly unknown[] }).queryKey)

describe('useProcessRefresh', () => {
  it('has a safety net of one minute', () => {
    expect(safetyNetMilliseconds).toBe(60_000)
  })

  it('refreshes the task, instance and search lists and nothing for a case when none is shown', async () => {
    const { refresh, invalidate } = mount()

    await refresh()

    expect(keysOf(invalidate)).toEqual([
      ['service', 'ProcessTask', 'list'],
      ['service', 'ProcessInstance'],
      ['service', 'ProcessSearch'],
    ])
  })

  it('also refreshes the decision and the case when a case is shown', async () => {
    const { refresh, invalidate } = mount(() => 9041)

    await refresh()

    const keys = keysOf(invalidate)

    expect(keys).toHaveLength(5)
    expect(keys).toContainEqual(['service', 'Case'])
  })

  it('is refreshing while the refresh runs and ignores a second request meanwhile', async () => {
    let release: () => void = () => {}
    const { refresh, refreshing, invalidate } = mount()

    invalidate.mockReturnValue(new Promise<void>((resolve) => (release = resolve)))

    const first = refresh()

    expect(refreshing.value).toBe(true)

    await refresh()

    expect(invalidate).toHaveBeenCalledTimes(3)

    release()
    await first

    expect(refreshing.value).toBe(false)
  })

  it('refreshes quietly when the event stream opens, and not when it was already open', async () => {
    const { invalidate } = mount()

    eventStreamStatus.value = 'open'
    await nextTick()
    expect(invalidate).toHaveBeenCalledTimes(3)

    eventStreamStatus.value = 'open'
    await nextTick()
    expect(invalidate).toHaveBeenCalledTimes(3)
  })

  it('refreshes only the shown case record when the event stream reopens', async () => {
    const { invalidate } = mount(() => 9041)

    eventStreamStatus.value = 'open'
    await nextTick()

    const keys = keysOf(invalidate)

    expect(keys).toContainEqual(['service', 'Case', 'detail', 9041])
    expect(keys).toContainEqual(['service', 'Case', 'summary', 9041])
    expect(keys).not.toContainEqual(['service', 'Case'])
  })

  it('does not refetch when the window gains focus or the tab becomes visible', () => {
    const { invalidate } = mount()

    window.dispatchEvent(new Event('focus'))
    document.dispatchEvent(new Event('visibilitychange'))

    expect(invalidate).not.toHaveBeenCalled()
  })

  it('stops watching the stream once its scope is disposed', async () => {
    const { invalidate } = mount()

    hosted!.unmount()
    hosted = undefined
    eventStreamStatus.value = 'open'
    await nextTick()

    expect(invalidate).not.toHaveBeenCalled()
  })
})
