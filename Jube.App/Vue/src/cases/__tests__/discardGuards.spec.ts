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
import { useConfirmStore } from '../../stores/confirm'
import GraphExplorationSaveDialog from '../../graph/GraphExplorationSaveDialog.vue'
import GraphHubPolicyDialog from '../../graph/GraphHubPolicyDialog.vue'
import GraphPatternDecideDialog from '../../graph/GraphPatternDecideDialog.vue'
import { hubOverrides, patternStates } from '../../graph/state'
import type { GraphNode, GraphPattern } from '../../graph/types'
import BulkCloseDialog from '../BulkCloseDialog.vue'
import BulkReassignDialog from '../BulkReassignDialog.vue'
import CaseSearchEditor from '../CaseSearchEditor.vue'
import CaseSupervisionDialog from '../CaseSupervisionDialog.vue'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../checklist/__tests__/support'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  api = stubApi([])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

function type(id: string, value: string): void {
  const field = harness!.byTestId(id) as HTMLInputElement

  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
}

interface Case {
  name: string
  component: object
  props: Record<string, unknown>
  field: string
  value: string
  dismiss: string
  event: string
}

const cases: Case[] = [
  {
    name: 'bulk close',
    component: BulkCloseDialog,
    props: { open: true, count: 2, busy: false },
    field: 'cases-bulk-close-note',
    value: 'same customer',
    dismiss: 'cases-bulk-close-cancel',
    event: 'cancel',
  },
  {
    name: 'bulk reassign',
    component: BulkReassignDialog,
    props: { open: true, count: 2, busy: false },
    field: 'cases-bulk-reassign-analyst',
    value: 'sam',
    dismiss: 'cases-bulk-reassign-cancel',
    event: 'cancel',
  },
  {
    name: 'graph exploration save',
    component: GraphExplorationSaveDialog,
    props: { open: true, seed: 'AccountId ACC-441' },
    field: 'graph-exploration-name',
    value: 'Payroll hub review',
    dismiss: 'graph-exploration-save-cancel',
    event: 'close',
  },
  {
    name: 'supervision',
    component: CaseSupervisionDialog,
    props: { action: 'break', lock: { caseId: 9, lockedUser: 'sam' }, analysts: [] },
    field: 'cases-supervision-reason',
    value: 'left for the day',
    dismiss: 'cases-supervision-cancel',
    event: 'close',
  },
  {
    name: 'saved search editor',
    component: CaseSearchEditor,
    props: { open: true, workflow: 'w1', searchGuid: null },
    field: 'cases-editor-name',
    value: 'High risk',
    dismiss: 'cases-editor-cancel',
    event: 'close',
  },
]

describe.each(cases)('$name dialog', ({ component, props, field, value, dismiss, event }) => {
  it('dismisses silently when nothing was typed', async () => {
    harness = await mountWith(component, props, [event])

    harness.byTestId(dismiss)!.click()
    await harness.settle()

    expect(useConfirmStore(harness.pinia).request).toBeUndefined()
    expect(harness.mounted.emitted[event]).toHaveLength(1)
  })

  it('asks first, keeps the draft when refused and dismisses when agreed', async () => {
    harness = await mountWith(component, props, [event])
    const confirm = useConfirmStore(harness.pinia)

    type(field, value)
    await harness.settle()
    harness.byTestId(dismiss)!.click()
    await harness.settle()

    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await harness.settle()
    expect(harness.mounted.emitted[event]).toBeUndefined()
    expect((harness.byTestId(field) as HTMLInputElement).value).toBe(value)

    harness.byTestId(dismiss)!.click()
    await harness.settle()
    confirm.answer(true)
    await harness.settle()
    expect(harness.mounted.emitted[event]).toHaveLength(1)
  })
})

const hub = {
  id: 5,
  key: 'DeviceId',
  value: 'DEV-8831A',
  degree: 412,
  hubOverrideId: hubOverrides.none,
} as GraphNode

const pattern = {
  id: 3,
  kindId: 8,
  kind: 'SmurfTypeTwo',
  anchor: { key: 'AccountId', value: 'ACC-441' },
  score: 7,
  memberCount: 7,
  stateId: patternStates.new,
  caseId: null,
} as unknown as GraphPattern

interface Choice {
  name: string
  component: object
  props: Record<string, unknown>
  option: string
  dismiss: string
}

const choices: Choice[] = [
  {
    name: 'graph hub policy',
    component: GraphHubPolicyDialog,
    props: { open: true, node: hub },
    option: 'graph-hub-override-option-always',
    dismiss: 'graph-hub-override-cancel',
  },
  {
    name: 'graph pattern decide',
    component: GraphPatternDecideDialog,
    props: { open: true, pattern, initial: patternStates.seen },
    option: 'graph-pattern-decide-option-dismissed',
    dismiss: 'graph-pattern-decide-cancel',
  },
]

describe.each(choices)('$name dialog', ({ component, props, option, dismiss }) => {
  it('dismisses silently when the choice is unchanged', async () => {
    harness = await mountWith(component, props, ['close'])

    harness.byTestId(dismiss)!.click()
    await harness.settle()

    expect(useConfirmStore(harness.pinia).request).toBeUndefined()
    expect(harness.mounted.emitted.close).toHaveLength(1)
  })

  it('asks first when the choice changed, keeps it when refused and dismisses when agreed', async () => {
    harness = await mountWith(component, props, ['close'])
    const confirm = useConfirmStore(harness.pinia)
    const radio = harness.byTestId(option) as HTMLInputElement

    radio.checked = true
    radio.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()
    harness.byTestId(dismiss)!.click()
    await harness.settle()

    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await harness.settle()
    expect(harness.mounted.emitted.close).toBeUndefined()
    expect((harness.byTestId(option) as HTMLInputElement).checked).toBe(true)

    harness.byTestId(dismiss)!.click()
    await harness.settle()
    confirm.answer(true)
    await harness.settle()
    expect(harness.mounted.emitted.close).toHaveLength(1)
  })
})
