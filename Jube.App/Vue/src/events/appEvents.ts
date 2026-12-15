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

import { ref } from 'vue'
import type { QueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { affectedByCaseChange, isCaseScopedArea } from '../cases/caseKeys'
import { applyTarget } from './clientVersion'
import { openSharedStream } from './sharedStream'
import {
  firstRetryMilliseconds,
  maximumRetryMilliseconds,
  type StreamSource,
} from '../watcher/stream'

export const eventStreamPath = '/api/ServiceChange/Stream'

export type EventStreamStatus = 'idle' | 'connecting' | 'open' | 'closed'

export type ServiceOperation = 'created' | 'updated' | 'deleted' | 'unknown'

export interface ServiceChange {
  area: string
  kind: string
  operation: ServiceOperation
  at: string | null
  entityId: number | null
  subjectId: number | null
  version: number | null
  actor: string
  correlationId: string
}

export interface AppEventHandlers {
  client: QueryClient
  onNotification: (payload: unknown) => void
  onRevoked: () => void
  reload?: () => void
  onOther?: (type: string, payload: unknown) => void
}

export const eventStreamStatus = ref<EventStreamStatus>('idle')

type ServiceChangeListener = (change: ServiceChange) => void

const listeners = new Set<ServiceChangeListener>()

export function onServiceChange(listener: ServiceChangeListener): () => void {
  listeners.add(listener)

  return () => listeners.delete(listener)
}

const alsoChanged: Record<string, string[]> = { CaseSupervision: ['Case'] }

const familyPrefixes: [prefix: string, family: string][] = [
  ['Visualisation', 'visualisation'],
  ['Graph', 'graph'],
  ['Preservation', 'preservation'],
  ['Sanction', 'sanctions'],
  ['Svirfd', 'svirfd'],
  ['Exhaustive', 'exhaustive'],
  ['AdvancedAnalytics', 'analytics'],
  ['EntityAnalysisModelOverride', 'override'],
  ['RoleRegistry', 'permissions'],
  ['PermissionSpecification', 'permissions'],
  ['Dataset', 'datasets'],
]

export function familiesOf(area: string): string[] {
  return familyPrefixes.filter(([prefix]) => area.startsWith(prefix)).map(([, family]) => family)
}

const operations: ServiceOperation[] = ['created', 'updated', 'deleted']

export function operationOf(kind: unknown): ServiceOperation {
  if (typeof kind === 'number') return operations[kind] ?? 'unknown'

  const text = String(kind ?? '').toLowerCase()

  return operations.find((candidate) => candidate === text) ?? 'unknown'
}

function field<T>(value: Record<string, unknown>, name: string): T | undefined {
  const pascal = name[0]!.toUpperCase() + name.slice(1)

  return (value[name] ?? value[pascal]) as T | undefined
}

export function parseServiceChange(payload: unknown): ServiceChange | undefined {
  if (typeof payload !== 'object' || payload === null) return undefined

  const value = payload as Record<string, unknown>
  const area = field<string>(value, 'area')

  if (typeof area !== 'string') return undefined

  const kind = field(value, 'kind')
  const at = field<string>(value, 'at')

  return {
    area,
    kind: String(kind ?? ''),
    operation: operationOf(kind),
    at: typeof at === 'string' ? at : null,
    entityId: field<number>(value, 'entityId') ?? null,
    subjectId: field<number>(value, 'subjectId') ?? null,
    version: field<number>(value, 'version') ?? null,
    actor: String(field(value, 'actor') ?? ''),
    correlationId: String(field(value, 'correlationId') ?? ''),
  }
}

function parse(data: string): unknown {
  try {
    return JSON.parse(data)
  } catch {
    return undefined
  }
}

let source: StreamSource | undefined
let retryTimer: ReturnType<typeof setTimeout> | undefined
let retry = firstRetryMilliseconds
let running: AppEventHandlers | undefined

export function startAppEvents(handlers: AppEventHandlers): void {
  if (source || typeof EventSource === 'undefined') return

  running = handlers
  eventStreamStatus.value = 'connecting'

  const stream = openSharedStream(eventStreamPath, [
    'serviceChange',
    'build',
    'notification',
    'revoked',
  ]) as StreamSource & { onmessage: ((event: MessageEvent<string>) => void) | null }

  source = stream

  stream.onopen = () => {
    retry = firstRetryMilliseconds
    eventStreamStatus.value = 'open'
  }

  stream.onerror = () => {
    if (source !== stream) return

    if (stream.readyState !== EventSource.CLOSED) {
      eventStreamStatus.value = 'connecting'

      return
    }

    eventStreamStatus.value = 'closed'
    clearTimeout(retryTimer)
    retryTimer = setTimeout(() => {
      source = undefined
      startAppEvents(handlers)
    }, retry)
    retry = Math.min(retry * 2, maximumRetryMilliseconds)
  }

  stream.addEventListener('serviceChange', (event) => {
    const change = parseServiceChange(parse((event as MessageEvent<string>).data))

    if (!change) return

    if (change.subjectId !== null && isCaseScopedArea(change.area)) {
      void handlers.client.invalidateQueries({
        predicate: affectedByCaseChange(change.area, change.subjectId),
      })
    } else {
      for (const area of [change.area, ...(alsoChanged[change.area] ?? [])])
        void handlers.client.invalidateQueries({ queryKey: queryKeys.service(area) })
    }

    for (const family of familiesOf(change.area))
      void handlers.client.invalidateQueries({ queryKey: [family] })

    void handlers.client.invalidateQueries({ queryKey: queryKeys.integrityPendingAll() })

    for (const listener of listeners) listener(change)
  })

  stream.addEventListener('build', (event) => {
    applyTarget(
      (event as MessageEvent<string>).data.trim(),
      handlers.reload ?? (() => location.reload()),
    )
  })

  stream.addEventListener('notification', (event) => {
    handlers.onNotification(parse((event as MessageEvent<string>).data))
  })

  stream.addEventListener('revoked', () => {
    stopAppEvents()
    handlers.onRevoked()
  })

  stream.onmessage = (event) => {
    handlers.onOther?.('message', parse((event as MessageEvent<string>).data))
  }
}

export function pauseAppEvents(): () => void {
  const handlers = running

  stopAppEvents()

  return () => {
    if (handlers) startAppEvents(handlers)
  }
}

export function stopAppEvents(): void {
  running = undefined
  clearTimeout(retryTimer)
  retry = firstRetryMilliseconds
  source?.close()
  source = undefined
  eventStreamStatus.value = 'idle'
}
