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

import {createRouter, createWebHistory, type RouterHistory} from 'vue-router'
import type {QueryClient} from '@tanstack/vue-query'
import {ApiError} from '../api/useApi'
import {queryClient} from '../api/queryClient'
import {meQueryOptions} from '../auth/me'
import {canReload, newVersionAvailable, noteReload, targetBuild} from '../events/clientVersion'

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean
    titleKey?: string
    menuRoute?: string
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
      {path: '/', name: 'login', component: () => import('../pages/LoginPage.vue')},
      {path: '/login', redirect: (to) => ({name: 'login', query: to.query})},
      {path: '/home', redirect: {name: 'askJooby'}},
      {
        path: '/preservation/snapshots',
        redirect: {name: 'adminPreservation', query: {tab: 'snapshots'}},
      },
      {
        path: '/preservation/move',
        redirect: (to) => ({name: 'adminPreservation', query: {...to.query, tab: 'move'}}),
      },
      {
        path: '/app',
        redirect: {name: 'askJooby'},
        component: () => import('../components/AppLayout.vue'),
        meta: {requiresAuth: true},
        children: [
          {
            path: '/models',
            name: 'models',
            component: () => import('../pages/ModelsPage.vue'),
            meta: {titleKey: 'nav.models'},
          },
          {
            path: '/override',
            name: 'override',
            component: () => import('../pages/OverridePage.vue'),
            meta: {titleKey: 'nav.override'},
          },
          {
            path: '/cases',
            name: 'cases',
            component: () => import('../pages/CasesPage.vue'),
            meta: {titleKey: 'nav.cases'},
          },
          {
            path: '/tasks',
            name: 'processTasks',
            component: () => import('../process/ProcessTasksPage.vue'),
            meta: {titleKey: 'nav.processTasks'},
          },
          {
            path: '/cases/:caseId(\\d+)',
            name: 'caseDetail',
            component: () => import('../pages/CaseDetailPage.vue'),
            meta: {titleKey: 'nav.cases', menuRoute: 'cases'},
          },
          {
            path: '/cases/queue-health',
            redirect: (to) => ({path: '/cases', query: {...to.query, tab: 'health'}}),
          },
          {
            path: '/cases/quality',
            redirect: (to) => ({path: '/cases', query: {...to.query, tab: 'quality'}}),
          },
          {
            path: '/cases/supervision',
            redirect: (to) => ({path: '/cases', query: {...to.query, tab: 'supervision'}}),
          },
          {
            path: '/sanctions',
            name: 'sanctions',
            component: () => import('../pages/SanctionsPage.vue'),
            meta: {titleKey: 'nav.sanctions'},
          },
          {
            path: '/svirfd',
            name: 'svirfd',
            component: () => import('../pages/SvirfdPage.vue'),
            meta: {titleKey: 'nav.svirfd'},
          },
          {
            path: '/watcher',
            name: 'watcher',
            component: () => import('../pages/WatcherPage.vue'),
            meta: {titleKey: 'nav.watcher'},
          },
          {
            path: '/visualisation',
            name: 'visualisation',
            component: () => import('../pages/VisualisationDirectoryPage.vue'),
            meta: {titleKey: 'nav.visualisation'},
          },
          {
            path: '/visualisation/:guid',
            name: 'visualisationView',
            component: () => import('../pages/VisualisationViewPage.vue'),
            meta: {titleKey: 'nav.visualisation'},
          },
          {
            path: '/graph',
            name: 'graph',
            component: () => import('../pages/GraphDirectoryPage.vue'),
            meta: {titleKey: 'nav.graph'},
          },
          {
            path: '/graph/:guid',
            name: 'graphView',
            component: () => import('../pages/GraphPage.vue'),
            meta: {titleKey: 'nav.graph'},
          },
          {
            path: '/administration/tenants',
            name: 'adminTenants',
            component: () => import('../pages/AdminTenantsPage.vue'),
            meta: {titleKey: 'nav.adminTenants'},
          },
          {
            path: '/administration/security',
            name: 'adminSecurity',
            component: () => import('../pages/AdminSecurityPage.vue'),
            meta: {titleKey: 'nav.adminSecurity'},
          },
          {
            path: '/administration/erasure',
            name: 'adminErasure',
            component: () => import('../erasure/ErasurePage.vue'),
            meta: {titleKey: 'nav.adminErasure'},
          },
          {
            path: '/administration/governance',
            name: 'adminGovernance',
            component: () => import('../governance/GovernancePage.vue'),
            meta: {titleKey: 'nav.adminGovernance'},
          },
          {
            path: '/administration/processes',
            name: 'adminProcesses',
            component: () => import('../process/ProcessDefinitionsPage.vue'),
            meta: {titleKey: 'nav.adminProcesses'},
          },
          {
            path: '/administration/processes/hooks',
            name: 'adminProcessHooks',
            component: () => import('../process/ProcessHooksPage.vue'),
            meta: {titleKey: 'nav.adminProcessHooks'},
          },
          {
            path: '/administration/processes/status',
            name: 'adminProcessStatus',
            component: () => import('../process/ProcessStatusPage.vue'),
            meta: {titleKey: 'nav.adminProcessStatus'},
          },
          {
            path: '/administration/processes/map',
            name: 'adminProcessMap',
            component: () => import('../process/ProcessMapPage.vue'),
            meta: {titleKey: 'nav.adminProcessMap'},
          },
          {
            path: '/administration/processes/instances',
            name: 'adminProcessInstances',
            component: () => import('../process/ProcessInstancesPage.vue'),
            meta: {titleKey: 'nav.adminProcessInstances'},
          },
          {
            path: '/administration/processes/instances/:id',
            name: 'adminProcessInstance',
            component: () => import('../process/ProcessInstancePage.vue'),
            meta: {titleKey: 'nav.adminProcessInstances'},
          },
          {
            path: '/administration/queue',
            name: 'adminQueue',
            component: () => import('../queue/QueuePage.vue'),
            meta: {titleKey: 'nav.adminQueue'},
          },
          {
            path: '/administration/replay',
            name: 'adminReplay',
            component: () => import('../replay/ReplayPage.vue'),
            meta: {titleKey: 'nav.adminReplay'},
          },
          {
            path: '/administration/resolution',
            name: 'adminResolution',
            component: () => import('../resolution/ResolutionPage.vue'),
            meta: {titleKey: 'nav.adminResolution'},
          },
          {
            path: '/administration/entity-risk',
            name: 'adminEntityRisk',
            component: () => import('../entityRisk/EntityRiskPage.vue'),
            meta: {titleKey: 'nav.adminEntityRisk'},
          },
          {
            path: '/administration/performance',
            name: 'adminPerformance',
            component: () => import('../pages/AdminPerformancePage.vue'),
            meta: {titleKey: 'nav.adminPerformance'},
          },
          {
            path: '/administration/visualisations',
            name: 'adminVisualisations',
            component: () => import('../pages/AdminVisualisationsPage.vue'),
            meta: {titleKey: 'nav.adminVisualisations'},
          },
          {
            path: '/administration/graphs',
            name: 'adminGraphs',
            component: () => import('../pages/AdminGraphsPage.vue'),
            meta: {titleKey: 'nav.adminGraphs'},
          },
          {
            path: '/administration/telemetry',
            name: 'adminTelemetry',
            component: () => import('../pages/AdminTelemetryPage.vue'),
            meta: {titleKey: 'nav.adminTelemetry'},
          },
          {
            path: '/administration/sanctions-loader',
            name: 'adminSanctionsLoader',
            component: () => import('../pages/AdminSanctionsLoaderPage.vue'),
            meta: {titleKey: 'nav.adminSanctionsLoader'},
          },
          {
            path: '/administration/preservation',
            name: 'adminPreservation',
            component: () => import('../pages/AdminPreservationPage.vue'),
            meta: {titleKey: 'nav.adminPreservation'},
          },
          {
            path: '/ask-jooby',
            name: 'askJooby',
            component: () => import('../pages/AskJoobyPage.vue'),
            meta: {titleKey: 'nav.askJooby'},
          },
        ],
      },
      {
        path: '/:pathMatch(.*)*',
        name: 'notFound',
        component: () => import('../pages/NotFoundPage.vue'),
      },
    ],
  })

  router.beforeEach(async (to) => {
    if (!to.matched.some((record) => record.meta.requiresAuth)) return true

    try {
      await client.fetchQuery(meQueryOptions)

      return true
    } catch (error) {
      if (error instanceof ApiError && error.kind === 'unauthorized') {
        return {name: 'login', query: {redirect: to.fullPath}}
      }

      throw error
    }
  })

  router.beforeResolve((to, from) => {
    if (!newVersionAvailable.value || from.matched.length === 0 || !canReload(targetBuild.value)) return true

    noteReload(targetBuild.value)
    navigate(router.resolve(to).href)

    return false
  })

  return router
}

export default createAppRouter(createWebHistory(import.meta.env.BASE_URL))
