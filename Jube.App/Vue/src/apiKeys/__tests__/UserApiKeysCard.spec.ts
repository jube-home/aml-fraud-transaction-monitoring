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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'

const list = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({ apiKeyApi: { list } }))

import UserApiKeysCard from '../UserApiKeysCard.vue'

let harness: Harness | undefined

beforeEach(() => {
  list.mockReset()
})

afterEach(() => harness?.unmount())

describe('UserApiKeysCard', () => {
  it('asks for the keys of the user and shows how many there are', async () => {
    list.mockResolvedValue([{ id: 1 }, { id: 2 }])

    harness = await mountWith(UserApiKeysCard, { userRegistryId: 12 })

    expect(list).toHaveBeenCalledWith(12)
    expect(harness.byTestId('hub-apiKeys')?.textContent).toContain('API keys')
    expect(harness.byTestId('hub-apiKeys')?.textContent).toContain(
      'Keys that let a service call the API as this user.',
    )
    expect(harness.byTestId('hub-total-apiKeys')?.textContent).toBe('2')
  })

  it('shows zero when the user has no keys', async () => {
    list.mockResolvedValue([])

    harness = await mountWith(UserApiKeysCard, { userRegistryId: 12 })

    expect(harness.byTestId('hub-total-apiKeys')?.textContent).toBe('0')
  })

  it('shows that the keys are unavailable when the request fails', async () => {
    list.mockRejectedValue(new Error('refused'))

    harness = await mountWith(UserApiKeysCard, { userRegistryId: 12 })

    expect(harness.byTestId('hub-apiKeys')?.textContent).toContain('n/a')
    expect(harness.byTestId('hub-total-apiKeys')).toBeNull()
  })

  it('shows a loading status while the keys are being fetched', async () => {
    list.mockReturnValue(new Promise(() => undefined))

    harness = await mountWith(UserApiKeysCard, { userRegistryId: 12 })

    expect(harness.root.querySelector('[role="status"]')).not.toBeNull()
  })

  it('emits open when the card is opened', async () => {
    list.mockResolvedValue([])

    harness = await mountWith(UserApiKeysCard, { userRegistryId: 12 }, ['open'])
    harness.byTestId('hub-open-apiKeys')!.click()

    expect(harness.mounted.emitted.open).toHaveLength(1)
  })
})
