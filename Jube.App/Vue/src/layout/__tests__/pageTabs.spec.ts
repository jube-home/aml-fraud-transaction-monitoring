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
import en from '../../locales/en.json'
import { overridePermission } from '../../overrides/address'
import { pageTabs, supervisionPermission, tabKeys } from '../pageTabs'

const translated = (key: string): unknown =>
  key
    .split('.')
    .reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], en)

describe('pageTabs', () => {
  it('lists the tab keys of a page in the order they are declared', () => {
    expect(tabKeys(pageTabs.cases)).toEqual(['queue', 'health', 'quality', 'supervision'])
  })

  it('asks a permission only of the supervision and overrides tabs', () => {
    const gated = Object.values(pageTabs).flatMap((page) =>
      page.tabs.flatMap((tab) => (tab.permission === undefined ? [] : [[tab.key, tab.permission]])),
    )

    expect(gated).toEqual([
      ['supervision', supervisionPermission],
      ['overrides', overridePermission],
    ])
  })

  it('addresses the telemetry tabs by area and every other page by tab', () => {
    const others = Object.values(pageTabs).filter((page) => page !== pageTabs.adminTelemetry)

    expect(pageTabs.adminTelemetry.parameter).toBe('area')
    expect(new Set(others.map((page) => page.parameter))).toEqual(new Set(['tab']))
  })

  it('names every page and tab with a key the English locale holds', () => {
    const keys = Object.values(pageTabs).flatMap((page) => [
      page.titleKey,
      ...page.tabs.map((tab) => tab.labelKey),
    ])

    expect(keys.filter((key) => typeof translated(key) !== 'string')).toEqual([])
  })
})
