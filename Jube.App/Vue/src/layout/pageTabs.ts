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

import { overridePermission } from '../overrides/address'

export const supervisionPermission = 18

export interface PageTab<K extends string = string> {
  key: K
  labelKey: string
  permission?: number
}

export interface TabbedPage<K extends string = string> {
  titleKey: string
  parameter: string
  tabs: readonly [PageTab<K>, ...PageTab<K>[]]
}

function page<const K extends string>(
  titleKey: string,
  tabs: TabbedPage<K>['tabs'],
  parameter: string = 'tab',
): TabbedPage<K> {
  return { titleKey, parameter, tabs }
}

export const pageTabs = {
  cases: page('nav.cases', [
    { key: 'queue', labelKey: 'cases.tab.queue' },
    { key: 'health', labelKey: 'cases.tab.health' },
    { key: 'quality', labelKey: 'cases.tab.quality' },
    { key: 'supervision', labelKey: 'cases.tab.supervision', permission: supervisionPermission },
  ]),
  models: page('nav.models', [
    { key: 'models', labelKey: 'models.tabs.models' },
    { key: 'overrides', labelKey: 'models.tabs.overrides', permission: overridePermission },
  ]),
  adminTelemetry: page(
    'nav.adminTelemetry',
    [
      { key: 'OpenTelemetryLogCounter', labelKey: 'adminTelemetry.logCounters' },
      { key: 'OpenTelemetryExclude', labelKey: 'adminTelemetry.excludes' },
    ],
    'area',
  ),
  adminFirstResponder: page('nav.adminFirstResponder', [
    { key: 'reports', labelKey: 'firstResponder.thresholds.tabReports' },
    { key: 'thresholds', labelKey: 'firstResponder.thresholds.tabThresholds' },
  ]),
  adminPreservation: page('nav.adminPreservation', [
    { key: 'snapshots', labelKey: 'nav.preservationSnapshots' },
    { key: 'move', labelKey: 'nav.preservationMove' },
  ]),
  adminAskJoobySettings: page('nav.adminAskJoobySettings', [
    { key: 'settings', labelKey: 'askJoobySettings.tabSettings' },
    { key: 'additions', labelKey: 'promptAdditions.tab' },
  ]),
  adminAskJoobyModelBenchmark: page('nav.adminAskJoobyModelBenchmark', [
    { key: 'models', labelKey: 'askJoobyBenchmark.tabModels' },
    { key: 'compare', labelKey: 'askJoobyBenchmark.tabCompare' },
  ]),
}

export function tabKeys<K extends string>(page: TabbedPage<K>): [K, ...K[]] {
  const [first, ...rest] = page.tabs

  return [first.key, ...rest.map((tab) => tab.key)]
}
