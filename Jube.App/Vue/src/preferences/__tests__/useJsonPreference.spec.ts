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
import { createPinia } from 'pinia'
import { createI18nInstance } from '../../i18n'
import { useToastStore } from '../../stores/toasts'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { preferenceKey } from '../api'
import { useJsonPreference } from '../useJsonPreference'

const get = vi.hoisted(() => vi.fn())
const put = vi.hoisted(() => vi.fn())

vi.mock('../api', async (original) => ({
  ...(await original<typeof import('../api')>()),
  preferenceApi: { get, put },
}))

let hosted: HostedSetup<ReturnType<typeof useJsonPreference<string[]>>> | undefined

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  get.mockReset()
  put.mockReset()
})

function mount() {
  const client = new QueryClient()
  const pinia = createPinia()

  hosted = runInApp(
    () =>
      useJsonPreference<string[]>(
        'paletteRecents',
        (json) => (json === null ? [] : (JSON.parse(json) as string[])),
        (value) => JSON.stringify(value),
      ),
    [createI18nInstance(), pinia, [VueQueryPlugin, { queryClient: client }]],
  )

  return { preference: hosted.result, client, toasts: useToastStore(pinia) }
}

describe('useJsonPreference', () => {
  it('parses the stored json once loaded and is empty before', async () => {
    get.mockResolvedValue({ key: 'paletteRecents', json: '["a","b"]' })
    const { preference } = mount()

    expect(preference.loaded.value).toBe(false)
    expect(preference.value.value).toEqual([])

    await vi.waitFor(() => expect(preference.loaded.value).toBe(true))

    expect(get).toHaveBeenCalledWith('paletteRecents')
    expect(preference.value.value).toEqual(['a', 'b'])
  })

  it('parses a missing preference as null', async () => {
    get.mockResolvedValue(null)
    const { preference } = mount()

    await vi.waitFor(() => expect(preference.loaded.value).toBe(true))

    expect(preference.value.value).toEqual([])
  })

  it('shows the new value at once and puts the serialised json to the server', async () => {
    get.mockResolvedValue(null)
    put.mockResolvedValue({})
    const { preference } = mount()

    await vi.waitFor(() => expect(preference.loaded.value).toBe(true))
    await preference.set(['x'])

    expect(put).toHaveBeenCalledWith('paletteRecents', '["x"]')
    expect(preference.value.value).toEqual(['x'])
  })

  it('puts the previous value back and raises an error toast when the save fails', async () => {
    get.mockResolvedValue({ key: 'paletteRecents', json: '["a"]' })
    put.mockRejectedValue(new Error('down'))
    const { preference, client, toasts } = mount()

    await vi.waitFor(() => expect(preference.loaded.value).toBe(true))
    await preference.set(['x'])

    expect(client.getQueryData(preferenceKey('paletteRecents'))).toEqual({
      key: 'paletteRecents',
      json: '["a"]',
    })
    expect(toasts.items.map((toast) => toast.kind)).toEqual(['error'])
  })
})
