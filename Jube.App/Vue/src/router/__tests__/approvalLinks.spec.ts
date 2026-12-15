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

import { describe, expect, it } from 'vitest'
import { createMemoryHistory } from 'vue-router'
import { createQueryClient } from '../../api/queryClient'
import { meQueryOptions } from '../../auth/me'
import { createAppRouter } from '..'

async function landing(address: string): Promise<string> {
  const client = createQueryClient()

  client.setQueryData(meQueryOptions.queryKey, {
    userName: 'alex',
    permissions: [],
    landlord: true,
  } as never)

  const router = createAppRouter(createMemoryHistory(), client)

  await router.push(address)

  return decodeURIComponent(router.currentRoute.value.fullPath)
}

describe('old approval links', () => {
  it('sends the Integrity approvals section to the models page', async () => {
    expect(await landing('/models?path=EntityAnalysisModel:1,~integrity&section=pending')).toBe(
      '/models',
    )
  })

  it('leaves every other Integrity address alone', async () => {
    expect(await landing('/models?path=EntityAnalysisModel:1,~integrity&section=engine')).toBe(
      '/models?path=EntityAnalysisModel:1,~integrity&section=engine',
    )
  })
})
