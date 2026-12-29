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

import type { LocationQueryRaw } from 'vue-router'
import { hasPermission, type Me } from '../auth/me'
import { analyticsPermission } from '../askJoobyAnalytics/model'
import { recordName } from '../formModel/hierarchy'
import type { FormModel, RecordValues } from '../formModel/types'
import { integrityPermission } from '../integrity/model'
import { holdReadPermissions } from '../models/holds/api'
import { operationPermitted } from '../permissions/areaOperations'
import { encodeAddress as encodePerformance } from '../performance/address'
import { encodeAddress, modelArea, type Operate, type StoryAddress } from '../story/path'
import { performanceFamilies } from '../performance/families'
import { completePermission } from '../process/taskApi'
import { allowedRoots } from '../security/roots'
import { pageTabs, type TabbedPage } from './pageTabs'

export interface InnerTarget {
  id: string
  routeName: string
  query?: LocationQueryRaw
  params?: Record<string, string>
  titleKeys: string[]
  names?: string[]
  nameKey?: string
  searchOnly?: boolean
  keywordKeys?: string[]
}

function tabTargets(routeName: string, page: TabbedPage, me: Me): InnerTarget[] {
  return page.tabs
    .filter((tab) => tab.permission === undefined || hasPermission(me, tab.permission))
    .map((tab) => ({
      id: `${routeName}.${tab.key}`,
      routeName,
      query: { [page.parameter]: tab.key },
      titleKeys: [page.titleKey, tab.labelKey],
    }))
}

function performanceTargets(): InnerTarget[] {
  const routeName = 'adminPerformance'

  return performanceFamilies.flatMap((family) => [
    {
      id: `${routeName}.${family.id}`,
      routeName,
      query: { path: encodePerformance({ family: family.id, area: '' }) },
      titleKeys: ['nav.adminPerformance', family.titleKey],
    },
    ...family.areas.map((item) => ({
      id: `${routeName}.${item.area}`,
      routeName,
      query: { path: encodePerformance({ family: family.id, area: item.area }) },
      titleKeys: ['nav.adminPerformance', item.titleKey],
      keywordKeys: [family.titleKey],
    })),
  ])
}

export function innerTargets(reachable: string[], me: Me | undefined): InnerTarget[] {
  if (!me) return []

  const targets: InnerTarget[] = [
    { id: 'changePassword', routeName: 'changePassword', titleKeys: ['changePassword.title'] },
  ]

  if (hasPermission(me, completePermission))
    targets.push({
      id: 'processTasks',
      routeName: 'processTasks',
      titleKeys: ['processTasks.title'],
    })

  const within: Record<string, () => InnerTarget[]> = {
    adminSecurity: () =>
      allowedRoots(me).map((root) => ({
        id: `adminSecurity.${root.id}`,
        routeName: 'adminSecurity',
        query: { path: root.id },
        titleKeys: ['nav.adminSecurity', `security.${root.id}.title`],
      })),
    adminPerformance: performanceTargets,
  }

  for (const [routeName, page] of Object.entries(pageTabs))
    within[routeName] = () => tabTargets(routeName, page, me)

  return [...targets, ...reachable.flatMap((routeName) => within[routeName]?.() ?? [])]
}

const samplePermission = 40
const governancePermission = 6
const testRequestPermission = 97

const modelOperations: { operate: Operate; titleKey: string; allowed: (me: Me) => boolean }[] = [
  {
    operate: 'sample',
    titleKey: 'models.sample.title',
    allowed: (me) => hasPermission(me, samplePermission),
  },
  {
    operate: 'test-request',
    titleKey: 'models.testRequest.title',
    allowed: (me) => hasPermission(me, testRequestPermission),
  },
  {
    operate: 'integrity',
    titleKey: 'models.integrity.title',
    allowed: (me) => hasPermission(me, integrityPermission.view),
  },
  {
    operate: 'analytics',
    titleKey: 'models.analytics.title',
    allowed: (me) => hasPermission(me, ...analyticsPermission.view),
  },
  {
    operate: 'holds',
    titleKey: 'models.holds.title',
    allowed: (me) => hasPermission(me, ...holdReadPermissions),
  },
  {
    operate: 'governance',
    titleKey: 'models.governance.title',
    allowed: (me) => hasPermission(me, governancePermission),
  },
  {
    operate: 'approvals',
    titleKey: 'models.approvals.title',
    allowed: (me) => operationPermitted(modelArea, 'update', me),
  },
]

export function modelPageTargets(form: FormModel, rows: RecordValues[], me: Me): InnerTarget[] {
  return rows.flatMap((row) => {
    const modelId = row.id as number
    const name = recordName(form, row, modelId)
    const target = (
      key: string,
      address: Pick<StoryAddress, 'operate' | 'steps'>,
    ): InnerTarget => ({
      id: `models.${modelId}.${key}`,
      routeName: 'models',
      query: { path: encodeAddress({ modelId, ...address }) },
      titleKeys: ['nav.models'],
      names: [name],
      searchOnly: true,
    })

    return [
      { ...target('model', { operate: undefined, steps: [] }) },
      ...form.children
        .filter((child) => operationPermitted(child.area, 'list', me))
        .map((child) => ({
          ...target(child.area, { operate: undefined, steps: [{ area: child.area }] }),
          names: [name, child.label],
        })),
      ...modelOperations
        .filter((operation) => operation.allowed(me))
        .map((operation) => ({
          ...target(operation.operate, { operate: operation.operate, steps: [] }),
          nameKey: operation.titleKey,
        })),
    ]
  })
}

export function viewTargets(
  menuRoute: string,
  routeName: string,
  titleKey: string,
  rows: { guid: string; name: string | null }[] | undefined,
): InnerTarget[] {
  return (Array.isArray(rows) ? rows : []).map((row) => ({
    id: `${menuRoute}.${row.guid}`,
    routeName,
    params: { guid: row.guid },
    titleKeys: [titleKey],
    names: [row.name ?? row.guid],
    searchOnly: true,
  }))
}
