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
import TablePortHost from './TablePortHost.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('TablePort', () => {
  it('bounds a table in the same port as the grids, scrolling on both axes', async () => {
    harness = await mountWith(TablePortHost, {})

    const port = harness.byTestId('table-port')!

    expect(port.className).toContain('max-h-[var(--grid-port,max(24rem,calc(100dvh-16rem)))]')
    expect(port.className).toContain('overflow-auto')
    expect(port.querySelector('[data-testid="ported-table"]')).not.toBeNull()
  })
})
