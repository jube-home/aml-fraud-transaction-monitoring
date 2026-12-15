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
import { mountWith, stubApi, type Harness } from '../cases/checklist/__tests__/support'
import ApiKeyPanel from '../apiKeys/ApiKeyPanel.vue'
import ApprovalDecisionCard from '../components/ApprovalDecisionCard.vue'
import ValueGrid from '../components/ValueGrid.vue'
import DatasetUpload from '../dataset/DatasetUpload.vue'
import PermissionAllocation from '../permissions/PermissionAllocation.vue'
import PreservationTake from '../preservation/PreservationTake.vue'
import RoleAllocation from '../roleAllocation/RoleAllocation.vue'
import { useConfirmStore } from '../stores/confirm'

vi.mock('../components/DataGrid.vue', async () => {
  const { defineComponent, h } = await import('vue')

  return {
    default: defineComponent({
      props: { rows: { type: Array, default: () => [] } },
      emits: ['action', 'input'],
      setup:
        (props, { emit }) =>
        () =>
          h(
            'div',
            (props.rows as { id?: number }[]).flatMap((row) => [
              ...['edit', 'cancel'].map((id) =>
                h('button', {
                  'data-testid': `${id}-${row.id}`,
                  onClick: () => emit('action', { id, row }),
                }),
              ),
              h('input', {
                'data-testid': `input-${row.id}`,
                onInput: (event: Event) =>
                  emit('input', {
                    field: 'listValue',
                    row,
                    value: (event.target as HTMLInputElement).value,
                  }),
              }),
            ]),
          ),
    }),
  }
})

vi.mock('../components/FileUpload.vue', () => ({
  default: defineComponent({
    props: { upload: { type: Function, required: true } },
    setup: (props) => () =>
      h('button', {
        'data-testid': 'file',
        onClick: () => void props.upload(new File(['a'], 'a.csv')),
      }),
  }),
}))

vi.mock('vue-router', async (original) => ({
  ...(await original<typeof import('vue-router')>()),
  RouterLink: { render: () => null },
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
})

function unsaved(): boolean {
  const event = new Event('beforeunload', { cancelable: true })

  window.dispatchEvent(event)

  return event.defaultPrevented
}

async function type(testId: string, value: string): Promise<void> {
  const input = harness!.byTestId(testId) as HTMLInputElement

  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

async function press(testId: string): Promise<void> {
  ;(harness!.byTestId(testId) as HTMLElement).click()
  await harness!.settle()
}

describe('unsaved input is not lost silently', () => {
  it('counts an edited list value and asks before Cancel drops it', async () => {
    stub = stubApi([
      [
        'GET',
        /EntityAnalysisModelListValue/,
        () => ({ status: 200, body: [{ id: 5, listValue: 'abc', deletedUser: null }] }),
      ],
    ])
    harness = await mountWith(ValueGrid, {
      config: {
        endpoint: '/api/EntityAnalysisModelListValue',
        readParameter: 'entityAnalysisModelListId',
        parentField: 'entityAnalysisModelListId',
        parentKind: 12,
        valueFields: [{ field: 'listValue', title: 'Value', type: 'string' }],
      },
      parentId: 3,
    })

    await press('edit-5')
    expect(unsaved()).toBe(false)

    await type('input-5', 'abd')
    expect(unsaved()).toBe(true)

    await press('cancel-5')
    const confirm = useConfirmStore(harness.pinia)
    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await harness.settle()
    expect(unsaved()).toBe(true)

    await type('input-5', 'abc')
    expect(unsaved()).toBe(false)
  })

  it('counts a changed role allocation until it is discarded', async () => {
    stub = stubApi([
      ['GET', /RoleRegistry$/, () => ({ status: 200, body: [{ id: 1, guid: 'r', name: 'R' }] })],
    ])
    harness = await mountWith(RoleAllocation, {
      baseEndpoint: '/api/EntityAnalysisModelRole',
      parentKeyField: 'entityAnalysisModelGuid',
      guid: 'g',
    })

    expect(unsaved()).toBe(false)
    await press('transfer-assign-all')
    expect(unsaved()).toBe(true)

    await press('role-discard')
    expect(unsaved()).toBe(false)
  })

  it('counts a toggled permission until it is discarded', async () => {
    stub = stubApi([
      ['GET', /PermissionSpecification/, () => ({ status: 200, body: [{ id: 3, name: 'Read' }] })],
    ])
    harness = await mountWith(PermissionAllocation, { roleRegistryId: 1 })
    expect(unsaved()).toBe(false)

    await press('permission-3')
    expect(unsaved()).toBe(true)

    await press('permission-discard')
    expect(unsaved()).toBe(false)
  })

  it('counts an unconfirmed upload and asks before Cancel removes it', async () => {
    const dataset = {
      id: 4,
      kind: 'Csv',
      statusId: 0,
      name: 'a',
      rowCount: 1,
      columnCount: 0,
      sizeBytes: 1,
      warnings: [],
      columns: [],
    }
    const upload = { guid: 'u', kind: 'Csv', statusId: 3, datasetId: 4 }
    const { datasetUploadStatus } = await import('../dataset/model')
    upload.statusId = datasetUploadStatus.succeeded
    stub = stubApi([
      ['POST', /Upload/, () => ({ status: 200, body: upload })],
      ['GET', /DatasetUpload\/ByGuid/, () => ({ status: 200, body: upload })],
      ['GET', /ExhaustiveInstanceCsv\/4/, () => ({ status: 200, body: dataset })],
    ])
    harness = await mountWith(DatasetUpload, { modelValue: '' })

    await press('dataset-new')
    expect(unsaved()).toBe(false)
    await press('file')
    await harness.settle()
    expect(unsaved()).toBe(true)

    await press('dataset-cancel')
    const confirm = useConfirmStore(harness.pinia)
    confirm.answer(false)
    await harness.settle()
    expect(stub.calls.some((call) => call.method === 'DELETE')).toBe(false)

    await press('dataset-cancel')
    confirm.answer(true)
    await harness.settle()
    expect(stub.calls.some((call) => call.method === 'DELETE')).toBe(true)
    expect(unsaved()).toBe(false)
  })

  it('counts a half typed API key and asks before Cancel drops it', async () => {
    stub = stubApi([])
    harness = await mountWith(ApiKeyPanel, { userRegistryId: 1 }, ['dirty'])

    await press('api-key-generate')
    expect(unsaved()).toBe(false)
    await type('api-key-name', 'ci')
    expect(unsaved()).toBe(true)
    expect(harness.mounted.emitted.dirty).toEqual([[true]])

    await press('api-key-cancel')
    useConfirmStore(harness.pinia).answer(false)
    await harness.settle()
    expect(harness.byTestId('api-key-form')).not.toBeNull()
  })

  it('counts a typed decision note', async () => {
    harness = await mountWith(ApprovalDecisionCard, { prefix: 'p', suffix: '1' })

    expect(unsaved()).toBe(false)
    await type('p-note-1', 'because')
    expect(unsaved()).toBe(true)
  })

  it('counts a typed snapshot name until the snapshot is taken', async () => {
    stub = stubApi([])
    harness = await mountWith(PreservationTake, {})

    await type('take-name', 'before change')
    expect(unsaved()).toBe(true)

    await press('take-run')
    expect(unsaved()).toBe(false)
  })
})
