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
import { afterEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, h } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import RecordProcessView from '../RecordProcessView.vue'

vi.mock('../ProcessOfferPanel.vue', () => ({
  default: defineComponent({
    props: ['kind', 'guid'],
    setup: (props) => () =>
      h('div', {
        'data-testid': 'offer-panel',
        'data-kind': String(props.kind),
        'data-guid': props.guid,
      }),
  }),
}))

vi.mock('../WorkflowProcesses.vue', () => ({
  default: defineComponent({
    props: ['workflowId', 'guid'],
    setup: (props) => () =>
      h('div', {
        'data-testid': 'workflow-processes',
        'data-id': String(props.workflowId),
        'data-guid': props.guid,
      }),
  }),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('RecordProcessView', () => {
  it('shows the processes of a workflow and what it offers together, for a combined host with a record', async () => {
    harness = await mountWith(RecordProcessView, {
      host: { kind: 4, combined: true },
      guid: 'g-1',
      recordId: 12,
    })

    expect(harness.byTestId('record-process-view')!.getAttribute('aria-label')).toBe('Processes')
    expect(harness.byTestId('workflow-processes')!.dataset.id).toBe('12')
    expect(harness.byTestId('offer-panel')).toBeNull()
  })

  it('shows the offered processes of the record for a host that is not combined', async () => {
    harness = await mountWith(RecordProcessView, { host: { kind: 3 }, guid: 'g-2' })

    expect(harness.byTestId('record-process-view')!.getAttribute('aria-label')).toBe(
      'Offered processes',
    )
    expect(harness.byTestId('offer-panel')!.dataset.kind).toBe('3')
    expect(harness.byTestId('offer-panel')!.dataset.guid).toBe('g-2')
  })

  it('falls back to the offered processes for a combined host whose record is not saved yet', async () => {
    harness = await mountWith(RecordProcessView, { host: { kind: 4, combined: true }, guid: 'g-3' })

    expect(harness.byTestId('workflow-processes')).toBeNull()
    expect(harness.byTestId('offer-panel')).not.toBeNull()
  })

  it('asks to close', async () => {
    harness = await mountWith(RecordProcessView, { host: { kind: 3 }, guid: 'g-2' }, ['close'])

    harness.byTestId('record-process-close')!.click()

    expect(harness.mounted.emitted.close).toHaveLength(1)
  })
})
