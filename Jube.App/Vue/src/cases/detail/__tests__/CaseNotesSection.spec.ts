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
import { mountWith, type Harness } from '../../checklist/__tests__/support'
import CaseNotesSection from '../CaseNotesSection.vue'
import type { CaseNoteEntry } from '../types'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

function narrative(overrides: Partial<CaseNoteEntry> = {}): CaseNoteEntry {
  return {
    id: 1,
    caseId: 7,
    createdDate: '2026-11-18T10:00:00Z',
    createdUser: 'Administrator',
    note: 'On 18 November a payment was made.',
    action: null,
    priority: null,
    sourceId: 3,
    kindId: 2,
    version: 1,
    ...overrides,
  }
}

async function mount(props: Record<string, unknown>): Promise<Harness> {
  return mountWith(CaseNotesSection, { notes: [], loading: false, failed: false, ...props })
}

describe('the narrative states of the notes section', () => {
  it('says the narrative is off for a Workflow that has it off and the case has none', async () => {
    harness = await mount({ caseId: 7, narrativeEnabled: false, closed: false })

    expect(harness.byTestId('case-narrative-off')?.textContent).toContain('Narrative is off')
  })

  it('leaves the promise of a narrative to the head of the case for an open case that has none yet', async () => {
    harness = await mount({ caseId: 7, narrativeEnabled: true, closed: false })

    expect(harness.root.querySelector('[data-testid^="case-narrative"]')).toBeNull()
  })

  it('says closed cases are not narrated rather than promising one', async () => {
    harness = await mount({ caseId: 7, narrativeEnabled: true, closed: true })

    expect(harness.byTestId('case-narrative-closed')).not.toBeNull()
  })

  it('says nothing until the Workflow settings are known, and does not repeat the narrative of this case', async () => {
    harness = await mount({ caseId: 7, closed: false })

    expect(harness.root.querySelector('[data-testid^="case-narrative-"]')).toBeNull()
    harness.unmount()

    harness = await mount({
      caseId: 7,
      narrativeEnabled: false,
      closed: false,
      notes: [narrative()],
    })

    expect(harness.root.querySelector('[data-testid^="case-narrative"]')).toBeNull()
  })

  it('shows no narrative among the notes, not even that of another case of the same key', async () => {
    harness = await mount({
      caseId: 7,
      narrativeEnabled: true,
      closed: true,
      notes: [narrative({ caseId: 9 })],
    })

    expect(harness.byTestId('case-narrative')).toBeNull()
    expect(harness.byTestId('case-narrative-closed')).not.toBeNull()
  })
})
