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
import { modelOverrideArea } from '../forceApproval'
import OverrideApprovalReview from '../OverrideApprovalReview.vue'

vi.mock('../../components/ApprovalPanel.vue', () => ({
  default: defineComponent({
    props: ['endpoint', 'approval', 'entityId'],
    emits: ['changed'],
    setup:
      (props, { emit }) =>
      () =>
        h('button', {
          'data-testid': 'approval-panel',
          'data-endpoint': props.endpoint,
          'data-entity': String(props.entityId),
          onClick: () => emit('changed'),
        }),
  }),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const props = { area: modelOverrideArea, entityId: 12, name: 'Fraud' }

describe('OverrideApprovalReview', () => {
  it('is titled with the name of the override under review and explains the second approval', async () => {
    harness = await mountWith(OverrideApprovalReview, props)

    expect(harness.root.querySelector('h2, h3')!.textContent).toContain(
      'Approval of Force override',
    )
    expect(harness.root.querySelector('h2, h3')!.textContent).toContain('Fraud')
    expect(harness.byTestId('override-approval-note')!.textContent).toContain(
      'second person with the approval permission',
    )
  })

  it('gives the approval panel the area endpoint and the entity', async () => {
    harness = await mountWith(OverrideApprovalReview, props)

    expect(harness.byTestId('approval-panel')!.dataset.endpoint).toBe(
      '/api/EntityAnalysisModelOverride',
    )
    expect(harness.byTestId('approval-panel')!.dataset.entity).toBe('12')
  })

  it('passes a change in the approval panel up and closes on request', async () => {
    harness = await mountWith(OverrideApprovalReview, props, ['changed', 'close'])

    harness.byTestId('approval-panel')!.click()
    harness.byTestId('override-approval-close')!.click()

    expect(harness.mounted.emitted.changed).toHaveLength(1)
    expect(harness.mounted.emitted.close).toHaveLength(1)
  })
})
