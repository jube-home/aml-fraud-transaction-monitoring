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

import { afterEach, describe, expect, it } from 'vitest'
import type { Me } from '../../auth/me'
import { notePlatformHold } from '../../platformHold/platformHoldState'
import { adminHubs } from '../adminHubs'
import { visibleCards, visibleMenu } from '../menu'
import { navigationTargets } from '../navigationTargets'
import type { MenuNode } from '../menuTree'

function me(overrides: Partial<Me>): Me {
  return {
    userName: 'alex',
    landlord: false,
    permissions: [],
    tenantRegistryId: 1,
    canChangePassword: true,
    askJoobyInference: true,
    svirfd: true,
    processEngine: true,
    sessionExpiry: null,
    ...overrides,
  }
}

const everything = Array.from({ length: 95 }, (_, index) => index + 1)

function flatten(nodes: MenuNode[]): MenuNode[] {
  return nodes.flatMap((node) => [node, ...flatten(node.children ?? [])])
}

const platform = adminHubs.find((hub) => hub.key === 'platform')!

afterEach(() => notePlatformHold(false))

describe('the menu of a platform that is not held', () => {
  it('offers the landlord the two pages beside the rest of the platform cards', () => {
    const keys = visibleCards(platform, me({ landlord: true })).map((card) => card.key)

    expect(keys).toContain('platformHold')
    expect(keys).toContain('environmentSettings')
    expect(keys).toContain('tenants')
  })

  it('does not offer them to anyone else', () => {
    const keys = visibleCards(platform, me({ permissions: everything })).map((card) => card.key)

    expect(keys).not.toContain('platformHold')
    expect(keys).not.toContain('environmentSettings')
  })

  it('keeps the full menu', () => {
    const keys = visibleMenu(me({ landlord: true, permissions: everything })).map(
      (node) => node.key,
    )

    expect(keys).toContain('cases')
    expect(keys).toContain('models')
    expect(keys).toContain('admin')
  })
})

describe('the menu of a held platform', () => {
  it('cuts the cards of every hub to the two pages', () => {
    const landlord = me({ landlord: true, permissions: everything })

    for (const hub of adminHubs) {
      const keys = visibleCards(hub, landlord, true).map((card) => card.key)

      expect(keys).toEqual(hub.key === 'platform' ? ['environmentSettings', 'platformHold'] : [])
    }
  })

  it('cuts the menu to Administration and the Platform hub, and nothing else', () => {
    const items = visibleMenu(me({ landlord: true, permissions: everything }), true)

    expect(items.map((node) => node.key)).toEqual(['admin'])
    expect(items[0]!.children!.map((node) => node.routeName)).toEqual(['adminHubPlatform'])
  })

  it('shows a user who is not the landlord no menu at all, even with every permission', () => {
    expect(visibleMenu(me({ permissions: everything }), true)).toEqual([])
  })

  it('reads the held state of the client when none is given', () => {
    const landlord = me({ landlord: true, permissions: everything })

    notePlatformHold(true)

    expect(visibleMenu(landlord).map((node) => node.key)).toEqual(['admin'])
    expect(visibleCards(platform, landlord).map((card) => card.key)).toEqual([
      'environmentSettings',
      'platformHold',
    ])
  })

  it('offers the command palette and the page targets only the two pages and the hub', () => {
    const landlord = me({ landlord: true, permissions: everything })

    notePlatformHold(true)

    const targets = navigationTargets(visibleMenu(landlord), landlord).map(
      (target) => target.routeName,
    )

    expect(targets.sort()).toEqual(
      ['adminEnvironmentSettings', 'adminHubPlatform', 'adminPlatformHold'].sort(),
    )
    expect(flatten(visibleMenu(landlord)).some((node) => node.routeName === 'cases')).toBe(false)
  })
})
