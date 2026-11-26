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
import { channelText, kindText, modeText, outcomeText, prettyRows } from '../dispatchText'

const t = (key: string) => `t:${key}`

describe('kindText', () => {
  it.each([
    [1, 'form'],
    [2, 'macro'],
    [3, 'action'],
    [5, 'releaseHook'],
  ])('names kind %i as %s', (id, name) => {
    expect(kindText(t, id)).toBe(`t:caseDetail.messages.kind.${name}`)
  })

  it('names any other kind as a status', () => {
    expect(kindText(t, 4)).toBe('t:caseDetail.messages.kind.status')
    expect(kindText(t, 0)).toBe('t:caseDetail.messages.kind.status')
  })
})

describe('channelText', () => {
  it.each([
    [1, 'email'],
    [2, 'sms'],
    [3, 'post'],
  ])('names channel %i as %s', (id, name) => {
    expect(channelText(t, id)).toBe(`t:caseDetail.messages.channel.${name}`)
  })

  it('names any other channel as a get', () => {
    expect(channelText(t, 4)).toBe('t:caseDetail.messages.channel.get')
  })
})

describe('outcomeText', () => {
  it('names sent, failed and otherwise refused', () => {
    expect(outcomeText(t, 1)).toBe('t:caseDetail.messages.outcome.sent')
    expect(outcomeText(t, 2)).toBe('t:caseDetail.messages.outcome.failed')
    expect(outcomeText(t, 3)).toBe('t:caseDetail.messages.outcome.refused')
  })
})

describe('modeText', () => {
  it('names mode two as sql and every other mode as payload', () => {
    expect(modeText(t, 2)).toBe('t:caseDetail.messages.mode.sql')
    expect(modeText(t, 1)).toBe('t:caseDetail.messages.mode.payload')
  })
})

describe('prettyRows', () => {
  it('indents valid json by two spaces', () => {
    expect(prettyRows('[{"a":1}]')).toBe('[\n  {\n    "a": 1\n  }\n]')
  })

  it('returns an empty string for null and for an empty string', () => {
    expect(prettyRows(null)).toBe('')
    expect(prettyRows('')).toBe('')
  })

  it('returns text that is not json unchanged', () => {
    expect(prettyRows('not json')).toBe('not json')
  })
})
