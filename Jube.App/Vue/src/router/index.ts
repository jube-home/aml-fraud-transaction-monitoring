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

import { createRouter, createWebHistory, type LocationQuery, type RouterHistory } from 'vue-router'
import { joinHubPath } from '../composables/hubStoryKey'
import type { QueryClient } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { queryClient } from '../api/queryClient'
import { meQueryOptions } from '../auth/me'
import { conversationRunAddress } from '../askjooby/conversationRunAddress'
import { adminHubs, hubMeta } from '../layout/adminHubs'
import { canReload, newVersionAvailable, noteReload, targetBuild } from '../events/clientVersion'
import { heldDestination, onHoldRoute, platformHeld } from '../platformHold/platformHoldState'

function foldInto(hub: string, section: string) {
  return (to: { query: LocationQuery }) => ({
    name: hub,
    query: {
      ...to.query,
      path: joinHubPath(section, typeof to.query.path === 'string' ? to.query.path : undefined),
    },
  })
}

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean
    titleKey?: string
    menuRoute?: string
    hub?: string
  }
}

export function createAppRouter(
  history: RouterHistory,
  client: QueryClient = queryClient,
  navigate: (href: string) => void = (href) => location.assign(href),
) {
  const router = createRouter({
    history,
    routes: [
      { path: '/', name: 'login', component: () => import('../pages/LoginPage.vue') },
      { path: '/login', redirect: (to) => ({ name: 'login', query: to.query }) },
      { path: '/home', redirect: { name: 'askJooby' } },
      {
        path: '/preservation/snapshots',
        redirect: {
          name: 'adminHubGovernance',
          query: { path: 'section:preservation', tab: 'snapshots' },
        },
      },
      {
        path: '/preservation/move',
        redirect: (to) => ({
          name: 'adminHubGovernance',
          query: { ...to.query, path: 'section:preservation', tab: 'move' },
        }),
      },
      {
        path: '/override',
        redirect: (to) => ({ name: 'models', query: { ...to.query, tab: 'overrides' } }),
      },
      {
        path: '/app',
        redirect: { name: 'askJooby' },
        component: () => import('../components/AppLayout.vue'),
        meta: { requiresAuth: true },
        children: [
          {
            path: '/models',
            name: 'models',
            component: () => import('../pages/ModelsPage.vue'),
            meta: { titleKey: 'nav.models' },
          },
          {
            path: '/cases',
            name: 'cases',
            component: () => import('../pages/CasesPage.vue'),
            meta: { titleKey: 'nav.cases' },
          },
          {
            path: '/tasks',
            name: 'processTasks',
            component: () => import('../process/ProcessEngineGate.vue'),
            props: { page: () => import('../process/ProcessTasksPage.vue') },
            meta: { titleKey: 'processTasks.title' },
          },
          {
            path: '/cases/:caseId(\\d+)',
            name: 'caseDetail',
            component: () => import('../pages/CaseDetailPage.vue'),
            meta: { titleKey: 'nav.cases', menuRoute: 'cases' },
          },
          {
            path: '/cases/queue-health',
            redirect: (to) => ({ path: '/cases', query: { ...to.query, tab: 'health' } }),
          },
          {
            path: '/cases/quality',
            redirect: (to) => ({ path: '/cases', query: { ...to.query, tab: 'quality' } }),
          },
          {
            path: '/cases/supervision',
            redirect: (to) => ({ path: '/cases', query: { ...to.query, tab: 'supervision' } }),
          },
          {
            path: '/account/password',
            name: 'changePassword',
            component: () => import('../pages/ChangePasswordPage.vue'),
            meta: { titleKey: 'changePassword.title' },
          },
          {
            path: '/sanctions',
            name: 'sanctions',
            component: () => import('../pages/SanctionsPage.vue'),
            meta: { titleKey: 'nav.sanctions' },
          },
          {
            path: '/svirfd',
            name: 'svirfd',
            component: () => import('../pages/SvirfdPage.vue'),
            meta: { titleKey: 'nav.svirfd' },
          },
          {
            path: '/watcher',
            name: 'watcher',
            component: () => import('../pages/WatcherPage.vue'),
            meta: { titleKey: 'nav.watcher' },
          },
          {
            path: '/visualisation',
            name: 'visualisation',
            component: () => import('../pages/VisualisationDirectoryPage.vue'),
            meta: { titleKey: 'nav.visualisation' },
          },
          {
            path: '/visualisation/:guid',
            name: 'visualisationView',
            component: () => import('../pages/VisualisationViewPage.vue'),
            meta: { titleKey: 'nav.visualisation' },
          },
          {
            path: '/graph',
            name: 'graph',
            component: () => import('../pages/GraphDirectoryPage.vue'),
            meta: { titleKey: 'nav.graph' },
          },
          {
            path: '/graph/:guid',
            name: 'graphView',
            component: () => import('../pages/GraphPage.vue'),
            meta: { titleKey: 'nav.graph' },
          },
          ...adminHubs.map((hub) =>
            hub.key === 'processes'
              ? {
                  path: `/administration/hubs/${hub.key}`,
                  name: hub.routeName,
                  redirect: { name: 'adminProcesses' },
                }
              : {
                  path: `/administration/hubs/${hub.key}`,
                  name: hub.routeName,
                  component: () => import('../pages/AdminHubPage.vue'),
                  meta: { titleKey: hub.labelKey, hub: hub.key, menuRoute: hub.routeName },
                },
          ),
          {
            path: '/administration/tenants',
            name: 'adminTenants',
            redirect: foldInto('adminHubPlatform', 'tenants'),
          },
          {
            path: '/administration/security',
            name: 'adminSecurity',
            redirect: foldInto('adminHubPlatform', 'security'),
          },
          {
            path: '/administration/erasure',
            name: 'adminErasure',
            redirect: foldInto('adminHubGovernance', 'erasure'),
          },
          {
            path: '/administration/processes',
            name: 'adminProcesses',
            component: () => import('../process/ProcessEngineGate.vue'),
            props: { page: () => import('../process/ProcessDefinitionsPage.vue') },
            meta: { titleKey: 'nav.adminHubProcesses', ...hubMeta('adminProcesses') },
          },
          {
            path: '/administration/processes/hooks',
            redirect: { name: 'adminProcesses', query: { path: 'section:definitions' } },
          },
          {
            path: '/administration/processes/status',
            name: 'adminProcessStatus',
            redirect: (to) => ({
              name: 'adminProcesses',
              query: { ...to.query, path: 'section:status' },
            }),
          },
          {
            path: '/administration/processes/map',
            name: 'adminProcessMap',
            redirect: (to) => ({
              name: 'adminProcesses',
              query: { ...to.query, path: 'section:map' },
            }),
          },
          {
            path: '/administration/processes/instances',
            name: 'adminProcessInstances',
            redirect: (to) => ({
              name: 'adminProcesses',
              query: { ...to.query, path: 'section:search' },
            }),
          },
          {
            path: '/administration/processes/instances/:id',
            name: 'adminProcessInstance',
            component: () => import('../process/ProcessEngineGate.vue'),
            props: { page: () => import('../process/ProcessInstancePage.vue') },
            meta: { titleKey: 'nav.adminProcessInstances', ...hubMeta('adminProcessInstance') },
          },
          {
            path: '/administration/queue',
            name: 'adminQueue',
            redirect: foldInto('adminHubData', 'queue'),
          },
          {
            path: '/administration/replay',
            name: 'adminReplay',
            redirect: foldInto('adminHubGovernance', 'replay'),
          },
          {
            path: '/administration/resolution',
            redirect: { name: 'adminGraphs', query: { path: 'resolution' } },
          },
          {
            path: '/administration/entity-risk',
            name: 'adminEntityRisk',
            redirect: foldInto('adminHubGovernance', 'entityRisk'),
          },
          {
            path: '/administration/first-responder',
            name: 'adminFirstResponder',
            redirect: foldInto('adminHubPlatform', 'firstResponder'),
          },
          {
            path: '/administration/archive-keys',
            redirect: { name: 'models' },
          },
          {
            path: '/administration/platform-hold',
            name: 'adminPlatformHold',
            redirect: foldInto('adminHubPlatform', 'platformHold'),
          },
          {
            path: '/administration/environment-settings',
            name: 'adminEnvironmentSettings',
            redirect: foldInto('adminHubPlatform', 'environmentSettings'),
          },
          {
            path: '/administration/performance',
            name: 'adminPerformance',
            redirect: foldInto('adminHubPlatform', 'performance'),
          },
          {
            path: '/administration/graphs',
            name: 'adminGraphs',
            redirect: foldInto('adminHubData', 'graphs'),
          },
          {
            path: '/administration/telemetry',
            name: 'adminTelemetry',
            redirect: foldInto('adminHubPlatform', 'telemetry'),
          },
          {
            path: '/administration/working-hours',
            name: 'adminWorkingHours',
            redirect: (to) => ({
              name: 'adminProcesses',
              query: { ...to.query, path: 'section:hours' },
            }),
          },
          {
            path: '/administration/ask-jooby-settings',
            name: 'adminAskJoobySettings',
            redirect: foldInto('adminHubAskJooby', 'askJoobySettings'),
          },
          {
            path: '/administration/ask-jooby/runs',
            redirect: { name: 'adminAskJoobyConversations' },
          },
          {
            path: '/administration/ask-jooby/conversations',
            name: 'adminAskJoobyConversations',
            redirect: foldInto('adminHubAskJooby', 'askJoobyConversations'),
          },
          {
            path: '/administration/ask-jooby/model-benchmark',
            name: 'adminAskJoobyModelBenchmark',
            redirect: foldInto('adminHubAskJooby', 'askJoobyModelBenchmark'),
          },
          {
            path: '/administration/ask-jooby/runs/:rootRunId(\\d+)',
            name: 'adminAskJoobyRun',
            component: () => import('../askjooby/ConversationSearchPage.vue'),
            beforeEnter: async (to) => ({
              name: 'adminAskJoobyConversations',
              query: { path: await conversationRunAddress(Number(to.params.rootRunId)) },
              replace: true,
            }),
            meta: {
              titleKey: 'nav.adminAskJoobyConversations',
              ...hubMeta('adminAskJoobyRun'),
            },
          },
          {
            path: '/administration/sanctions-loader',
            name: 'adminSanctionsLoader',
            redirect: foldInto('adminHubData', 'sanctionsLoader'),
          },
          {
            path: '/administration/preservation',
            name: 'adminPreservation',
            redirect: foldInto('adminHubGovernance', 'preservation'),
          },
          {
            path: '/ask-jooby',
            name: 'askJooby',
            component: () => import('../pages/AskJoobyPage.vue'),
            meta: { titleKey: 'nav.askJooby' },
          },
        ],
      },
      {
        path: '/maintenance',
        name: 'maintenance',
        component: () => import('../pages/MaintenancePage.vue'),
      },
      {
        path: '/:pathMatch(.*)*',
        name: 'notFound',
        component: () => import('../pages/NotFoundPage.vue'),
      },
    ],
  })

  router.beforeEach((to) => {
    const approvals =
      to.name === 'models' &&
      to.query.section === 'pending' &&
      String(to.query.path).includes('~integrity')

    return approvals ? { name: 'models' } : true
  })

  router.beforeEach(async (to) => {
    if (!to.matched.some((record) => record.meta.requiresAuth)) return true

    try {
      await client.fetchQuery(meQueryOptions)
    } catch (error) {
      if (error instanceof ApiError && error.kind === 'unauthorized') {
        return { name: 'login', query: { redirect: to.fullPath } }
      }

      throw error
    }

    if (!platformHeld.value || onHoldRoute(to.name)) return true

    return heldDestination(client, to.fullPath)
  })

  router.beforeResolve((to, from) => {
    if (!newVersionAvailable.value || from.matched.length === 0 || !canReload(targetBuild.value))
      return true

    noteReload(targetBuild.value)
    navigate(router.resolve(to).href)

    return false
  })

  return router
}

export default createAppRouter(createWebHistory(import.meta.env.BASE_URL))
