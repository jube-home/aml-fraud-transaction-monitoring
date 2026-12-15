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
import { openSharedStream } from '../sharedStream'

class FakeSource {
  static all: FakeSource[] = []
  readyState = 0
  onopen: (() => void) | null = null
  onerror: (() => void) | null = null
  onmessage: unknown = null
  closed = false
  listeners = new Map<string, (event: unknown) => void>()

  constructor() {
    FakeSource.all.push(this)
  }

  addEventListener(type: string, listener: (event: unknown) => void) {
    this.listeners.set(type, listener)
  }

  close() {
    this.closed = true
  }
}

function locks() {
  let tail: Promise<unknown> = Promise.resolve()

  return {
    request: (_: string, options: { signal: AbortSignal }, run: () => Promise<void>) => {
      const next = tail.then(() => (options.signal.aborted ? undefined : run()))

      tail = next

      return next
    },
  }
}

const settle = () => new Promise((resolve) => setTimeout(resolve, 20))

describe('openSharedStream', () => {
  afterEach(() => {
    FakeSource.all = []
    vi.unstubAllGlobals()
  })

  it('opens one connection for two subscribers, relays events and hands over', async () => {
    vi.stubGlobal('EventSource', FakeSource)
    vi.stubGlobal('navigator', { locks: locks() })

    const first = openSharedStream('/s', ['change'])
    const second = openSharedStream('/s', ['change'])
    const received: string[] = []

    second.addEventListener('change', (event) => received.push(event.data))
    await settle()
    expect(FakeSource.all).toHaveLength(1)

    FakeSource.all[0]!.listeners.get('change')!({ data: 'one' })
    await settle()
    expect(received).toEqual(['one'])

    first.close()
    await settle()
    expect(FakeSource.all[0]!.closed).toBe(true)
    expect(FakeSource.all).toHaveLength(2)

    second.close()
  })
})
