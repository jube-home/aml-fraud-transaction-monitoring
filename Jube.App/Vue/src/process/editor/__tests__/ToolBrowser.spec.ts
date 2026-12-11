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
import { mountWith, type Harness } from '../../../cases/checklist/__tests__/support'
import type { ProcessTool } from '../../toolApi'
import ToolBrowser from '../ToolBrowser.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const tools: ProcessTool[] = [
  {
    name: 'CaseNoteInsert',
    group: 'Notes',
    title: 'Case note insert',
    description: 'Adds a note to a case.',
    kindId: 2,
    requiredPermissions: [68],
    parameters: [],
    output: '',
  },
  {
    name: 'CaseHoldList',
    group: 'Cases',
    title: 'Case hold list',
    description: 'Lists the held payments.',
    kindId: 1,
    requiredPermissions: [],
    parameters: [],
    output: '',
  },
]

async function type(value: string): Promise<void> {
  const field = harness!.byTestId('editor-tool-search') as HTMLInputElement

  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

describe('ToolBrowser', () => {
  it('lists the tools by group with read and write badges and a permission note', async () => {
    harness = await mountWith(ToolBrowser, { tools, current: null })

    expect(harness.byTestId('editor-tool-group-Notes')).not.toBeNull()
    expect(harness.byTestId('editor-tool-group-Cases')).not.toBeNull()
    expect(harness.byTestId('editor-tool-kind-CaseNoteInsert')?.textContent?.trim()).toBe(
      'Changes data',
    )
    expect(harness.byTestId('editor-tool-kind-CaseHoldList')?.textContent?.trim()).toBe('Reads')
    expect(harness.byTestId('editor-tool-CaseNoteInsert')?.textContent).toContain(
      'Needs permission 68',
    )
    expect(harness.byTestId('editor-tool-CaseHoldList')?.textContent).toContain(
      'Needs no special permission',
    )
    expect(harness.byTestId('editor-tool-count')?.textContent?.trim()).toBe('2 tools')
  })

  it('narrows the list as the designer types and says when nothing matches', async () => {
    harness = await mountWith(ToolBrowser, { tools, current: null })

    await type('held payments')

    expect(harness.byTestId('editor-tool-CaseHoldList')).not.toBeNull()
    expect(harness.byTestId('editor-tool-CaseNoteInsert')).toBeNull()

    await type('zzz')

    expect(harness.byTestId('editor-tool-none')).not.toBeNull()
  })

  it('offers the agent step as its own group with one entry, apart from the tools', async () => {
    harness = await mountWith(ToolBrowser, { tools, current: null })

    expect(harness.byTestId('editor-tool-group-Agent step')).not.toBeNull()
    expect(harness.root.querySelectorAll('[data-testid="editor-tool-agent"]').length).toBe(1)
  })

  it('says the list is loading or could not be loaded', async () => {
    harness = await mountWith(ToolBrowser, { tools: [], current: null, failed: true })

    expect(harness.byTestId('editor-tool-failed')).not.toBeNull()
  })
})

describe('ToolBrowser language model group', () => {
  it('shows the groups in the order the server sends them', async () => {
    const group = (name: string, groupName: string): ProcessTool => ({
      name,
      group: groupName,
      title: name,
      description: 'Does something.',
      kindId: 2,
      requiredPermissions: [],
      parameters: [],
      output: '',
    })

    harness = await mountWith(ToolBrowser, {
      tools: [group('NotifyEmail', 'Notifications'), group('LlmPrompt', 'Language model')],
      current: null,
    })

    const order = [...harness.byTestId('editor-tool-groups')!.querySelectorAll('details')].map(
      (details) => details.getAttribute('data-testid'),
    )

    expect(order.slice(0, 2)).toEqual([
      'editor-tool-group-Notifications',
      'editor-tool-group-Language model',
    ])
  })
})
