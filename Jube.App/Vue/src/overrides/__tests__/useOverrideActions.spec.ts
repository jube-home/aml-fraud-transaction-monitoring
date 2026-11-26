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
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createI18nInstance } from '../../i18n'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { ApiError } from '../../api/useApi'
import { useOverrideActions, type OverrideActions } from '../useOverrideActions'

const api = vi.hoisted(() => ({
  setModel: vi.fn(),
  setModelExpiry: vi.fn(),
  setRule: vi.fn(),
  setRuleKind: vi.fn(),
  setRuleExpiry: vi.fn(),
}))

vi.mock('../api', () => ({ overrideApi: api }))

const scope = { overrideKey: 'Account', overrideKeyValue: 'ACC-1' }

let hosted: HostedSetup<OverrideActions> | undefined

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  Object.values(api).forEach((mock) => mock.mockReset())
})

function mounted(onUpdated: () => void = () => {}): OverrideActions {
  hosted = runInApp(
    () => useOverrideActions(() => scope, onUpdated),
    [createI18nInstance(), [VueQueryPlugin, { queryClient: new QueryClient() }]],
  )

  return hosted.result
}

describe('useOverrideActions', () => {
  it('sends a model change under the current scope, reports success and clears earlier problems', async () => {
    api.setModel.mockResolvedValue({})
    const updated = vi.fn()
    const actions = mounted(updated)

    actions.reportTooEarly()
    const ok = await actions.setModel('m-1', true)

    expect(ok).toBe(true)
    expect(api.setModel).toHaveBeenCalledWith(scope, 'm-1', true)
    expect(actions.problems.value).toEqual([])
    expect(updated).toHaveBeenCalledTimes(1)
  })

  it('forwards each rule and expiry change with its arguments', async () => {
    Object.values(api).forEach((mock) => mock.mockResolvedValue({}))
    const actions = mounted()
    const expiry = new Date('2026-12-01T00:00:00Z')

    await actions.setModelExpiry('m-1', expiry)
    await actions.setRule('m-1', 'Velocity', false)
    await actions.setRuleKind('m-1', 'Velocity', 1)
    await actions.setRuleExpiry('m-1', 'Velocity', null)

    expect(api.setModelExpiry).toHaveBeenCalledWith(scope, 'm-1', expiry)
    expect(api.setRule).toHaveBeenCalledWith(scope, 'm-1', 'Velocity', false)
    expect(api.setRuleKind).toHaveBeenCalledWith(scope, 'm-1', 'Velocity', 1)
    expect(api.setRuleExpiry).toHaveBeenCalledWith(scope, 'm-1', 'Velocity', null)
  })

  it('reports failure with a message and does not signal an update when the change is rejected', async () => {
    api.setRule.mockRejectedValue(new Error('network'))
    const updated = vi.fn()
    const actions = mounted(updated)

    const ok = await actions.setRule('m-1', 'Velocity', true)

    expect(ok).toBe(false)
    expect(actions.problems.value).toEqual(['The override could not be loaded or changed.'])
    expect(updated).not.toHaveBeenCalled()
  })

  it('says the change was refused when the server answers forbidden', async () => {
    api.setModel.mockRejectedValue(new ApiError(403, null))
    const actions = mounted()

    await actions.setModel('m-1', true)

    expect(actions.problems.value).toHaveLength(1)
    expect(actions.problems.value?.[0]).toMatch(/permission/)
  })

  it('shows the too-early message when asked to report an expiry in the past', async () => {
    const actions = mounted()

    actions.reportTooEarly()

    expect(actions.problems.value).toEqual([
      'Delete expiry date must be later than the current date and time.',
    ])
  })

  it('is updating only while a change is in flight', async () => {
    let finish: () => void = () => {}
    api.setModel.mockReturnValue(new Promise<void>((resolve) => (finish = resolve)))
    const actions = mounted()

    const pending = actions.setModel('m-1', true)

    expect(actions.updating.value).toBe(true)

    finish()
    await pending

    expect(actions.updating.value).toBe(false)
  })
})
