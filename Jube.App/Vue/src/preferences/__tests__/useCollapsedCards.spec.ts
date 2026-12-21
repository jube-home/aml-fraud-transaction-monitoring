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
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { useCollapsedCards } from '../useCollapsedCards'

const get = vi.hoisted(() => vi.fn())
const put = vi.hoisted(() => vi.fn())

vi.mock('../api', async (original) => ({
  ...(await original<typeof import('../api')>()),
  preferenceApi: { get, put },
}))

let hosted: HostedSetup<ReturnType<typeof useCollapsedCards>> | undefined

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  get.mockReset()
  put.mockReset()
})

function mount() {
  hosted = runInApp(
    () => useCollapsedCards(),
    [createI18nInstance(), createPinia(), [VueQueryPlugin, { queryClient: new QueryClient() }]],
  )

  return hosted.result
}

const stored = (keys: string[]) => ({ key: 'collapsedCards', json: JSON.stringify(keys) })
const sent = () => JSON.parse(put.mock.calls.at(-1)![1] as string) as string[]

describe('useCollapsedCards', () => {
  it('has every card open for a user with nothing stored', async () => {
    get.mockResolvedValue(null)
    const cards = mount()

    expect(cards.isOpen('form:Tag:Audit')).toBe(true)
    await vi.waitFor(() => expect(get).toHaveBeenCalledWith('collapsedCards'))
    expect(cards.isOpen('form:Tag:Audit')).toBe(true)
  })

  it('has only the cards the user collapsed closed', async () => {
    get.mockResolvedValue(stored(['form:Tag:Audit']))
    const cards = mount()

    await vi.waitFor(() => expect(cards.isOpen('form:Tag:Audit')).toBe(false))
    expect(cards.isOpen('form:Other:Audit')).toBe(true)
  })

  it('stores a collapse beside those already stored, even when made before they load', async () => {
    get.mockResolvedValue(stored(['a']))
    put.mockResolvedValue({})
    const cards = mount()

    await cards.remember('b', false)

    expect(put).toHaveBeenCalledWith('collapsedCards', expect.any(String))
    expect(sent()).toEqual(['a', 'b'])
    await vi.waitFor(() => expect(cards.isOpen('b')).toBe(false))
  })

  it('forgets a card that is opened again and stores nothing when nothing changes', async () => {
    get.mockResolvedValue(stored(['a', 'b']))
    put.mockResolvedValue({})
    const cards = mount()

    await cards.remember('a', true)
    await cards.remember('b', false)

    expect(put).toHaveBeenCalledTimes(1)
    expect(sent()).toEqual(['b'])
  })

  it('does not overwrite what is stored when it cannot be read', async () => {
    get.mockRejectedValue(new Error('down'))
    const cards = mount()

    await cards.remember('b', false)

    expect(put).not.toHaveBeenCalled()
  })

  it('drops the oldest entries rather than exceed what the server accepts', async () => {
    get.mockResolvedValue(stored(Array.from({ length: 400 }, (_, i) => `${i}`.padStart(50, 'x'))))
    put.mockResolvedValue({})
    const cards = mount()

    await cards.remember('newest', false)

    expect((put.mock.calls.at(-1)![1] as string).length).toBeLessThanOrEqual(20000)
    expect(sent().at(-1)).toBe('newest')
  })

  it('keeps an element holding an error open and stores nothing', async () => {
    get.mockResolvedValue(null)
    const cards = mount()
    const details = document.createElement('details')

    cards.toggled('a', { target: details } as unknown as Event, true)

    expect(details.open).toBe(true)
    expect(put).not.toHaveBeenCalled()
  })
})
