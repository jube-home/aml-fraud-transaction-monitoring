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
import { adminCardKinds, adminHubs } from '../adminHubs'
import { visibleCards, visibleMenu } from '../menu'
import { menuTree, type MenuNode } from '../menuTree'

function me(overrides: Partial<Me>): Me {
  return {
    userName: 'alex',
    landlord: false,
    permissions: [],
    tenantRegistryId: 1,
    canChangePassword: true,
    askJoobyInference: true,
    svirfd: false,
    processEngine: true,
    sessionExpiry: null,
    ...overrides,
  }
}

const keys = (value: Me | undefined): string[] =>
  visibleMenu(value)
    .map((node) => node.key)
    .filter((key) => key !== 'askJooby')

function flatten(nodes: MenuNode[]): MenuNode[] {
  return nodes.flatMap((node) => [node, ...flatten(node.children ?? [])])
}

const keysUnder = (value: Me, key: string): string[] =>
  flatten(visibleMenu(value).find((node) => node.key === key)?.children ?? []).map(
    (node) => node.key,
  )

describe('visibleMenu', () => {
  it('offers Ask Jooby to every signed-in user', () => {
    expect(visibleMenu(me({})).map((node) => node.key)).toEqual(['askJooby'])
    expect(visibleMenu(undefined)).toEqual([])
  })

  it('shows nothing else before the user is known or without permissions', () => {
    expect(keys(undefined)).toEqual([])
    expect(keys(me({}))).toEqual([])
  })

  it('shows a top-level entry only for a permission that grants it', () => {
    expect(keys(me({ permissions: [1, 29, 3, 4] }))).toEqual(['cases', 'models', 'sanctions'])
  })

  it('offers Models as one entry that opens the journey, with no tree under it', () => {
    const models = visibleMenu(me({ permissions: [6] })).find((node) => node.key === 'models')

    expect(models?.routeName).toBe('models')
    expect(models?.children).toBeUndefined()
  })

  it('lets Lists and Dictionary permissions reach Models, where they are now cards', () => {
    expect(keys(me({ permissions: [3] }))).toEqual(['models'])
    expect(keys(me({ permissions: [4] }))).toEqual(['models'])
  })

  it('lets the Sample permission reach Models, where the sample is a card', () => {
    expect(keys(me({ permissions: [40] }))).toEqual(['models'])
  })

  it('lets the Test request permission reach Models, where the test request is a card', () => {
    expect(keys(me({ permissions: [97] }))).toEqual(['models'])
  })

  it('opens Administration for Author Graph alone, showing the page it grants', () => {
    expect(keysUnder(me({ permissions: [50] }), 'admin')).toEqual(['admin-hub-data'])
  })

  it('has no Advanced Analytics entry of its own, because it lives under a model', () => {
    expect(keys(me({ permissions: [47] }))).toEqual(['models'])
  })

  it('shows a group only with the children its permissions allow', () => {
    expect(keysUnder(me({ permissions: [35] }), 'admin')).toEqual(['admin-hub-platform'])
    expect(keysUnder(me({ permissions: [38] }), 'admin')).toEqual(['admin-hub-governance'])
    expect(keysUnder(me({ permissions: [49] }), 'admin')).toEqual(['admin-hub-data'])
    expect(keysUnder(me({ permissions: [85] }), 'admin')).toEqual(['admin-hub-processes'])
  })

  it('hides a group none of whose children are allowed', () => {
    expect(keys(me({ permissions: [99] }))).toEqual([])
  })

  it('gives a landlord the hubs that hold landlord-only cards', () => {
    expect(keysUnder(me({ landlord: true, permissions: [34] }), 'admin')).toEqual([
      'admin-hub-platform',
      'admin-hub-data',
      'admin-hub-askJooby',
    ])
  })

  it('keeps the landlord-only cards from everyone else', () => {
    const found = keysUnder(me({ permissions: [34, 35, 36] }), 'admin')

    expect(found).toEqual(['admin-hub-platform'])
    expect(
      visibleCards(adminHubs[0]!, me({ permissions: [34, 35, 36] })).map((card) => card.key),
    ).toEqual(['security'])
  })

  it('has no menu item for tasks, since they are worked from the case', () => {
    expect(keys(me({ permissions: [83] }))).toEqual([])
    expect(keys(me({ permissions: [1, 83] }))).not.toContain('process-tasks')
  })

  it('keeps Administration to five hubs, each a routed page with no children', () => {
    const entries = visibleMenu(
      me({ landlord: true, permissions: Array.from({ length: 90 }, (_, i) => i + 1) }),
    ).find((node) => node.key === 'admin')?.children

    expect(entries?.map((node) => node.routeName)).toEqual([
      'adminHubPlatform',
      'adminHubData',
      'adminHubGovernance',
      'adminHubProcesses',
      'adminHubAskJooby',
    ])
    expect(entries?.every((node) => node.routeName && !node.children)).toBe(true)
  })

  it('puts every former Administration page on exactly one hub card', () => {
    const cards = adminHubs.flatMap((hub) => hub.cards.map((card) => card.routeName))

    expect(new Set(cards).size).toBe(cards.length)
    expect(cards).toEqual(
      expect.arrayContaining([
        'adminTenants',
        'adminSecurity',
        'adminFirstResponder',
        'adminPerformance',
        'adminPlatformHold',
        'adminEnvironmentSettings',
        'adminGraphs',
        'adminTelemetry',
        'adminSanctionsLoader',
        'adminPreservation',
        'adminProcesses',
        'adminProcessStatus',
        'adminProcessMap',
        'adminProcessInstances',
        'adminQueue',
        'adminReplay',
        'adminEntityRisk',
        'adminErasure',
        'adminWorkingHours',
        'adminAskJoobySettings',
        'adminAskJoobyConversations',
        'adminAskJoobyModelBenchmark',
      ]),
    )
  })

  it('draws the cards of each hub in the order the work runs, definitions before reports before tools', () => {
    const order = Object.fromEntries(
      adminHubs.map((hub) => [hub.key, hub.cards.map((card) => card.key)]),
    )

    expect(order).toEqual({
      platform: [
        'tenants',
        'security',
        'environmentSettings',
        'telemetry',
        'firstResponder',
        'performance',
        'platformHold',
      ],
      data: ['graphs', 'queue', 'sanctionsLoader'],
      governance: ['preservation', 'erasure', 'entityRisk', 'replay'],
      processes: ['definitions', 'workingHours', 'instances', 'status', 'map'],
      askJooby: ['askJoobySettings', 'askJoobyConversations', 'askJoobyModelBenchmark'],
    })

    for (const hub of adminHubs) {
      const kinds = hub.cards.map((card) => adminCardKinds.indexOf(card.kind))

      expect(kinds).toEqual([...kinds].sort((a, b) => a - b))
    }
  })

  it('keeps the main menu in the order of the day, from daily work to administration', () => {
    expect(menuTree.map((node) => node.key)).toEqual([
      'askJooby',
      'cases',
      'models',
      'visualisation',
      'graph',
      'sanctions',
      'svirfd',
      'watcher',
      'admin',
    ])
  })

  it('shows a card only to a person who may see its page', () => {
    const processes = adminHubs.find((hub) => hub.key === 'processes')!
    const keysFor = (permissions: number[]) =>
      visibleCards(processes, me({ permissions })).map((card) => card.key)

    expect(keysFor([82])).toEqual(['instances', 'map'])
    expect(keysFor([86])).toEqual(['status'])
    expect(keysFor([81])).toEqual(['definitions'])
    expect(keysFor([44])).toEqual(['definitions'])
    expect(keysFor([])).toEqual([])
    expect(visibleCards(processes, undefined)).toEqual([])
  })

  it('opens the one Ask Jooby conversations card to a reader of runs, a controller of runs or a reader of conversations', () => {
    const hub = adminHubs.find((entry) => entry.key === 'askJooby')!
    const card = hub.cards.find((entry) => entry.key === 'askJoobyConversations')!

    expect(card.permissions).toEqual([89, 90, 91])
    expect(card.alsoRoutes).toEqual(['adminAskJoobyRun'])
    expect(hub.cards.some((entry) => entry.routeName === 'adminAskJoobyRuns')).toBe(false)

    for (const permission of [89, 90, 91]) {
      expect(
        visibleCards(hub, me({ permissions: [permission] })).map((entry) => entry.key),
      ).toEqual(['askJoobyConversations'])
    }
  })
})
