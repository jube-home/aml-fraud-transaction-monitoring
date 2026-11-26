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
import { journalLive, journalTagsHost, journalViewsHost } from '../decideHost'

describe('decideHost', () => {
  it('starts with no tag host, no view host and the journal not live', () => {
    expect(journalTagsHost.value).toBeNull()
    expect(journalViewsHost.value).toBeNull()
    expect(journalLive.value).toBe(false)
  })

  it('holds the element a page registers and releases it again', () => {
    const element = document.createElement('div')

    journalTagsHost.value = element
    journalViewsHost.value = element
    journalLive.value = true

    expect(journalTagsHost.value).toBe(element)
    expect(journalViewsHost.value).toBe(element)
    expect(journalLive.value).toBe(true)

    journalTagsHost.value = null
    journalViewsHost.value = null
    journalLive.value = false

    expect(journalTagsHost.value).toBeNull()
  })
})
