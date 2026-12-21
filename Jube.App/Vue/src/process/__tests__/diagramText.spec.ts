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
import { renderMessage, stateBadge, stateLine, type Translate } from '../diagramText'

const t: Translate = (key, params) =>
  params === undefined ? key : `${key}${JSON.stringify(params)}`

describe('renderMessage', () => {
  it('translates a message without parameters by its key alone', () => {
    expect(renderMessage(t, { key: 'a.b' })).toBe('a.b{}')
  })

  it('passes plain parameters through and renders nested messages first', () => {
    expect(
      renderMessage(t, {
        key: 'outer',
        params: { n: 2, inner: { key: 'inner', params: { x: 'y' } } },
      }),
    ).toBe('outer{"n":2,"inner":"inner{\\"x\\":\\"y\\"}"}')
  })
})

describe('stateLine', () => {
  const locale = 'en'

  it('says pending and skipped steps are so, with no further detail', () => {
    expect(stateLine(t, { state: 'pending' }, locale)).toBe('processDiagram.states.pending')
    expect(stateLine(t, { state: 'skipped' }, locale)).toBe('processDiagram.states.skipped')
  })

  it('says a done step without a time just finished', () => {
    expect(stateLine(t, { state: 'done' }, locale)).toBe('processDiagram.states.doneNow')
  })

  it('says how long ago a done step ended', () => {
    const endedAt = new Date(Date.now() - 10 * 60_000).toISOString()

    expect(stateLine(t, { state: 'done', endedAt }, locale)).toBe(
      'processDiagram.states.done{"duration":"10 minutes"}',
    )
  })

  it('carries the failure message when a step failed and a plain line when none is known', () => {
    expect(stateLine(t, { state: 'failed', failure: 'boom' }, locale)).toBe(
      'processDiagram.states.failed{"message":"boom"}',
    )
    expect(stateLine(t, { state: 'failed' }, locale)).toBe('processDiagram.states.failedPlain')
  })

  it.each([
    [
      { waitingKind: 'role', waitingName: 'Analyst' },
      'processDiagram.states.waitingRole{"name":"Analyst"}',
    ],
    [
      { waitingKind: 'person', waitingName: 'Ada' },
      'processDiagram.states.waitingPerson{"name":"Ada"}',
    ],
    [{ waitingKind: 'role', waitingName: '' }, 'processDiagram.states.waiting'],
    [{ waitingKind: 'timer' }, 'processDiagram.states.waitingTimer'],
    [{ waitingKind: 'message' }, 'processDiagram.states.waitingMessage'],
    [{ waitingKind: null }, 'processDiagram.states.waiting'],
  ] as const)('says who a waiting step waits on for %j', (detail, expected) => {
    expect(stateLine(t, { state: 'waiting', ...detail }, locale)).toBe(expected)
  })

  it('adds when the wait began and is due, and the overdue flag only when asked for', () => {
    const detail = {
      state: 'waiting',
      waitingKind: 'timer',
      since: '2026-03-01T10:00:00Z',
      due: '2026-03-02T10:00:00Z',
      overdue: true,
    } as const
    const line = stateLine(t, detail, locale)

    expect(line).toContain(
      'processDiagram.states.waitingTimer, processDiagram.states.since{"when":',
    )
    expect(line).toContain('processDiagram.states.due{"when":')
    expect(line).not.toContain('overdue')
    expect(stateLine(t, detail, locale, true).endsWith(', processDiagram.states.overdue')).toBe(
      true,
    )
  })
})

describe('stateBadge', () => {
  it('gives every element state its own badge class', () => {
    expect(stateBadge).toEqual({
      pending: 'badge-ghost',
      waiting: 'badge-info',
      done: 'badge-success',
      failed: 'badge-error',
      skipped: 'badge-neutral',
    })
  })
})
