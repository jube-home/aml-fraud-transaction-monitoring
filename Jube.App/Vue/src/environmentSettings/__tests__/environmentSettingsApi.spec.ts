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
import {
  instanceLabel,
  overrideReady,
  overrideRequest,
  sourceLabelKey,
  sourceTone,
} from '../environmentSettingsApi'
import { settingColumns } from '../environmentSettingsGrid'

describe('overrideReady', () => {
  it('needs some text of at most 4,000 characters', () => {
    expect(overrideReady('')).toBe(false)
    expect(overrideReady('Host=db')).toBe(true)
    expect(overrideReady('x'.repeat(4000))).toBe(true)
    expect(overrideReady('x'.repeat(4001))).toBe(false)
  })

  it('does not trim, because a value is exactly what the landlord typed', () => {
    expect(overrideReady(' ')).toBe(true)
  })
})

describe('overrideRequest', () => {
  const setting = { instance: 'node-1', key: 'RespConnectionString', version: 4 }

  it('names the instance and key and sends the version it read', () => {
    expect(overrideRequest(setting, 'host:6379', false)).toEqual({
      instance: 'node-1',
      key: 'RespConnectionString',
      overrideValue: 'host:6379',
      allInstances: false,
      version: 4,
    })
  })

  it('clears with a null value and can apply to every instance', () => {
    expect(overrideRequest(setting, null, true)).toMatchObject({
      overrideValue: null,
      allInstances: true,
    })
  })
})

describe('the source of a running value', () => {
  it('names each source and tones an override as the one to notice', () => {
    expect(sourceLabelKey(3)).toBe('environmentSettings.sources.3')
    expect(sourceTone(1)).toBe('neutral')
    expect(sourceTone(2)).toBe('info')
    expect(sourceTone(3)).toBe('warning')
  })
})

describe('instanceLabel', () => {
  it('says the instance with its counts', () => {
    expect(
      instanceLabel(
        { instance: 'node-1', reportedDate: '', settingCount: 40, overrideCount: 2 },
        (key, named) => `${key} ${JSON.stringify(named)}`,
      ),
    ).toBe('environmentSettings.instanceOption {"instance":"node-1","settings":40,"overrides":2}')
  })
})

describe('the setting columns', () => {
  const columns = settingColumns({ t: (key) => key })

  it('show the setting, its running value, its source and its override, then an edit action', () => {
    expect(columns.map((column) => column.field)).toEqual([
      'key',
      'value',
      'sourceId',
      'overrideValue',
      '',
    ])
    expect(columns[4]!.actions!({})).toEqual([{ id: 'edit', label: 'environmentSettings.edit' }])
  })

  it('shows every value as it is, with a dash only where there is none, and never masks one', () => {
    const value = columns[1]!.format!

    expect(value('Host=db;Password=[@DbPassword@]')).toBe('Host=db;Password=[@DbPassword@]')
    expect(value('secret-looking-text')).toBe('secret-looking-text')
    expect(value(null)).toBe('–')
    expect(value('')).toBe('–')
  })

  it('draws the source as a badge', () => {
    expect(columns[2]!.badge!(3)).toEqual({
      label: 'environmentSettings.sources.3',
      tone: 'warning',
    })
  })
})
