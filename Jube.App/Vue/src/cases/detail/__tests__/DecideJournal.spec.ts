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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../checklist/__tests__/support'
import { journalLive, journalTagsHost, journalViewsHost } from '../../journal/decideHost'
import DecideJournal from '../DecideJournal.vue'

let harness: Harness | undefined

beforeEach(() => {
  journalLive.value = false
  journalTagsHost.value = null
  journalViewsHost.value = null
})

afterEach(() => harness?.unmount())

describe('DecideJournal', () => {
  it('is a card titled Journal with places for tags and views', async () => {
    harness = await mountWith(DecideJournal, {})

    expect(harness.byTestId('case-decide-journal')?.textContent).toContain('Journal')
    expect(harness.byTestId('case-decide-journal-tags')).not.toBeNull()
    expect(harness.byTestId('case-decide-journal-views')).not.toBeNull()
  })

  it('is hidden until the journal is live and shown when it is', async () => {
    harness = await mountWith(DecideJournal, {})

    const shell = harness.byTestId('case-decide-journal-shell') as HTMLElement

    expect(shell.style.display).toBe('none')

    journalLive.value = true
    await harness.settle()

    expect(shell.style.display).toBe('')
  })

  it('registers its tag and view places so the journal can fill them', async () => {
    harness = await mountWith(DecideJournal, {})

    expect(journalTagsHost.value).toBe(harness.byTestId('case-decide-journal-tags'))
    expect(journalViewsHost.value).toBe(harness.byTestId('case-decide-journal-views'))
  })

  it('releases its places when it goes away', async () => {
    harness = await mountWith(DecideJournal, {})
    harness.unmount()
    harness = undefined

    expect(journalTagsHost.value).toBeNull()
    expect(journalViewsHost.value).toBeNull()
  })
})
