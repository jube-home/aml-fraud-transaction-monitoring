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
import { conversationRunAddress } from '../conversationRunAddress'

let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  api?.restore()
  api = undefined
})

describe('conversationRunAddress', () => {
  it('asks which conversation holds the run and writes the address of the run inside it', async () => {
    api = stubApi([
      [
        'GET',
        /\/api\/AskJoobyConversationSearch\/Turns\/11$/,
        () => ({ status: 200, body: { rootRunId: 11, conversationId: 21 } }),
      ],
    ])

    expect(await conversationRunAddress(11)).toBe('conversation:21/run:11')
    expect(api.calls.map((call) => `${call.method} ${call.path}`)).toEqual([
      'GET /api/AskJoobyConversationSearch/Turns/11',
    ])
  })

  it.each([403, 404, 500])('has no address when the server answers %i', async (status) => {
    api = stubApi([['GET', /\/Turns\/\d+$/, () => ({ status })]])

    expect(await conversationRunAddress(11)).toBeUndefined()
  })
})
