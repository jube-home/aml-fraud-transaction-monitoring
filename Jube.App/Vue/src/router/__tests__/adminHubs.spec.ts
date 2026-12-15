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
import { stubApi } from '../../cases/checklist/__tests__/support'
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
  adminFirstResponder: '/administration/first-responder',
  adminPerformance: '/administration/performance',
  adminPlatformHold: '/administration/platform-hold',
  adminEnvironmentSettings: '/administration/environment-settings',
  adminGraphs: '/administration/graphs',
  adminTelemetry: '/administration/telemetry',
  adminWorkingHours: '/administration/working-hours',
  adminAskJoobySettings: '/administration/ask-jooby-settings',
  adminAskJoobyConversations: '/administration/ask-jooby/conversations',
  adminAskJoobyModelBenchmark: '/administration/ask-jooby/model-benchmark',
  adminSanctionsLoader: '/administration/sanctions-loader',
  adminPreservation: '/administration/preservation',
  adminProcesses: '/administration/processes',
  adminProcessStatus: '/administration/processes/status',
  adminProcessMap: '/administration/processes/map',
  adminProcessInstances: '/administration/processes/instances',
  adminQueue: '/administration/queue',
  adminReplay: '/administration/replay',
  adminEntityRisk: '/administration/entity-risk',
  adminErasure: '/administration/erasure',
}

const folded: Record<string, string> = {
  adminWorkingHours: 'section:hours',
  adminProcessStatus: 'section:status',
  adminProcessMap: 'section:map',
  adminProcessInstances: 'section:search',
  adminPreservation: 'section:preservation',
  adminErasure: 'section:erasure',
  adminEntityRisk: 'section:entityRisk',
  adminQueue: 'section:queue',
  adminSanctionsLoader: 'section:sanctionsLoader',
  adminPlatformHold: 'section:platformHold',
  adminTenants: 'section:tenants',
  adminSecurity: 'section:security',
  adminEnvironmentSettings: 'section:environmentSettings',
  adminTelemetry: 'section:telemetry',
  adminFirstResponder: 'section:firstResponder',
  adminPerformance: 'section:performance',
  adminGraphs: 'section:graphs',
  adminReplay: 'section:replay',
  adminAskJoobySettings: 'section:askJoobySettings',
  adminAskJoobyConversations: 'section:askJoobyConversations',
  adminAskJoobyModelBenchmark: 'section:askJoobyModelBenchmark',
}

const foldedInto: Record<string, string> = {
  adminPreservation: 'adminHubGovernance',
  adminErasure: 'adminHubGovernance',
  adminEntityRisk: 'adminHubGovernance',
  adminQueue: 'adminHubData',
  adminSanctionsLoader: 'adminHubData',
  adminPlatformHold: 'adminHubPlatform',
  adminTenants: 'adminHubPlatform',
  adminSecurity: 'adminHubPlatform',
  adminEnvironmentSettings: 'adminHubPlatform',
  adminTelemetry: 'adminHubPlatform',
  adminFirstResponder: 'adminHubPlatform',
  adminPerformance: 'adminHubPlatform',
  adminGraphs: 'adminHubData',
  adminReplay: 'adminHubGovernance',
  adminAskJoobySettings: 'adminHubAskJooby',
  adminAskJoobyConversations: 'adminHubAskJooby',
  adminAskJoobyModelBenchmark: 'adminHubAskJooby',
}

describe('Administration hubs in the router', () => {
  it('serves each hub at its own address', async () => {
    for (const hub of adminHubs) {
      const router = await routerAt(`/administration/hubs/${hub.key}`)

      expect(router.currentRoute.value.name).toBe(
        hub.key === 'processes' ? 'adminProcesses' : hub.routeName,
      )
      expect(router.currentRoute.value.meta.hub).toBe(hub.key)
    }
  })

  it('keeps every former Administration address and name working', async () => {
    for (const [name, path] of Object.entries(former)) {
      const router = await routerAt(path)
      const section = folded[name]

      expect(router.currentRoute.value.name).toBe(
        section === undefined ? name : (foldedInto[name] ?? 'adminProcesses'),
      )
      expect(router.currentRoute.value.query.path).toBe(section)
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

  it('sends the former entity resolution address to the Graph page', async () => {
    const router = await routerAt('/administration/resolution')

    expect(router.currentRoute.value.name).toBe('adminHubData')
    expect(router.currentRoute.value.query.path).toBe('section:graphs~resolution')
  })

  it('redirects the old case events address to the processes', async () => {
    const router = await routerAt('/administration/processes/hooks')

    expect(router.currentRoute.value.name).toBe('adminProcesses')
  })

  it('sends the former Ask Jooby runs address to the conversations', async () => {
    const router = await routerAt('/administration/ask-jooby/runs')

    expect(router.currentRoute.value.name).toBe('adminHubAskJooby')
    expect(router.currentRoute.value.query).toEqual({ path: 'section:askJoobyConversations' })
    expect(router.hasRoute('adminAskJoobyRuns')).toBe(false)
  })

  it('sends the address of one run to that run inside its conversation', async () => {
    const api = stubApi([
      [
        'GET',
        /\/api\/AskJoobyConversationSearch\/Turns\/11$/,
        () => ({ status: 200, body: { rootRunId: 11, conversationId: 21 } }),
      ],
    ])

    try {
      const router = await routerAt('/administration/ask-jooby/runs/11')

      expect(router.currentRoute.value.name).toBe('adminHubAskJooby')
      expect(router.currentRoute.value.query).toEqual({
        path: 'section:askJoobyConversations~conversation:21/run:11',
      })
      expect(router.currentRoute.value.meta.hub).toBe('askJooby')
      expect(router.resolve({ name: 'adminAskJoobyRun', params: { rootRunId: 11 } }).path).toBe(
        '/administration/ask-jooby/runs/11',
      )
    } finally {
      api.restore()
    }
  })

  it('sends a run that cannot be found, or an address that is not a number, to the conversations list', async () => {
    const api = stubApi([
      ['GET', /\/api\/AskJoobyConversationSearch\/Turns\/\d+$/, () => ({ status: 404 })],
    ])

    try {
      const missing = await routerAt('/administration/ask-jooby/runs/999')

      expect(missing.currentRoute.value.name).toBe('adminHubAskJooby')
      expect(missing.currentRoute.value.query).toEqual({
        path: 'section:askJoobyConversations',
      })

      const wrong = await routerAt('/administration/ask-jooby/runs/abc')

      expect(wrong.currentRoute.value.name).not.toBe('adminAskJoobyRun')
      expect(api.calls.filter((call) => call.path.endsWith('/abc'))).toEqual([])
    } finally {
      api.restore()
    }
  })

  it('keeps the old preservation shortcuts on their redirects', async () => {
    const router = await routerAt('/preservation/snapshots')

    expect(router.currentRoute.value.name).toBe('adminHubGovernance')
    expect(router.currentRoute.value.query.path).toBe('section:preservation')
    expect(router.currentRoute.value.query.tab).toBe('snapshots')
  })
})
