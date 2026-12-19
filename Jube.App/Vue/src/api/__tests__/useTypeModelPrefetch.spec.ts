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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { effectScope, ref } from 'vue'
import type { QueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../queryKeys'
import { apiLanguage, setApiLanguage } from '../language'
import { useTypeModelPrefetch } from '../useTypeModelPrefetch'
import { useFormModels } from '../../formModel/useFormModels'
import { useGridModel } from '../../gridModel/useGridModel'
import { runInQueryApp, settleQueries, type QueryApp } from '../../test-support/runInQueryApp'
import { deferred, type Deferred } from '../../test-support/wireTestKit'

const useApi = vi.fn()

vi.mock('../useApi', async (original) => ({
  ...(await original<typeof import('../useApi')>()),
  useApi: (path: string) => useApi(path),
}))

const apps: QueryApp<unknown>[] = []
let areas: string[] = []
let held = new Map<string, Deferred<unknown>>()
let holding: (path: string) => boolean = () => false
let failing = new Map<string, number>()
let requested: { path: string; language: string }[] = []

function answerFor(path: string): unknown {
  return path === '/api/GridModel/All' ? areas.map((area) => ({ area })) : []
}

function paths(): string[] {
  return requested.map((request) => request.path)
}

function callsTo(path: string): number {
  return paths().filter((candidate) => candidate === path).length
}

function mounted<T>(setup: () => T, client?: QueryClient): QueryApp<T> {
  const app = runInQueryApp(setup, client)

  apps.push(app)

  return app
}

function shell(ready = ref(true)) {
  return mounted(() => useTypeModelPrefetch(ready))
}

async function release(path: string): Promise<void> {
  held.get(path)!.resolve(answerFor(path))
  await settleQueries()
}

describe('the type model prefetch', () => {
  beforeEach(() => {
    areas = ['Widget']
    held = new Map()
    holding = () => false
    failing = new Map()
    requested = []
    setApiLanguage('en')
    useApi.mockImplementation((path: string) => {
      requested.push({ path, language: apiLanguage.value })

      const remaining = failing.get(path) ?? 0

      if (remaining > 0) {
        failing.set(path, remaining - 1)

        return Promise.reject(new Error(`failed ${path}`))
      }

      if (!holding(path)) return Promise.resolve(answerFor(path))

      const next = deferred<unknown>()

      held.set(path, next)

      return next.promise
    })
  })

  afterEach(() => {
    for (const app of apps.splice(0)) app.unmount()

    useApi.mockReset()
    setApiLanguage('en')
  })

  it('brings the form models and every permitted grid model down once the shell is ready', async () => {
    const ready = ref(false)
    const { client } = shell(ready)

    expect(useApi).not.toHaveBeenCalled()

    ready.value = true

    await vi.waitFor(() => {
      expect(client.getQueryData(queryKeys.formModels())).toEqual([])
      expect(client.getQueryData(queryKeys.gridModel('Widget'))).toEqual({ area: 'Widget' })
    })
  })

  it('V-P1 asks for nothing before the shell is ready', async () => {
    shell(ref(false))
    await settleQueries()

    expect(paths()).toEqual([])
  })

  it('V-P2 asks once for the form models and once for the whole grid pack', async () => {
    areas = ['A', 'B', 'C']

    const { client } = shell()

    await settleQueries()

    expect(paths().sort()).toEqual(['/api/FormModel', '/api/GridModel/All'])
    expect(client.getQueryData(queryKeys.formModels())).toBeDefined()

    for (const area of areas)
      expect(client.getQueryData(queryKeys.gridModel(area))).toEqual({ area })
  })

  it('V-P3 does not repeat the round when readiness toggles', async () => {
    const ready = ref(true)

    shell(ready)
    await settleQueries()

    ready.value = false
    await settleQueries()
    ready.value = true
    await settleQueries()

    expect(callsTo('/api/GridModel/All')).toBe(1)
    expect(callsTo('/api/FormModel')).toBe(1)
    expect(paths()).toHaveLength(2)
  })

  it('V-P4 has a page first use of a model answered at once with no request', async () => {
    areas = ['A']

    const app = shell()

    await settleQueries()

    const before = paths().length
    const page = mounted(() => ({ grid: useGridModel('A'), forms: useFormModels() }), app.client)

    expect(page.result.grid.isPending.value).toBe(false)
    expect(page.result.grid.data.value).toEqual({ area: 'A' })
    expect(page.result.forms.query.isPending.value).toBe(false)
    await settleQueries()
    expect(paths().length).toBe(before)
  })

  it('V-P5 fetches one more round for a new language and none on the way back', async () => {
    shell()
    await settleQueries()

    setApiLanguage('pl')
    await settleQueries()

    expect(callsTo('/api/FormModel')).toBe(2)
    expect(callsTo('/api/GridModel/All')).toBe(2)

    setApiLanguage('en')
    await settleQueries()

    expect(paths()).toHaveLength(4)
  })

  it('V-P6 caches no area once readiness is withdrawn while the pack is pending', async () => {
    const ready = ref(true)

    holding = (path) => path === '/api/GridModel/All'

    const { client } = shell(ready)

    await settleQueries()

    ready.value = false
    await release('/api/GridModel/All')

    expect(client.getQueryData(queryKeys.gridModel('Widget'))).toBeUndefined()
  })

  it('V-P7 writes nothing once the cache is cleared at sign-out', async () => {
    const ready = ref(true)

    holding = (path) => path === '/api/GridModel/All'

    const { client } = shell(ready)

    await settleQueries()

    ready.value = false
    client.clear()
    await release('/api/GridModel/All')

    expect(client.getQueryCache().getAll()).toEqual([])
  })

  it('V-P9 keeps the form models when the area list is refused', async () => {
    const unhandled = vi.fn()

    process.on('unhandledRejection', unhandled)
    failing.set('/api/GridModel/All', 1)

    const { client } = shell()

    await settleQueries()
    process.off('unhandledRejection', unhandled)

    expect(unhandled).not.toHaveBeenCalled()
    expect(client.getQueryData(queryKeys.formModels())).toBeDefined()
  })

  it('V-P10 asks for an area on use after the pack failed', async () => {
    failing.set('/api/GridModel/All', 1)

    const app = shell()

    await settleQueries()
    mounted(() => useGridModel('A'), app.client)
    await settleQueries()

    expect(callsTo('/api/GridModel/A')).toBe(1)
    expect(app.client.getQueryData(queryKeys.gridModel('A'))).toBeDefined()
  })

  it('V-P11 asks again for the form models on use after they failed', async () => {
    const unhandled = vi.fn()

    process.on('unhandledRejection', unhandled)
    failing.set('/api/FormModel', 1)

    const app = shell()

    await settleQueries()
    mounted(() => useFormModels(), app.client)
    await settleQueries()
    process.off('unhandledRejection', unhandled)

    expect(unhandled).not.toHaveBeenCalled()
    expect(callsTo('/api/FormModel')).toBe(2)
  })

  it('V-P14 never asks when the scope is stopped before the shell is ready', async () => {
    const ready = ref(false)
    const app = mounted(() => {
      const scope = effectScope()

      scope.run(() => useTypeModelPrefetch(ready))

      return scope
    })

    app.result.stop()
    ready.value = true
    await settleQueries()

    expect(paths()).toEqual([])
  })

  it('V-P15 asks once for each endpoint when two shells prefetch', async () => {
    const app = shell()

    mounted(() => useTypeModelPrefetch(ref(true)), app.client)
    await settleQueries()

    expect(callsTo('/api/FormModel')).toBe(1)
    expect(callsTo('/api/GridModel/All')).toBe(1)
    expect(paths()).toHaveLength(2)
  })

  it('V-P16 keys every model under the language it was asked for in', async () => {
    holding = (path) => path === '/api/GridModel/All'

    const { client } = shell()

    await settleQueries()

    const english = held.get('/api/GridModel/All')!

    holding = () => false
    setApiLanguage('pl')
    await settleQueries()
    english.resolve([{ area: 'Widget' }])
    await settleQueries()

    const keyed = client
      .getQueryCache()
      .findAll({ queryKey: ['typeModel', 'grid', 'Widget'] })
      .map((query) => query.queryKey.at(-1))

    expect(keyed).toEqual(['pl'])
  })
})
