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
import { createJoobyController, type ChatSurface } from '../controller'
import type { JoobyApi } from '../api'
import type { StreamItem } from '../types'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import JoobyChat from '../JoobyChat.vue'

vi.mock('deep-chat', () => ({}))

if (!customElements.get('deep-chat')) {
  customElements.define(
    'deep-chat',
    class extends HTMLElement {
      messages: unknown[] = []

      addMessage(message: unknown): void {
        this.messages.push(message)
      }

      getMessages(): unknown[] {
        return this.messages
      }

      updateMessage(): void {}

      clearMessages(): void {
        this.messages = []
      }

      scrollToBottom(): void {}
    },
  )
}

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const surface: ChatSurface = {
  add: () => 0,
  update: () => undefined,
  clear: () => undefined,
  scrollToBottom: () => undefined,
}

async function* itemsOf(...items: StreamItem[]): AsyncGenerator<StreamItem> {
  for (const item of items) yield item
}

function controllerWith(stream: ReturnType<typeof vi.fn>) {
  const api = {
    create: vi.fn().mockResolvedValue({ id: 1, title: null, createdDate: '', updatedDate: null }),
    messages: vi.fn().mockResolvedValue([]),
    startupStats: vi.fn().mockResolvedValue(null),
    stop: vi.fn(),
    guidance: vi.fn(),
    feedback: vi.fn(),
    flag: vi.fn(),
    upload: vi.fn(),
    removeFile: vi.fn(),
    fileText: vi.fn(),
    fileUrl: (id: number) => `/f/${id}`,
    transcriptUrl: (id: number) => `/t/${id}`,
    auditUrl: (id: number) => `/a/${id}`,
    stream,
  } as unknown as JoobyApi

  const controller = createJoobyController({
    api,
    offline: false,
    isLandlord: false,
    pageContext: () => '',
    onConversationsChanged: () => undefined,
    notify: () => undefined,
  })

  controller.attach(surface)

  return controller
}

async function mounted(controller: ReturnType<typeof createJoobyController>): Promise<Harness> {
  return mountWith(JoobyChat, { controller, landlord: false, offline: false, attachments: false })
}

describe('the Continue button under a reply that stopped early', () => {
  it('is not shown until a reply has ended early', async () => {
    const controller = controllerWith(vi.fn().mockResolvedValue(itemsOf()))

    harness = await mounted(controller)

    expect(harness.byTestId('resume')).toBeNull()
  })

  it('is shown with an explanation once the reply offered it, and sends the run to pick up when pressed', async () => {
    const stream = vi
      .fn()
      .mockResolvedValueOnce(
        itemsOf(
          { kind: 'Text', text: 'Stopped.', messageId: 5 },
          { kind: 'Resume', resumeFromRunId: 41 },
        ),
      )
      .mockResolvedValueOnce(itemsOf({ kind: 'Text', text: 'Done.', messageId: 6 }))
    const controller = controllerWith(stream)

    harness = await mounted(controller)

    await controller.newConversation(true)
    await harness.settle()

    const section = harness.byTestId('resume')

    expect(section).not.toBeNull()
    expect(section!.textContent).toContain('stopped before it finished')

    harness.byTestId('continue')!.click()
    await harness.settle()

    expect(stream).toHaveBeenLastCalledWith(
      'SendMessage',
      1,
      expect.objectContaining({ text: 'Continue', resumeFromRunId: 41 }),
      expect.anything(),
    )
    expect(harness.byTestId('resume')).toBeNull()
  })

  it('is hidden again as soon as the person sends something else', async () => {
    const stream = vi
      .fn()
      .mockResolvedValueOnce(
        itemsOf(
          { kind: 'Text', text: 'Stopped.', messageId: 5 },
          { kind: 'Resume', resumeFromRunId: 41 },
        ),
      )
      .mockResolvedValueOnce(itemsOf())
    const controller = controllerWith(stream)

    harness = await mounted(controller)

    await controller.newConversation(true)
    await harness.settle()
    expect(harness.byTestId('resume')).not.toBeNull()

    await controller.send('something else', false)
    await harness.settle()

    expect(harness.byTestId('resume')).toBeNull()
  })
})
