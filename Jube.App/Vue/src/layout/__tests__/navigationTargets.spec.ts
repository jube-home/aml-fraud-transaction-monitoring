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
import type { Me } from '../../auth/me'
import { navigationTargets } from '../navigationTargets'
import type { MenuNode } from '../menuTree'

describe('navigationTargets', () => {
  it('lists every menu page once, however many places it appears', () => {
    const items: MenuNode[] = [
      { key: 'cases', labelKey: 'nav.cases', routeName: 'cases' },
      {
        key: 'group',
        labelKey: 'nav.admin',
        children: [
          { key: 'again', labelKey: 'nav.cases', routeName: 'cases' },
          { key: 'models', label: 'Models', routeName: 'models' },
        ],
      },
      { key: 'nothing', labelKey: 'nav.admin' },
    ]

    expect(navigationTargets(items, undefined).map((target) => target.routeName)).toEqual([
      'cases',
      'models',
    ])
  })

  it('adds the pages an administration hub offers to this person and nothing for a hub they may not open', () => {
    const me = { permissions: [], landlord: false } as unknown as Me
    const items: MenuNode[] = [
      { key: 'hub', labelKey: 'nav.admin', hub: 'platform' as MenuNode['hub'] },
    ]

    expect(navigationTargets(items, me)).toEqual([])
  })
})
