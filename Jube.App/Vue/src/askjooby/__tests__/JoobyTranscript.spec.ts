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
import { createJoobyController, type ChatSurface, type SurfaceMessage } from '../controller'
import type { JoobyApi } from '../api'
import type { TranscriptEntry } from '../types'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import JoobyTranscript from '../JoobyTranscript.vue'

const messages: SurfaceMessage[] = []
const surface: ChatSurface = {
  add: (message) => messages.push({ ...message }) - 1,
  update: (index, change) => Object.assign(messages[index]!, change),
  clear: () => {
    messages.length = 0
  },
  scrollToBottom: () => undefined,
}

vi.mock('deep-chat', () => ({}))
vi.mock('../deepChatSurface', () => ({ createDeepChatSurface: () => surface }))

if (!customElements.get('deep-chat')) {
  customElements.define(
    'deep-chat',
    class extends HTMLElement {
      set onComponentRender(render: () => void) {
        queueMicrotask(render)
      }
    },
  )
}

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  surface.clear()
})

const at = '2026-11-01T09:00:00Z'
const entries: TranscriptEntry[] = [
  { kind: 'Message', id: 1, role: 'User', text: 'Count them', createdDate: at, attachments: null },
  { kind: 'Step', text: 'Searched', detail: null, iconId: null, createdDate: at },
  {
    kind: 'Plan',
    text: 'Plan',
    detail: JSON.stringify({
      revision: 1,
      reason: null,
      steps: [{ step: 'Look', status: 'done', specialist: null }],
    }),
    iconId: null,
    createdDate: at,
  },
  { kind: 'Message', id: 2, role: 'Assistant', text: 'Two', createdDate: at, attachments: null },
]

describe('JoobyTranscript', () => {
  it('shows the same sequence the chat widget shows for the same entries', async () => {
    harness = await mountWith(JoobyTranscript, { entries })
    const record = messages.map((message) => message.role)
    harness.unmount()
    harness = undefined
    surface.clear()

    const controller = createJoobyController({
      api: {
        messages: vi.fn().mockResolvedValue(entries),
        approvals: vi.fn().mockResolvedValue([]),
        fileUrl: (id: number) => `/f/${id}`,
        fileText: vi.fn(),
      } as unknown as JoobyApi,
      offline: false,
      isLandlord: false,
      pageContext: () => '',
      onConversationsChanged: () => undefined,
      notify: () => undefined,
    })
    controller.attach(surface)
    await controller.openConversation(1, false)

    expect(record).toEqual(messages.map((message) => message.role))
    expect(record).toEqual(['user', 'meta', 'activity', 'plan', 'ai', 'meta'])
  })

  it('offers no feedback or flag on an answer', async () => {
    harness = await mountWith(JoobyTranscript, { entries })
    const html = messages.map((message) => message.html ?? '').join('')

    expect(html).toContain('jooby-meta')
    expect(html).not.toContain('jooby-feedback')
    expect(html).not.toContain('jooby-flag')
  })

  it('clears and writes again when the entries change', async () => {
    harness = await mountWith(JoobyTranscript, { entries })

    harness.mounted.setProps({ entries: entries.filter((entry) => entry.kind === 'Message') })
    await harness.settle()

    expect(messages.map((message) => message.role)).toEqual(['user', 'meta', 'ai', 'meta'])
  })
})
