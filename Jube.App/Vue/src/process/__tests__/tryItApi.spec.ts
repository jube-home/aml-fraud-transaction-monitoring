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
import { stubApi } from '../../cases/checklist/__tests__/support'
import { tryItApi } from '../editor/tryItApi'

let api: ReturnType<typeof stubApi> | undefined

afterEach(() => api?.restore())

describe('tryItApi', () => {
  it('names the stored version in the address and sends no document', async () => {
    api = stubApi([['POST', /Version/, () => ({ status: 200, body: {} })]])

    await tryItApi.dryRunVersion(4, { variables: [], choices: [], results: [], failingSteps: [] })
    await tryItApi.backtestVersion(5, {
      caseWorkflowGuid: null,
      caseWorkflowStatusGuid: null,
      sampleSize: 10,
      from: null,
      to: null,
      variables: [],
      weights: [],
    })

    expect(api.calls.map((call) => call.path)).toEqual([
      '/api/ProcessDryRun/Version/4',
      '/api/ProcessBacktest/Version/5',
    ])

    for (const call of api.calls) expect(call.body).not.toHaveProperty('content')
  })
})
