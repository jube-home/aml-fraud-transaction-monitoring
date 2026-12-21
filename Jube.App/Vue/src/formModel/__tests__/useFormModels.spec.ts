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
import { QueryClient, VueQueryPlugin, focusManager } from '@tanstack/vue-query'
import { apiLanguage } from '../../api/language'
import { ApiError } from '../../api/useApi'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import type { FormModel } from '../types'
import { useFormModel, useFormModels } from '../useFormModels'

const models = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({ formModelApi: { models } }))

function formModel(area: string, patch: Partial<FormModel> = {}): FormModel {
  return { area, approval: null, roles: null, values: null, ...patch } as FormModel
}

const hosted: HostedSetup<unknown>[] = []

function mount<T>(client: QueryClient, setup: () => T): HostedSetup<T> {
  const app = runInApp(setup, [[VueQueryPlugin, { queryClient: client }]])

  hosted.push(app)

  return app
}

afterEach(() => {
  for (const app of hosted.splice(0)) app.unmount()
  models.mockReset()
  apiLanguage.value = 'en'
  focusManager.setFocused(undefined)
  vi.useRealTimers()
})

async function load(client = new QueryClient()) {
  const app = mount(client, () => useFormModels())

  await vi.waitFor(() => expect(app.result.query.isSuccess.value).toBe(true))

  return app.result
}

describe('useFormModels', () => {
  it('sorts the models the server sent by area name', async () => {
    models.mockResolvedValue([formModel('Zebra'), formModel('Apple'), formModel('Mango')])

    const forms = await load()

    expect(forms.models.value.map((entry) => entry.area)).toEqual(['Apple', 'Mango', 'Zebra'])
  })

  it('narrows the models to those that carry approval', async () => {
    models.mockResolvedValue([
      formModel('A', { approval: {} as FormModel['approval'] }),
      formModel('B', { roles: {} as FormModel['roles'] }),
      formModel('C'),
    ])

    const forms = await load()

    expect(forms.withApproval.value.map((entry) => entry.area)).toEqual(['A'])
  })

  it('has no models and reports the failure when the list cannot be read', async () => {
    models.mockRejectedValue(new Error('down'))

    const app = mount(new QueryClient(), () => useFormModels())

    await vi.waitFor(() => expect(app.result.query.isError.value).toBe(true))

    expect(app.result.models.value).toEqual([])
    expect(app.result.query.error.value).toEqual(new Error('down'))
  })

  it('gives the model of the area asked for', async () => {
    models.mockResolvedValue([formModel('A'), formModel('B')])

    const app = mount(new QueryClient(), () => useFormModel('B'))

    await vi.waitFor(() => expect(app.result.data.value?.area).toBe('B'))

    expect(app.result.isError.value).toBe(false)
  })

  it('reports a not found error for an area the server did not send once the list has loaded', async () => {
    models.mockResolvedValue([formModel('A')])

    const app = mount(new QueryClient(), () => useFormModel('Nope'))

    expect(app.result.isError.value).toBe(false)

    await vi.waitFor(() => expect(app.result.isError.value).toBe(true))

    expect(app.result.data.value).toBeUndefined()
    expect(app.result.error.value).toBeInstanceOf(ApiError)
    expect((app.result.error.value as ApiError).status).toBe(404)
  })

  it('fetches the list once when it is mounted twice on the same client', async () => {
    models.mockResolvedValue([formModel('A')])

    const client = new QueryClient()
    await load(client)
    const second = mount(client, () => useFormModel('A'))

    await vi.waitFor(() => expect(second.result.data.value?.area).toBe('A'))

    expect(models).toHaveBeenCalledTimes(1)
  })

  it('does not fetch again when it is mounted ten minutes later', async () => {
    models.mockResolvedValue([formModel('A')])

    const client = new QueryClient()
    const first = await load(client)

    expect(first.models.value).toHaveLength(1)

    vi.useFakeTimers()
    await vi.advanceTimersByTimeAsync(10 * 60 * 1000)

    const second = mount(client, () => useFormModel('A'))

    await vi.advanceTimersByTimeAsync(0)

    expect(second.result.data.value?.area).toBe('A')
    expect(models).toHaveBeenCalledTimes(1)
  })

  it('does not fetch again when the window regains focus', async () => {
    models.mockResolvedValue([formModel('A')])

    await load()

    focusManager.setFocused(false)
    focusManager.setFocused(true)
    await Promise.resolve()

    expect(models).toHaveBeenCalledTimes(1)
  })

  it('fetches again under a different key when the api language changes', async () => {
    models.mockResolvedValue([formModel('A')])

    const client = new QueryClient()
    const forms = await load(client)

    apiLanguage.value = 'pl'

    await vi.waitFor(() => expect(models).toHaveBeenCalledTimes(2))
    await vi.waitFor(() => expect(forms.query.isSuccess.value).toBe(true))

    const keys = client
      .getQueryCache()
      .getAll()
      .map((query) => query.queryKey)

    expect(keys).toEqual([
      ['typeModel', 'form', 'en'],
      ['typeModel', 'form', 'pl'],
    ])
  })
})
