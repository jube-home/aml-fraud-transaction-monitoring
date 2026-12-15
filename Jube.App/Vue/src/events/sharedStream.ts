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

import type { StreamSource } from '../watcher/stream'
import type { SharedStreamMessage } from './models/sharedStreamMessage'

const connecting = 0
const open = 1
const closed = 2

type Listener = (event: MessageEvent<string>) => void

export function openSharedStream(url: string, types: readonly string[]): StreamSource {
  if (
    typeof BroadcastChannel === 'undefined' ||
    typeof navigator === 'undefined' ||
    !navigator.locks
  ) {
    return new EventSource(url, { withCredentials: true }) as StreamSource
  }

  const channel = new BroadcastChannel(`jube-stream:${url}`)
  const listeners = new Map<string, Set<Listener>>()
  const abort = new AbortController()
  const retained = new Map<string, string>()
  let real: EventSource | undefined
  let release: (() => void) | undefined
  let stopped = false

  const stream: StreamSource & { onmessage: Listener | null } = {
    readyState: connecting,
    onopen: null,
    onerror: null,
    onmessage: null,
    addEventListener(type, listener) {
      const set = listeners.get(type) ?? new Set<Listener>()

      set.add(listener)
      listeners.set(type, set)
    },
    close() {
      stopped = true
      stream.readyState = closed
      abort.abort()
      real?.close()
      real = undefined
      release?.()
      channel.close()
    },
  }

  function deliver(message: SharedStreamMessage): void {
    if (stopped) return

    if (message.kind === 'state') {
      const changed = stream.readyState !== message.readyState

      stream.readyState = message.readyState

      if (message.readyState === open) {
        if (changed) stream.onopen?.(new Event('open'))
      } else stream.onerror?.(new Event('error'))
    } else if (message.kind === 'event') {
      const event = new MessageEvent<string>(message.type, { data: message.data })

      if (message.type === 'message') stream.onmessage?.(event)
      else for (const listener of listeners.get(message.type) ?? []) listener(event)
    }
  }

  function publish(message: SharedStreamMessage): void {
    if (stopped) return

    channel.postMessage(message)
    deliver(message)
  }

  channel.onmessage = ({ data }: MessageEvent<SharedStreamMessage>) => {
    if (data.kind !== 'hello') {
      if (!real) deliver(data)

      return
    }

    if (!real) return

    channel.postMessage({ kind: 'state', readyState: real.readyState })

    for (const [type, value] of retained) channel.postMessage({ kind: 'event', type, data: value })
  }

  function lead(): Promise<void> {
    if (stopped) return Promise.resolve()

    publish({ kind: 'state', readyState: connecting })

    const source = new EventSource(url, { withCredentials: true })

    real = source
    source.onopen = () => publish({ kind: 'state', readyState: open })
    source.onerror = () => publish({ kind: 'state', readyState: source.readyState })
    source.onmessage = (event: MessageEvent<string>) =>
      publish({ kind: 'event', type: 'message', data: event.data })

    for (const type of types) {
      source.addEventListener(type, (event) => {
        const { data } = event as MessageEvent<string>

        if (type === 'build') retained.set(type, data)

        publish({ kind: 'event', type, data })
      })
    }

    return new Promise<void>((resolve) => (release = resolve))
  }

  channel.postMessage({ kind: 'hello' })
  void navigator.locks.request(`jube-stream:${url}`, { signal: abort.signal }, lead).catch(() => {})

  return stream
}
