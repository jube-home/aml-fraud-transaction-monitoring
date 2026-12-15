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
import type { IpRecord } from '../types'
import SvirfdFacts from '../SvirfdFacts.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const record = {
  ip: '203.0.113.9',
  hostname: 'host.example.test',
  connection: { networkType: 'residential', mobile: true, hosting: false, satellite: null },
} as unknown as IpRecord

const text = (id: string) => harness!.byTestId(id)!.textContent!.trim()

describe('SvirfdFacts', () => {
  it('shows the facts of its section with their labels', async () => {
    harness = await mountWith(SvirfdFacts, {
      record,
      section: 'identity',
      changed: new Set<string>(),
    })

    expect(harness.byTestId('svirfd-section-identity')!.querySelector('dt')!.textContent).toBe(
      'Reverse DNS name',
    )
    expect(text('svirfd-fact-Hostname')).toBe('host.example.test')
  })

  it('shows nothing when the section has no fact to show', async () => {
    harness = await mountWith(SvirfdFacts, { record, section: 'cloud', changed: new Set<string>() })

    expect(harness.byTestId('svirfd-section-cloud')).toBeNull()
  })

  it('leaves out an ordinary fact that has no value', async () => {
    harness = await mountWith(SvirfdFacts, {
      record: { ...record, hostname: '' },
      section: 'identity',
      changed: new Set<string>(),
    })

    expect(harness.byTestId('svirfd-fact-Hostname')).toBeNull()
  })

  it('says yes, no or not claimed for a claim, whatever its value', async () => {
    harness = await mountWith(SvirfdFacts, {
      record,
      section: 'network',
      changed: new Set<string>(),
    })

    expect(text('svirfd-fact-Connection.Mobile')).toBe('Yes')
    expect(text('svirfd-fact-Connection.Hosting')).toBe('No')
    expect(text('svirfd-fact-Connection.Satellite')).toBe('Not claimed')
  })

  it('marks the facts that changed, case insensitively, and no others', async () => {
    harness = await mountWith(SvirfdFacts, {
      record,
      section: 'network',
      changed: new Set(['connection.mobile']),
    })

    expect(harness.byTestId('svirfd-fact-Connection.Mobile')!.dataset.changed).toBe('true')
    expect(harness.byTestId('svirfd-fact-Connection.Hosting')!.dataset.changed).toBeUndefined()
  })
})
