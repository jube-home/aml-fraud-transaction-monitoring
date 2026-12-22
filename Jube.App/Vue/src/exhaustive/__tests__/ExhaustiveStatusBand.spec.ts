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

import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import ExhaustiveStatusBand from '../ExhaustiveStatusBand.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const instance = {
  id: 1,
  guid: 'g',
  name: 'FraudScore',
  statusId: 16,
  models: 1,
  modelsSinceBest: 0,
  score: 0.9,
  topologyComplexity: 1,
  anomalySummary: null,
  completedDate: null,
  updatedDate: null,
  createdDate: null,
  createdUser: null,
  dataSourceId: null,
  filter: false,
  anomaly: false,
  bootstrap: false,
  active: true,
  monitoringThreshold: 0.8,
}

async function band(canActivate: boolean): Promise<HTMLInputElement> {
  harness = await mountWith(ExhaustiveStatusBand, { instance, canActivate }, ['threshold'])
  await harness.settle()

  return harness.byTestId('exhaustive-threshold') as HTMLInputElement
}

function enter(box: HTMLInputElement, value: string): void {
  box.value = value
  box.dispatchEvent(new Event('change', { bubbles: true }))
}

describe('ExhaustiveStatusBand threshold', () => {
  it('shows the threshold and sends a new value, or none when emptied', async () => {
    const box = await band(true)

    expect(box.value).toBe('0.8')

    enter(box, '0.8')
    enter(box, '0.9')
    enter(box, '')

    expect(harness!.mounted.emitted.threshold).toEqual([[0.9], [null]])
  })

  it('cannot be changed without the activate permission', async () => {
    expect((await band(false)).disabled).toBe(true)
  })
})
