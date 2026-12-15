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
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { actionButtonClass, actionRank, actionTone } from '../gridActionTones'

function sources(directory: string): string[] {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name)

    if (name === '__tests__' || name === 'generated') return []
    if (statSync(path).isDirectory()) return sources(path)

    return /\.(ts|vue)$/.test(name) ? [path] : []
  })
}

describe('the tone of a grid button', () => {
  it('is neutral for looking and moving, whatever the verb is called', () => {
    for (const id of [
      'open',
      'view',
      'peek',
      'show',
      'edit',
      'compare',
      'download',
      'review',
      'retract',
      'delete',
      'remove',
    ])
      expect(actionTone(id)).toBe('neutral')
  })

  it('is primary for the one act a row is on the page for', () => {
    for (const id of ['save', 'submit', 'resubmit', 'requeue'])
      expect(actionTone(id)).toBe('primary')
  })

  it('is success for an affirmative decision and error for risk only', () => {
    for (const id of ['approve', 'accept', 'activate', 'resume', 'release'])
      expect(actionTone(id)).toBe('success')

    for (const id of ['reject', 'revoke', 'stop', 'break']) expect(actionTone(id)).toBe('error')
  })

  it('maps to the theme classes and orders neutral first, error last', () => {
    expect(actionButtonClass('open')).toBe('btn btn-xs')
    expect(actionButtonClass('approve')).toBe('btn btn-xs btn-success')
    expect(actionRank('open')).toBeLessThan(actionRank('save'))
    expect(actionRank('save')).toBeLessThan(actionRank('reject'))
    expect(actionRank('delete')).toBe(actionRank('edit'))
  })

  it('cannot be chosen by a grid, because no grid source names a tone for an action', () => {
    const offenders = sources(join(__dirname, '..', '..'))
      .filter((path) => /id: '[a-z]+', label:[^\n]*tone:/.test(readFileSync(path, 'utf-8')))
      .map((path) => path.replace(/^.*\/src\//, 'src/'))

    expect(offenders).toEqual([])
  })
})
