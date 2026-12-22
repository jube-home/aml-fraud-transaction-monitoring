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

import { beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { fromServer } from '../fromServer'
import { useNotificationStore } from '../notifications'
import type { ServerNotification } from '../api'

const t = (key: string, named?: Record<string, unknown>): string =>
  named ? `${key}:${JSON.stringify(named)}` : key

function item(over: Partial<ServerNotification> = {}): ServerNotification {
  return {
    guid: 'g-1',
    kindId: 1,
    priorityId: 2,
    caseId: 42,
    argumentsJson: '{"dimension":3}',
    createdDate: '2026-11-10T10:00:00Z',
    read: false,
    ...over,
  }
}

beforeEach(() => {
  setActivePinia(createPinia())
})

describe('fromServer', () => {
  it('renders a service level breach with the case and the dimension', () => {
    const mapped = fromServer(item(), t)

    expect(mapped.id).toBe('g-1')
    expect(mapped.title).toContain('notifications.kinds.1')
    expect(mapped.title).toContain('notifications.dimensions.3')
    expect(mapped.caseId).toBe(42)
    expect(mapped.read).toBe(false)
  })

  it('maps high priority to a warning and anything lower to info', () => {
    expect(fromServer(item({ priorityId: 3 }), t).severity).toBe('warning')
    expect(fromServer(item({ priorityId: 2 }), t).severity).toBe('info')
  })

  it('tolerates missing or malformed arguments', () => {
    expect(fromServer(item({ argumentsJson: null }), t).title).toContain(
      'notifications.dimensions.0',
    )
    expect(fromServer(item({ argumentsJson: '{nope' }), t).title).toContain(
      'notifications.dimensions.0',
    )
  })

  it('renders a rescreen notification with its count and no case', () => {
    const mapped = fromServer(
      item({ kindId: 2, caseId: null, priorityId: 3, argumentsJson: '{"count":4,"run":9}' }),
      t,
    )

    expect(mapped.title).toContain('notifications.kinds.2')
    expect(mapped.title).toContain('"count":4')
    expect(mapped.severity).toBe('warning')
    expect(mapped.caseId).toBeUndefined()
  })

  it('renders a digest with the workflow and its counts', () => {
    const mapped = fromServer(
      item({
        kindId: 3,
        caseId: null,
        priorityId: 1,
        argumentsJson: '{"workflow":"Card fraud","open":3,"unassigned":2,"overdue":1,"closed":4}',
      }),
      t,
    )

    expect(mapped.title).toContain('notifications.kinds.3')
    expect(mapped.title).toContain('"workflow":"Card fraud"')
    expect(mapped.title).toContain('"overdue":1')
    expect(mapped.severity).toBe('info')
  })

  it('opens the case for a task notice that carries a case id', () => {
    const waiting = fromServer(
      item({
        kindId: 9,
        caseId: null,
        argumentsJson: '{"task":"Review","taskId":"t1","caseId":77}',
      }),
      t,
    )
    const overdue = fromServer(
      item({ kindId: 11, caseId: 5, argumentsJson: '{"task":"Review","taskId":"t1"}' }),
      t,
    )

    expect(waiting.caseId).toBe(77)
    expect(waiting.caseAction).toBe('step')
    expect(waiting.caseRef).toBe('t1')
    expect(waiting.route).toBeUndefined()
    expect(overdue.caseId).toBe(5)
    expect(overdue.route).toBeUndefined()
  })

  it('turns an overdue process task into a warning that opens the tasks page', () => {
    const mapped = fromServer(
      item({
        kindId: 11,
        caseId: null,
        argumentsJson: '{"task":"Review","taskId":"t1","caseId":null}',
      }),
      t,
    )

    expect(mapped.title).toContain('notifications.kinds.11')
    expect(mapped.severity).toBe('warning')
    expect(mapped.route).toBe('/tasks')
  })

  it('turns a decision that was not applied into a notice that names the action, the outcome and the reason', () => {
    const mapped = fromServer(
      item({
        kindId: 10,
        caseId: 12,
        argumentsJson: '{"caseId":12,"kind":1,"state":5,"detail":"Case changed"}',
      }),
      t,
    )

    expect(mapped.title).toContain('notifications.kinds.10')
    expect(mapped.title).toContain('caseDetail.decision.kinds.1')
    expect(mapped.title).toContain('caseDetail.decision.states.5')
    expect(mapped.title).toContain('Case changed')
    expect(mapped.caseId).toBe(12)
    expect(mapped.severity).toBe('warning')
  })

  it('shows a rejected decision as plain information', () => {
    const mapped = fromServer(
      item({
        kindId: 10,
        caseId: 12,
        argumentsJson: '{"caseId":12,"kind":2,"state":3,"detail":"No"}',
      }),
      t,
    )

    expect(mapped.severity).toBe('info')
  })

  it('turns a waiting process task into a notice that opens the tasks page', () => {
    const mapped = fromServer(
      item({ kindId: 9, caseId: null, argumentsJson: '{"task":"Review the case","taskId":"t1"}' }),
      t,
    )

    expect(mapped.title).toContain('notifications.kinds.9')
    expect(mapped.route).toBe('/tasks')
    expect(mapped.severity).toBe('info')
  })

  it('falls back for a kind it does not know', () => {
    expect(fromServer(item({ kindId: 99 }), t).title).toBe('notifications.kinds.unknown')
  })

  it('carries the read flag from the server', () => {
    expect(fromServer(item({ read: true }), t).read).toBe(true)
  })
})

describe('the store after a server load', () => {
  it('replaces its items so the server is the source of truth', () => {
    const store = useNotificationStore()

    store.replace([fromServer(item(), t), fromServer(item({ guid: 'g-2', read: true }), t)])
    expect(store.items.map((n) => n.id)).toEqual(['g-1', 'g-2'])
    expect(store.unread).toBe(1)

    store.replace([fromServer(item({ guid: 'g-3' }), t)])
    expect(store.items.map((n) => n.id)).toEqual(['g-3'])
  })

  it('keeps a pushed notification the server has not listed yet and drops it once listed', () => {
    const store = useNotificationStore()
    const pushed = { ...fromServer(item({ guid: 'g-9' }), t) }

    store.receive(pushed)
    store.replace([fromServer(item({ guid: 'g-3' }), t)])
    expect(store.items.map((n) => n.id)).toEqual(['g-9', 'g-3'])

    store.replace([fromServer(item({ guid: 'g-9', read: true }), t)])
    expect(store.items.map((n) => n.id)).toEqual(['g-9'])
    expect(store.unread).toBe(0)

    store.replace([])
    expect(store.items).toEqual([])
  })
})

describe('report notifications', () => {
  it.each([6, 7, 8])('kind %i opens the case the report belongs to', (kindId) => {
    const shown = fromServer(
      item({ kindId, caseId: null, argumentsJson: '{"caseId":77,"detail":"approved"}' }),
      t,
    )

    expect(shown.caseId).toBe(77)
  })

  it.each([
    [7, '{"caseId":77,"detailId":1}', 'caseDetail.reports.approved'],
    [7, '{"caseId":77,"detailId":2}', 'caseDetail.reports.rejected'],
    [8, '{"caseId":77,"detailId":3}', 'caseDetail.reports.kinds.3'],
    [7, '{"caseId":77,"detail":"Approved"}', 'caseDetail.reports.approved'],
    [8, '{"caseId":77,"detail":"InformationRequested"}', 'caseDetail.reports.kinds.3'],
    [8, '{"caseId":77,"detail":"Rejected"}', 'caseDetail.reports.kinds.2'],
  ])('kind %i words the detail %s from the locale', (kindId, argumentsJson, key) => {
    const shown = fromServer(item({ kindId, caseId: null, argumentsJson }), t)

    expect(shown.title).toContain(`"detail":"${key}"`)
  })

  it('opens nothing when the report names no case', () => {
    expect(
      fromServer(item({ kindId: 6, caseId: null, argumentsJson: '{}' }), t).caseId,
    ).toBeUndefined()
  })

  it('tells the previous holder who took the case over and why, and opens the case', () => {
    const shown = fromServer(
      item({
        kindId: 12,
        caseId: 9041,
        argumentsJson: '{"caseId":9041,"user":"sam","reason":"On leave"}',
      }),
      t,
    )

    expect(shown.title).toContain('notifications.kinds.12')
    expect(shown.title).toContain('"user":"sam"')
    expect(shown.title).toContain('"reason":"On leave"')
    expect(shown.severity).toBe('warning')
    expect(shown.caseId).toBe(9041)
  })

  it('tells an approver who asked for which sanction exemption and carries no case', () => {
    const shown = fromServer(
      item({
        kindId: 13,
        caseId: null,
        argumentsJson: '{"user":"sam","name":"Ivan Petrov","id":4}',
      }),
      t,
    )

    expect(shown.title).toContain('notifications.kinds.13')
    expect(shown.title).toContain('"user":"sam"')
    expect(shown.title).toContain('"name":"Ivan Petrov"')
    expect(shown.severity).toBe('info')
    expect(shown.caseId).toBeUndefined()
  })
})
