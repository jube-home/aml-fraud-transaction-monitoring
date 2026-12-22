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

import { Gauge } from 'lucide-vue-next'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { AreaRoot } from '../../areaStory/types'
import type { FormModel } from '../../formModel/types'

const models = vi.hoisted(() => vi.fn())
const records = vi.hoisted(() => vi.fn())

vi.mock('../../formModel/api', () => ({ formModelApi: { models, records } }))

import AreaRootCard from '../AreaRootCard.vue'

let harness: Harness | undefined

const root: AreaRoot = {
  id: 'lists',
  title: 'Lists',
  singular: 'List',
  hint: 'Reference data',
  area: 'List',
}

beforeEach(() => {
  models.mockReset()
  records.mockReset()
  models.mockResolvedValue([{ area: 'List' } as unknown as FormModel])
  records.mockResolvedValue([{ id: 1 }, { id: 2 }])
})

afterEach(() => harness?.unmount())

describe('AreaRootCard', () => {
  it('shows the title, the hint and how many records the area has', async () => {
    harness = await mountWith(AreaRootCard, { root })

    expect(models).toHaveBeenCalledTimes(1)
    expect(records).toHaveBeenCalledWith({ area: 'List' }, undefined)
    expect(harness.byTestId('hub-lists')?.textContent).toContain('Lists')
    expect(harness.byTestId('hub-lists')?.textContent).toContain('Reference data')
    expect(harness.byTestId('hub-total-lists')?.textContent).toBe('2')
  })

  it('shows a count of zero for an empty area', async () => {
    records.mockResolvedValue([])

    harness = await mountWith(AreaRootCard, { root })

    expect(harness.byTestId('hub-total-lists')?.textContent).toBe('0')
  })

  it('shows no count and asks for nothing when the root has no area', async () => {
    harness = await mountWith(AreaRootCard, { root: { ...root, area: undefined } })

    expect(models).toHaveBeenCalledTimes(1)
    expect(records).not.toHaveBeenCalled()
    expect(harness.byTestId('hub-total-lists')).toBeNull()
  })

  it('says it could not load when the records request fails', async () => {
    records.mockRejectedValue(new Error('refused'))

    harness = await mountWith(AreaRootCard, { root })

    expect(harness.byTestId('hub-lists')?.textContent).toContain('Could not load')
    expect(harness.byTestId('hub-total-lists')).toBeNull()
  })

  it('draws the icon of the root when it has one', async () => {
    harness = await mountWith(AreaRootCard, { root: { ...root, icon: Gauge } })

    expect(harness.byTestId('hub-lists')?.querySelector('svg')).not.toBeNull()
  })

  it('emits open when the card is opened', async () => {
    harness = await mountWith(AreaRootCard, { root }, ['open'])

    harness.byTestId('hub-open-lists')!.click()

    expect(harness.mounted.emitted.open).toHaveLength(1)
  })
})
