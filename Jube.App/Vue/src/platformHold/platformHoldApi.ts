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

import { useApi } from '../api/useApi'

export interface PlatformHoldNode {
  instance: string
  reportedDate: string
  appliedVersion: number
  held: boolean
  invokeInFlight: number
  jobsRunning: number
  requestsInFlight: number
  quiesced: boolean
  stopped: boolean
  notResponding: boolean
}

export type PlatformHoldNodeState = 'live' | 'stopped' | 'notResponding'

export interface PlatformHoldState {
  held: boolean
  reason: string | null
  version: number
  updatedDate: string | null
  updatedUser: string | null
  nodes: PlatformHoldNode[]
}

export interface PlatformHoldStatus {
  held: boolean
}

export interface PlatformHoldRequest {
  held: boolean
  reason: string | null
  version: number | null
}

export const platformHoldKey = ['service', 'PlatformHold'] as const
export const platformHoldStatusKey = ['service', 'PlatformHold', 'Status'] as const
export const nodeRefreshInterval = 3000
export const statusRefreshInterval = 3000
export const shellStatusInterval = 10_000
export const reasonLimit = 500

const base = '/api/PlatformHold'

export const platformHoldApi = {
  get: () => useApi<PlatformHoldState>(base),
  status: () => useApi<PlatformHoldStatus>(`${base}/Status`, { anonymous: true }),
  set: (request: PlatformHoldRequest) =>
    useApi<PlatformHoldState>(base, { method: 'PUT', body: request }),
}

export interface NodeTally {
  total: number
  quiesced: number
  ignored: number
  safe: boolean
}

export function nodeState(
  node: Pick<PlatformHoldNode, 'stopped' | 'notResponding'>,
): PlatformHoldNodeState {
  if (node.stopped) return 'stopped'

  return node.notResponding ? 'notResponding' : 'live'
}

export function tallyNodes(
  state: Pick<PlatformHoldState, 'held' | 'nodes'> | undefined,
): NodeTally {
  const live = (state?.nodes ?? []).filter((node) => nodeState(node) === 'live')
  const quiesced = live.filter((node) => node.quiesced).length

  return {
    total: live.length,
    quiesced,
    ignored: (state?.nodes.length ?? 0) - live.length,
    safe: state?.held === true && live.length > 0 && quiesced === live.length,
  }
}

export function reasonReady(reason: string): boolean {
  const text = reason.trim()

  return text.length > 0 && text.length <= reasonLimit
}
