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

import { describe, expect, it } from 'vitest'
import { nodeState, reasonReady, tallyNodes, type PlatformHoldNode } from '../platformHoldApi'
import { nodeColumns } from '../platformHoldGrid'

function node(instance: string, quiesced: boolean): PlatformHoldNode {
  return {
    instance,
    reportedDate: '2026-11-27T10:00:00Z',
    appliedVersion: 1,
    held: true,
    invokeInFlight: quiesced ? 0 : 2,
    jobsRunning: 0,
    requestsInFlight: 0,
    quiesced,
    stopped: false,
    notResponding: false,
  }
}

describe('tallyNodes', () => {
  it('is safe only when held with at least one node and every node quiesced', () => {
    expect(tallyNodes({ held: true, nodes: [node('a', true), node('b', true)] })).toEqual({
      total: 2,
      quiesced: 2,
      ignored: 0,
      safe: true,
    })
  })

  it('is not safe while any node is still working', () => {
    expect(tallyNodes({ held: true, nodes: [node('a', true), node('b', false)] })).toEqual({
      total: 2,
      quiesced: 1,
      ignored: 0,
      safe: false,
    })
  })

  it('does not count a stopped node or a node that is not responding', () => {
    const stopped = { ...node('c', false), stopped: true }
    const silent = { ...node('d', false), notResponding: true }

    expect(
      tallyNodes({ held: true, nodes: [node('a', true), node('b', true), stopped, silent] }),
    ).toEqual({ total: 2, quiesced: 2, ignored: 2, safe: true })
    expect(tallyNodes({ held: true, nodes: [node('a', false), stopped] })).toEqual({
      total: 1,
      quiesced: 0,
      ignored: 1,
      safe: false,
    })
  })

  it('is not safe when every node is ignored', () => {
    expect(tallyNodes({ held: true, nodes: [{ ...node('a', true), stopped: true }] })).toEqual({
      total: 0,
      quiesced: 0,
      ignored: 1,
      safe: false,
    })
  })

  it('names the state of a node, a stopped node taking precedence', () => {
    expect(nodeState(node('a', true))).toBe('live')
    expect(nodeState({ stopped: false, notResponding: true })).toBe('notResponding')
    expect(nodeState({ stopped: true, notResponding: true })).toBe('stopped')
  })

  it('is not safe when the platform is released, even if every node is idle', () => {
    expect(tallyNodes({ held: false, nodes: [node('a', true)] }).safe).toBe(false)
  })

  it('is not safe when no node has reported, and copes with nothing read yet', () => {
    expect(tallyNodes({ held: true, nodes: [] }).safe).toBe(false)
    expect(tallyNodes(undefined)).toEqual({ total: 0, quiesced: 0, ignored: 0, safe: false })
  })
})

describe('reasonReady', () => {
  it('needs some text of at most 500 characters', () => {
    expect(reasonReady('')).toBe(false)
    expect(reasonReady('   ')).toBe(false)
    expect(reasonReady('Moving the database')).toBe(true)
    expect(reasonReady('x'.repeat(500))).toBe(true)
    expect(reasonReady('x'.repeat(501))).toBe(false)
  })
})

describe('the node columns', () => {
  const columns = nodeColumns({
    t: (key) => key,
    dateTime: (value) => `at ${value}`,
    number: (value) => `#${value}`,
  })

  it('show the instance, its state, when it reported, whether it holds and whether it is quiesced, then the three counts', () => {
    expect(columns.map((column) => column.field)).toEqual([
      'instance',
      'state',
      'reportedDate',
      'held',
      'quiesced',
      'invokeInFlight',
      'jobsRunning',
      'requestsInFlight',
    ])
  })

  it('draws quiesced as a success badge and a working node as neutral', () => {
    const quiesced = columns.find((column) => column.field === 'quiesced')!

    expect(quiesced.badge!(true)).toEqual({ label: 'platformHold.yes', tone: 'success' })
    expect(quiesced.badge!(false)).toEqual({ label: 'platformHold.no', tone: 'neutral' })
  })

  it('draws a live node as success, a stopped node as a warning and a silent node as an error', () => {
    const state = columns.find((column) => column.field === 'state')!

    expect(state.badge!('live')).toEqual({ label: 'platformHold.stateLive', tone: 'success' })
    expect(state.badge!('stopped')).toEqual({ label: 'platformHold.stateStopped', tone: 'warning' })
    expect(state.badge!('notResponding')).toEqual({
      label: 'platformHold.stateNotResponding',
      tone: 'error',
    })
  })

  it('formats the date and the counts', () => {
    expect(columns[2]!.format!('2026-11-27T10:00:00Z')).toBe('at 2026-11-27T10:00:00Z')
    expect(columns[2]!.format!(null)).toBe('–')
    expect(columns[5]!.format!(2)).toBe('#2')
  })
})
