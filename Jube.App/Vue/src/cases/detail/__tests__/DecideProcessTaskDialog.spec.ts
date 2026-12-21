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
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../checklist/__tests__/support'
import type { ProcessTask } from '../../../process/taskApi'
import DecideProcessTaskDialog from '../DecideProcessTaskDialog.vue'

const task = {
  taskId: 'n1',
  name: 'Acknowledge',
  instanceId: 3,
  caseId: 9041,
  caseKey: 'AccountId',
  caseKeyValue: 'A-1',
  caseWorkflowFormId: null,
  assignee: null,
  claimedByMe: false,
  offersOutcome: true,
  decisionRequestId: null,
  subject: 'A change',
} as unknown as ProcessTask

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('DecideProcessTaskDialog', () => {
  it('puts the actions in the footer, destructive last and apart, and shows a refusal', async () => {
    stub = stubApi([
      [
        'POST',
        /\/ProcessTask\/n1\/Complete$/,
        () => ({ status: 409, body: { message: 'Someone else holds this step.' } }),
      ],
    ])
    harness = await mountWith(DecideProcessTaskDialog, { open: true, task }, ['close'])
    await harness.settle()

    const approve = harness.byTestId('task-approve')!
    const buttons = [...approve.closest('footer')!.querySelectorAll('button')]

    expect(buttons.map((button) => button.textContent?.trim())).toEqual([
      'Cancel',
      'Approve',
      'Reject',
    ])
    expect(harness.byTestId('case-process-task-dialog-subtitle')!.textContent).toContain('C-9041')

    approve.click()
    await harness.settle()

    expect(harness.byTestId('case-process-task-dialog')!.textContent).toContain(
      'Someone else holds this step.',
    )
    expect(harness.mounted.emitted.close).toBeUndefined()
  })
})
