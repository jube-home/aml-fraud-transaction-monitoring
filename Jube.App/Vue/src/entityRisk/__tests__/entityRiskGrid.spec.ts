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
import { dueColumns, tierBadge, tierTone } from '../entityRiskGrid'

const context = { t: (key: string) => key }

describe('the reviews due columns', () => {
  it('tones a tier high as error, medium as warning and low as success', () => {
    expect([tierTone(3), tierTone(2), tierTone(1)]).toEqual(['error', 'warning', 'success'])
    expect(tierBadge(3, context)).toEqual({ label: 'entityRisk.tiers.3', tone: 'error' })
  })

  it('splits the key into its name and value and cuts the review date to the day', () => {
    const columns = dueColumns(context)

    expect(columns.map((c) => c.field)).toEqual(['keyName', 'keyValue', 'tierId', 'reviewByDate'])
    expect(columns[3]!.format!('2026-03-04T00:00:00Z')).toBe('2026-03-04')
    expect(columns[3]!.format!(null)).toBe('')
    expect(columns[2]!.badge!(2)).toEqual({ label: 'entityRisk.tiers.2', tone: 'warning' })
  })
})
