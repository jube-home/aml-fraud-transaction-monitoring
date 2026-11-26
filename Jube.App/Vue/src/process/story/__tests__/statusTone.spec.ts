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
  statusApproved,
  statusDraft,
  statusPending,
  statusRejected,
  statusRetired,
  statusSuperseded,
} from '../../processApi'
import { statusTone } from '../statusTone'

describe('statusTone', () => {
  it.each([
    ['approved', statusApproved, 'success'],
    ['pending', statusPending, 'warning'],
    ['rejected', statusRejected, 'error'],
    ['draft', statusDraft, 'info'],
    ['retired', statusRetired, 'neutral'],
    ['superseded', statusSuperseded, 'neutral'],
    ['unknown', 99, 'neutral'],
  ])('gives a %s definition the %s tone', (_name, status, tone) => {
    expect(statusTone(status)).toBe(tone)
  })
})
