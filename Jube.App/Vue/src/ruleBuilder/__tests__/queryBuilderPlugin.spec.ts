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

type Loader = typeof import('../queryBuilderPlugin').loadQueryBuilder

let loadQueryBuilder: Loader
let scripts: HTMLScriptElement[]

beforeEach(async () => {
  vi.resetModules()
  scripts = []
  vi.spyOn(document.head, 'append').mockImplementation((...nodes: (Node | string)[]) => {
    for (const node of nodes) if (node instanceof HTMLScriptElement) scripts.push(node)
  })
  ;({ loadQueryBuilder } = await import('../queryBuilderPlugin'))
})

afterEach(() => {
  vi.restoreAllMocks()
  delete (window as unknown as { jQuery?: unknown }).jQuery
  delete (window as unknown as { $?: unknown }).$
})

describe('loadQueryBuilder', () => {
  it('exposes jquery globally only while the vendor script loads, then returns jquery', async () => {
    const promise = loadQueryBuilder()

    await vi.waitFor(() => expect(scripts).toHaveLength(1))

    const global = window as unknown as { jQuery?: unknown; $?: unknown }

    expect(scripts[0]!.src).toContain('/vendor/query-builder/query-builder.standalone.min.js')
    expect(global.jQuery).toBeDefined()
    expect(global.$).toBe(global.jQuery)

    scripts[0]!.onload!(new Event('load'))
    const jquery = await promise

    expect(typeof jquery).toBe('function')
    expect(global.jQuery).toBeUndefined()
    expect(global.$).toBeUndefined()
  })

  it('loads the script once however many callers ask', async () => {
    const first = loadQueryBuilder()
    const second = loadQueryBuilder()

    await vi.waitFor(() => expect(scripts).toHaveLength(1))
    scripts[0]!.onload!(new Event('load'))

    expect(await first).toBe(await second)
    expect(scripts).toHaveLength(1)
  })

  it('rejects when the script cannot be loaded and tries again on the next call', async () => {
    const failed = loadQueryBuilder()

    await vi.waitFor(() => expect(scripts).toHaveLength(1))
    scripts[0]!.onerror!(new Event('error'))

    await expect(failed).rejects.toThrow(
      'Could not load /vendor/query-builder/query-builder.standalone.min.js',
    )

    const retry = loadQueryBuilder()

    await vi.waitFor(() => expect(scripts).toHaveLength(2))
    scripts[1]!.onload!(new Event('load'))

    await expect(retry).resolves.toBeDefined()
  })
})
