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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import ServerChart from '../ServerChart.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('ServerChart', () => {
  it('says there is nothing to chart when the server answers 200 with a sentence', async () => {
    stub = stubApi([
      [
        'POST',
        /^\/api\/CaseAnalytics\/Chart\/RuleEffort$/,
        () => ({ status: 200, body: 'There is nothing to chart for this view.' }),
      ],
    ])

    harness = await mountWith(ServerChart, {
      url: '/api/CaseAnalytics/Chart/RuleEffort',
      body: { dark: false },
      label: 'Rule effort',
    })
    await harness.settle()

    expect(harness.byTestId('server-chart-empty')!.textContent).toContain(
      'There is nothing to chart for this view.',
    )
    expect(harness.root.querySelector('[role="alert"]')).toBeNull()
  })

  it('says it from a 400 only when asked to', async () => {
    stub = stubApi([
      [
        'POST',
        /^\/api\/CaseAnalytics\/Chart\/RuleEffort$/,
        () => ({ status: 400, body: 'There is nothing to chart for this view.' }),
      ],
    ])

    harness = await mountWith(ServerChart, {
      url: '/api/CaseAnalytics/Chart/RuleEffort',
      body: { dark: false },
      label: 'Rule effort',
      emptyOnRefusal: true,
    })
    await harness.settle()

    expect(harness.byTestId('server-chart-empty')).not.toBeNull()
  })
})
