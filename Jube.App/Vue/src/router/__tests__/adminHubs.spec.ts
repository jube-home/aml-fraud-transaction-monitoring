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

import { describe, expect, it, vi } from 'vitest'
import { QueryClient } from '@tanstack/vue-query'
import { createMemoryHistory } from 'vue-router'
import { createAppRouter } from '..'
import { adminHubs } from '../../layout/adminHubs'

async function routerAt(path: string) {
  const client = new QueryClient()

  vi.spyOn(client, 'fetchQuery').mockResolvedValue({} as never)

  const router = createAppRouter(createMemoryHistory(), client, vi.fn())

  await router.push(path)

  return router
}

const former: Record<string, string> = {
  adminTenants: '/administration/tenants',
  adminSecurity: '/administration/security',
  adminPerformance: '/administration/performance',
  adminVisualisations: '/administration/visualisations',
  adminGraphs: '/administration/graphs',
  adminTelemetry: '/administration/telemetry',
  adminWorkingHours: '/administration/working-hours',
  adminAskJoobySettings: '/administration/ask-jooby-settings',
  adminAskJoobyRuns: '/administration/ask-jooby/runs',
  adminAskJoobyConversations: '/administration/ask-jooby/conversations',
  adminSanctionsLoader: '/administration/sanctions-loader',
  adminPreservation: '/administration/preservation',
  adminGovernance: '/administration/governance',
  adminProcesses: '/administration/processes',
  adminProcessHooks: '/administration/processes/hooks',
  adminProcessStatus: '/administration/processes/status',
  adminProcessMap: '/administration/processes/map',
  adminProcessInstances: '/administration/processes/instances',
  adminQueue: '/administration/queue',
  adminReplay: '/administration/replay',
  adminResolution: '/administration/resolution',
  adminEntityRisk: '/administration/entity-risk',
  adminErasure: '/administration/erasure',
}

describe('Administration hubs in the router', () => {
  it('serves each hub at its own address', async () => {
    for (const hub of adminHubs) {
      const router = await routerAt(`/administration/hubs/${hub.key}`)

      expect(router.currentRoute.value.name).toBe(hub.routeName)
      expect(router.currentRoute.value.meta.hub).toBe(hub.key)
    }
  })

  it('keeps every former Administration address and name working', async () => {
    for (const [name, path] of Object.entries(former)) {
      const router = await routerAt(path)

      expect(router.currentRoute.value.name).toBe(name)
      expect(router.resolve({ name }).path).toBe(path)
    }
  })

  it('names the hub as the parent of every page it holds', async () => {
    for (const hub of adminHubs) {
      for (const card of hub.cards) {
        const router = await routerAt(former[card.routeName]!)

        expect(router.currentRoute.value.meta.hub).toBe(hub.key)
        expect(router.currentRoute.value.meta.menuRoute).toBe(hub.routeName)
      }
    }
  })

  it('keeps the process instance page under the Processes hub', async () => {
    const router = await routerAt('/administration/processes/instances/7')

    expect(router.currentRoute.value.meta.hub).toBe('processes')
    expect(router.currentRoute.value.meta.menuRoute).toBe('adminHubProcesses')
  })

  it('keeps the old preservation shortcuts on their redirects', async () => {
    const router = await routerAt('/preservation/snapshots')

    expect(router.currentRoute.value.name).toBe('adminPreservation')
    expect(router.currentRoute.value.query.tab).toBe('snapshots')
  })
})
