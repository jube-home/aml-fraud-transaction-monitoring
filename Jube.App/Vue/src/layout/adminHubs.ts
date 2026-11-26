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

import type { Component } from 'vue'
import {
  Activity,
  Archive,
  BarChart3,
  Building2,
  ClipboardCheck,
  Clock,
  Database,
  Download,
  Eraser,
  GitBranch,
  GitMerge,
  History,
  Inbox,
  ListTree,
  Map,
  MessagesSquare,
  SlidersHorizontal,
  Scale,
  Server,
  ShieldAlert,
  ShieldCheck,
  Radio,
  Waypoints,
  Webhook,
  Workflow,
} from 'lucide-vue-next'
import type { LandlordRule } from './menuTree'

export type AdminHubKey = 'platform' | 'data' | 'governance' | 'processes' | 'askJooby'

export type AdminCardKind = 'records' | 'reports' | 'tools'

export interface AdminHubCard {
  key: string
  labelKey: string
  hintKey: string
  icon: Component
  routeName: string
  kind: AdminCardKind
  permissions?: number[]
  landlord?: LandlordRule
  alsoRoutes?: string[]
}

export interface AdminHub {
  key: AdminHubKey
  labelKey: string
  hintKey: string
  icon: Component
  routeName: string
  cards: AdminHubCard[]
}

export const adminCardKinds: AdminCardKind[] = ['records', 'reports', 'tools']

export const adminHubs: AdminHub[] = [
  {
    key: 'platform',
    labelKey: 'nav.adminHubPlatform',
    hintKey: 'adminHub.hubs.platform',
    icon: Server,
    routeName: 'adminHubPlatform',
    cards: [
      {
        key: 'tenants',
        labelKey: 'nav.adminTenants',
        hintKey: 'adminHub.cards.tenants',
        icon: Building2,
        routeName: 'adminTenants',
        kind: 'records',
        landlord: 'only',
      },
      {
        key: 'security',
        labelKey: 'nav.adminSecurity',
        hintKey: 'adminHub.cards.security',
        icon: ShieldCheck,
        routeName: 'adminSecurity',
        kind: 'records',
        permissions: [34, 35, 36],
        landlord: 'any',
      },
      {
        key: 'telemetry',
        labelKey: 'nav.adminTelemetry',
        hintKey: 'adminHub.cards.telemetry',
        icon: Radio,
        routeName: 'adminTelemetry',
        kind: 'records',
        landlord: 'only',
      },
      {
        key: 'performance',
        labelKey: 'nav.adminPerformance',
        hintKey: 'adminHub.cards.performance',
        icon: Activity,
        routeName: 'adminPerformance',
        kind: 'reports',
        landlord: 'only',
      },
    ],
  },
  {
    key: 'data',
    labelKey: 'nav.adminHubData',
    hintKey: 'adminHub.hubs.data',
    icon: Database,
    routeName: 'adminHubData',
    cards: [
      {
        key: 'visualisations',
        labelKey: 'nav.adminVisualisations',
        hintKey: 'adminHub.cards.visualisations',
        icon: BarChart3,
        routeName: 'adminVisualisations',
        kind: 'records',
        permissions: [31, 32, 33],
      },
      {
        key: 'graphs',
        labelKey: 'nav.adminGraphs',
        hintKey: 'adminHub.cards.graphs',
        icon: Waypoints,
        routeName: 'adminGraphs',
        kind: 'records',
        permissions: [50],
      },
      {
        key: 'queue',
        labelKey: 'nav.adminQueue',
        hintKey: 'adminHub.cards.queue',
        icon: Inbox,
        routeName: 'adminQueue',
        kind: 'reports',
        permissions: [6],
      },
      {
        key: 'sanctionsLoader',
        labelKey: 'nav.adminSanctionsLoader',
        hintKey: 'adminHub.cards.sanctionsLoader',
        icon: Download,
        routeName: 'adminSanctionsLoader',
        kind: 'tools',
        landlord: 'only',
      },
      {
        key: 'resolution',
        labelKey: 'nav.adminResolution',
        hintKey: 'adminHub.cards.resolution',
        icon: GitMerge,
        routeName: 'adminResolution',
        kind: 'tools',
        permissions: [49, 51],
      },
    ],
  },
  {
    key: 'governance',
    labelKey: 'nav.adminHubGovernance',
    hintKey: 'adminHub.hubs.governance',
    icon: Scale,
    routeName: 'adminHubGovernance',
    cards: [
      {
        key: 'governance',
        labelKey: 'nav.adminGovernance',
        hintKey: 'adminHub.cards.governance',
        icon: ClipboardCheck,
        routeName: 'adminGovernance',
        kind: 'reports',
        permissions: [6],
      },
      {
        key: 'preservation',
        labelKey: 'nav.adminPreservation',
        hintKey: 'adminHub.cards.preservation',
        icon: Archive,
        routeName: 'adminPreservation',
        kind: 'tools',
        permissions: [38],
      },
      {
        key: 'erasure',
        labelKey: 'nav.adminErasure',
        hintKey: 'adminHub.cards.erasure',
        icon: Eraser,
        routeName: 'adminErasure',
        kind: 'tools',
        permissions: [78, 79],
      },
      {
        key: 'entityRisk',
        labelKey: 'nav.adminEntityRisk',
        hintKey: 'adminHub.cards.entityRisk',
        icon: ShieldAlert,
        routeName: 'adminEntityRisk',
        kind: 'tools',
        permissions: [18, 80],
      },
      {
        key: 'replay',
        labelKey: 'nav.adminReplay',
        hintKey: 'adminHub.cards.replay',
        icon: History,
        routeName: 'adminReplay',
        kind: 'tools',
        permissions: [18],
      },
    ],
  },
  {
    key: 'processes',
    labelKey: 'nav.adminHubProcesses',
    hintKey: 'adminHub.hubs.processes',
    icon: Workflow,
    routeName: 'adminHubProcesses',
    cards: [
      {
        key: 'definitions',
        labelKey: 'nav.adminProcesses',
        hintKey: 'adminHub.cards.processDefinitions',
        icon: Workflow,
        routeName: 'adminProcesses',
        kind: 'records',
        permissions: [44, 81],
      },
      {
        key: 'hooks',
        labelKey: 'nav.adminProcessHooks',
        hintKey: 'adminHub.cards.processHooks',
        icon: Webhook,
        routeName: 'adminProcessHooks',
        kind: 'records',
        permissions: [85],
      },
      {
        key: 'workingHours',
        labelKey: 'nav.adminWorkingHours',
        hintKey: 'adminHub.cards.workingHours',
        icon: Clock,
        routeName: 'adminWorkingHours',
        kind: 'records',
        permissions: [85],
      },
      {
        key: 'instances',
        labelKey: 'nav.adminProcessInstances',
        hintKey: 'adminHub.cards.processInstances',
        icon: GitBranch,
        routeName: 'adminProcessInstances',
        kind: 'reports',
        permissions: [82],
        alsoRoutes: ['adminProcessInstance'],
      },
      {
        key: 'status',
        labelKey: 'nav.adminProcessStatus',
        hintKey: 'adminHub.cards.processStatus',
        icon: Activity,
        routeName: 'adminProcessStatus',
        kind: 'reports',
        permissions: [86],
      },
      {
        key: 'map',
        labelKey: 'nav.adminProcessMap',
        hintKey: 'adminHub.cards.processMap',
        icon: Map,
        routeName: 'adminProcessMap',
        kind: 'reports',
        permissions: [82],
      },
    ],
  },
  {
    key: 'askJooby',
    labelKey: 'nav.adminHubAskJooby',
    hintKey: 'adminHub.hubs.askJooby',
    icon: MessagesSquare,
    routeName: 'adminHubAskJooby',
    cards: [
      {
        key: 'askJoobySettings',
        labelKey: 'nav.adminAskJoobySettings',
        hintKey: 'adminHub.cards.askJoobySettings',
        icon: SlidersHorizontal,
        routeName: 'adminAskJoobySettings',
        kind: 'records',
        permissions: [87, 88],
        landlord: 'any',
      },
      {
        key: 'askJoobyConversations',
        labelKey: 'nav.adminAskJoobyConversations',
        hintKey: 'adminHub.cards.askJoobyConversations',
        icon: MessagesSquare,
        routeName: 'adminAskJoobyConversations',
        kind: 'reports',
        permissions: [91],
      },
      {
        key: 'askJoobyRuns',
        labelKey: 'nav.adminAskJoobyRuns',
        hintKey: 'adminHub.cards.askJoobyRuns',
        icon: ListTree,
        routeName: 'adminAskJoobyRuns',
        kind: 'reports',
        permissions: [89, 90],
        alsoRoutes: ['adminAskJoobyRun'],
      },
    ],
  },
]

export function hubForRoute(routeName: string | undefined): AdminHub | undefined {
  if (!routeName) return undefined

  return adminHubs.find(
    (hub) =>
      hub.routeName === routeName ||
      hub.cards.some(
        (card) => card.routeName === routeName || card.alsoRoutes?.includes(routeName),
      ),
  )
}

export function hubMeta(routeName: string): { hub: AdminHubKey; menuRoute: string } {
  const hub = hubForRoute(routeName)

  if (!hub) throw new Error(`No Administration hub holds ${routeName}`)

  return { hub: hub.key, menuRoute: hub.routeName }
}

export function hubPermissions(hub: AdminHub): number[] {
  return [...new Set(hub.cards.flatMap((card) => card.permissions ?? []))].sort((a, b) => a - b)
}
