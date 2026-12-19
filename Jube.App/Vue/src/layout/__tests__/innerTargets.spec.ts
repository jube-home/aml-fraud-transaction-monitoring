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
import { createMemoryHistory } from 'vue-router'
import type { Me } from '../../auth/me'
import en from '../../locales/en.json'
import { performanceFamilies } from '../../performance/families'
import { createAppRouter } from '../../router'
import { decodeAddress } from '../../story/path'
import { innerTargets, modelPageTargets } from '../innerTargets'
import { visibleMenu } from '../menu'
import { navigationTargets } from '../navigationTargets'

const everything = {
  permissions: Array.from({ length: 200 }, (_, index) => index + 1),
  landlord: true,
  svirfd: true,
} as unknown as Me

const pages = navigationTargets(visibleMenu(everything, false), everything).map(
  (target) => target.routeName,
)
const inner = innerTargets(pages, everything)

function lookup(key: string): unknown {
  return key
    .split('.')
    .reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], en)
}

describe('innerTargets', () => {
  it('reaches every performance family and counter', () => {
    const ids = inner.map((target) => target.id)

    for (const family of performanceFamilies) {
      expect(ids).toContain(`adminPerformance.${family.id}`)

      for (const item of family.areas) expect(ids).toContain(`adminPerformance.${item.area}`)
    }
  })

  it('leaves no page without a command', () => {
    const covered = new Set([...pages, ...inner.map((target) => target.routeName)])
    const notPages = ['login', 'maintenance', 'notFound', 'caseDetail', 'adminProcessInstance']
    const reachedByRecord = ['adminAskJoobyRun', 'visualisationView', 'graphView']
    const named = createAppRouter(createMemoryHistory())
      .getRoutes()
      .flatMap((route) => (typeof route.name === 'string' ? [route.name] : []))

    expect(
      named.filter((name) => ![...covered, ...notPages, ...reachedByRecord].includes(name)),
    ).toEqual([])
  })

  it('has a unique id and a translated title for every command', () => {
    expect(new Set(inner.map((target) => target.id)).size).toBe(inner.length)

    for (const target of inner)
      for (const key of target.titleKeys) expect(typeof lookup(key), key).toBe('string')
  })

  it('offers every page of every model at its own address', () => {
    const form = {
      fields: [],
      listColumns: [],
      keys: {},
      children: [{ area: 'EntityAnalysisModelList', label: 'Lists' }],
    } as never
    const found = modelPageTargets(
      form,
      [
        { id: 3, name: 'Cards' },
        { id: 4, name: 'Wires' },
      ],
      everything,
    )
    const list = found.find((target) => target.id === 'models.4.EntityAnalysisModelList')

    expect(list?.names?.at(-1)).toBe('Lists')
    expect(list?.query).toEqual({ path: 'EntityAnalysisModel:4,EntityAnalysisModelList' })
    expect(decodeAddress('EntityAnalysisModel:4,EntityAnalysisModelList').steps).toEqual([
      { area: 'EntityAnalysisModelList' },
    ])
    expect(found.map((target) => target.query?.path)).toContain('EntityAnalysisModel:3,~integrity')
    expect(new Set(found.map((target) => target.id)).size).toBe(found.length)
  })

  it('offers nothing inside a page this person may not open', () => {
    const nobody = { permissions: [], landlord: false } as unknown as Me

    expect(innerTargets([], nobody).map((target) => target.id)).toEqual(['changePassword'])
    expect(innerTargets([], undefined)).toEqual([])
  })
})
