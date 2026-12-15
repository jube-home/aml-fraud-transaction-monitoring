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
import { defineComponent } from 'vue'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import PendingApprovalStep from '../PendingApprovalStep.vue'

const tasks = vi.fn()
const instances = vi.fn()
const start = vi.fn()

vi.mock('../../process/taskApi', async (original) => ({
  ...(await original<typeof import('../../process/taskApi')>()),
  taskApi: { list: () => tasks() },
}))
vi.mock('../../process/instanceApi', async (original) => ({
  ...(await original<typeof import('../../process/instanceApi')>()),
  instanceApi: { list: () => instances() },
}))
vi.mock('../../integrity/approvalStep', async (original) => ({
  ...(await original<typeof import('../../integrity/approvalStep')>()),
  startApproval: (...args: unknown[]) => start(...args),
}))
vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: {
    queryKey: ['me'],
    queryFn: () => Promise.resolve({ permissions: [44, 45] }),
  },
}))
vi.mock('../../process/TaskActions.vue', () => ({
  default: defineComponent({
    setup: () => () => null,
  }),
}))

const entity = {
  kind: 1,
  entityId: 7,
  name: 'Rule',
  version: 3,
  deleted: false,
  makerUser: 'maker',
  parentId: null,
  values: [],
  valueCount: 0,
  change: 'edit' as const,
}

const key = 'approval:1:7:3'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  vi.clearAllMocks()
})

const settle = () => new Promise((resolve) => setTimeout(resolve, 20))

describe('PendingApprovalStep', () => {
  it('shows the step waiting on the viewer, named for what it reviews', async () => {
    tasks.mockResolvedValue([
      {
        taskId: 't1',
        businessKey: key,
        name: 'Review the change',
        description: 'Check it',
        definitionName: 'Approval',
        offersOutcome: true,
        dueDate: null,
        overdue: false,
      },
    ])
    instances.mockResolvedValue([])
    harness = await mountWith(PendingApprovalStep, { entity })
    await settle()

    expect(harness.byTestId('pending-step-1-7')?.textContent).toContain('Review the change')
    expect(harness.byTestId('pending-step-1-7')?.textContent).toContain('Check it')
  })

  it('says only that it is with the process when the step is not the viewer’s', async () => {
    tasks.mockResolvedValue([])
    instances.mockResolvedValue([
      {
        instanceId: 1,
        definitionKey: 'approval-review',
        definitionName: 'Approval review',
        businessKey: key,
        startedUser: 'maker',
        state: 'ACTIVE',
      },
    ])
    harness = await mountWith(PendingApprovalStep, { entity })
    await settle()

    expect(harness.byTestId('pending-step-1-7')?.textContent).toContain('Approval review')
    expect(harness.byTestId('pending-send-1-7')).toBeNull()
  })

  it('offers to send the change when the model is bound and nothing is running', async () => {
    tasks.mockResolvedValue([])
    instances.mockResolvedValue([])
    start.mockResolvedValue({ instanceId: 5, alreadyStarted: false })
    harness = await mountWith(PendingApprovalStep, { entity, bound: true })
    await settle()

    const button = harness.byTestId('pending-send-1-7') as HTMLButtonElement

    expect(button).not.toBeNull()
    button.click()
    await settle()

    expect(start).toHaveBeenCalledWith(1, 7, 3)
  })

  it('shows nothing when the model has no approval process', async () => {
    tasks.mockResolvedValue([])
    instances.mockResolvedValue([])
    harness = await mountWith(PendingApprovalStep, { entity, bound: false })
    await settle()

    expect(harness.byTestId('pending-step-1-7')).toBeNull()
  })
})
