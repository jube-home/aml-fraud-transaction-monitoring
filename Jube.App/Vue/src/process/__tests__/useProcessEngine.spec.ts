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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { runInQueryApp, settleQueries, type QueryApp } from '../../test-support/runInQueryApp'

const me = vi.hoisted(() => ({ value: undefined as unknown }))

vi.mock('../../auth/me', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me'], queryFn: () => Promise.resolve(me.value) },
}))

import { useProcessEngine } from '../useProcessEngine'

let mounted: QueryApp<ReturnType<typeof useProcessEngine>> | undefined

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
})

async function read(processEngine: boolean | undefined) {
  me.value = { userName: 'alex', landlord: false, permissions: [83], processEngine }
  mounted = runInQueryApp(() => useProcessEngine())
  await settleQueries()

  return mounted.result
}

describe('useProcessEngine', () => {
  it('reads off when the server says the engine is off', async () => {
    const engine = await read(false)

    expect(engine.off.value).toBe(true)
    expect(engine.on.value).toBe(false)
  })

  it('reads on when the engine is on', async () => {
    const engine = await read(true)

    expect(engine.off.value).toBe(false)
    expect(engine.on.value).toBe(true)
  })

  it('reads on when the server does not say, so nothing is hidden by mistake', async () => {
    const engine = await read(undefined)

    expect(engine.off.value).toBe(false)
    expect(engine.on.value).toBe(true)
  })
})
