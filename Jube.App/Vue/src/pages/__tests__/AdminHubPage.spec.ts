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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import AdminHubPage from '../AdminHubPage.vue'

const me = vi.fn()
const push = vi.fn()
let hub = 'processes'

vi.mock('vue-router', () => ({
  useRoute: () => ({ meta: { hub } }),
  useRouter: () => ({ push }),
}))

vi.mock('../../auth/me', () => ({
  meQueryOptions: {
    queryKey: ['me-admin-hub-test'],
    queryFn: () => me(),
  },
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  hub = 'processes'
  vi.clearAllMocks()
})

const cardIds = (): string[] =>
  [...(harness?.root.querySelectorAll('[data-testid^="hub-open-"]') ?? [])].map((button) =>
    button.getAttribute('data-testid')!.replace('hub-open-', ''),
  )

describe('AdminHubPage', () => {
  it('shows every card of the hub to a person who holds every permission', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [44, 81, 82, 85, 86] })
    harness = await mountWith(AdminHubPage, {})

    expect(cardIds().sort()).toEqual(
      ['definitions', 'hooks', 'instances', 'map', 'status', 'workingHours'].sort(),
    )
    expect(harness.byTestId('adminHub-denied')).toBeNull()
  })

  it('groups the cards by what kind of page they open', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [44, 81, 82, 85, 86] })
    harness = await mountWith(AdminHubPage, {})

    const within = (kind: string): string[] =>
      [
        ...harness!
          .byTestId(`adminHub-group-${kind}`)!
          .querySelectorAll('[data-testid^="hub-open-"]'),
      ].map((button) => button.getAttribute('data-testid')!.replace('hub-open-', ''))

    expect(within('records')).toEqual(['definitions', 'hooks', 'workingHours'])
    expect(within('reports')).toEqual(['instances', 'status', 'map'])
    expect(harness.byTestId('adminHub-group-tools')).toBeNull()
  })

  it('hides the cards a person may not open, and the group that empties', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [86] })
    harness = await mountWith(AdminHubPage, {})

    expect(cardIds()).toEqual(['status'])
    expect(harness.byTestId('adminHub-group-records')).toBeNull()
    expect(harness.byTestId('adminHub-group-tools')).toBeNull()
  })

  it('tells a person with no permitted card, and shows no cards', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [] })
    harness = await mountWith(AdminHubPage, {})

    expect(cardIds()).toEqual([])
    expect(harness.byTestId('adminHub-denied')).not.toBeNull()
  })

  it('keeps landlord-only cards from a tenant user and gives them to a landlord', async () => {
    hub = 'platform'
    me.mockResolvedValue({ landlord: false, permissions: [35] })
    harness = await mountWith(AdminHubPage, {})

    expect(cardIds()).toEqual(['security'])
    harness.unmount()

    me.mockResolvedValue({ landlord: true, permissions: [] })
    harness = await mountWith(AdminHubPage, {})

    expect(cardIds().sort()).toEqual(['performance', 'security', 'telemetry', 'tenants'])
  })

  it('opens the page of a card by its route name', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [85] })
    harness = await mountWith(AdminHubPage, {})

    ;(harness.byTestId('hub-open-hooks') as HTMLButtonElement).click()

    expect(push).toHaveBeenCalledWith({ name: 'adminProcessHooks' })
  })

  it('has a heading naming the hub', async () => {
    me.mockResolvedValue({ landlord: false, permissions: [85] })
    harness = await mountWith(AdminHubPage, {})

    expect(harness.root.querySelector('h1')?.textContent?.trim()).toBe('Processes')
  })
})
