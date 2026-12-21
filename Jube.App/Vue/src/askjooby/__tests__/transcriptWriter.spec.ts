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

import { describe, expect, it, vi } from 'vitest'
import type { ChatSurface, SurfaceMessage } from '../controller'
import { createTranscriptWriter, type TranscriptWriterOptions } from '../transcriptWriter'
import type { TranscriptEntry } from '../types'

function setup(patch: Partial<TranscriptWriterOptions> = {}) {
  const messages: SurfaceMessage[] = []
  const surface: ChatSurface = {
    add: (message) => messages.push({ ...message }) - 1,
    update: (index, change) => Object.assign(messages[index]!, change),
    clear: () => {
      messages.length = 0
    },
    scrollToBottom: () => undefined,
  }
  const writer = createTranscriptWriter({
    surface: () => surface,
    say: (_, fallback) => fallback,
    now: () => new Date('2026-11-01T10:00:00Z'),
    fileUrl: (id) => `/f/${id}`,
    fileText: vi.fn(),
    interactive: true,
    ...patch,
  })

  return { writer, messages }
}

const entries: TranscriptEntry[] = [
  {
    kind: 'Message',
    id: 1,
    role: 'Assistant',
    text: 'Hello',
    createdDate: '2026-11-01T09:00:00Z',
    attachments: null,
  },
  {
    kind: 'Message',
    id: 2,
    role: 'User',
    text: 'Count them',
    createdDate: '2026-11-01T09:01:00Z',
    attachments: [{ id: 7, name: 'a.csv' }],
  },
  {
    kind: 'Step',
    text: 'Searched',
    detail: null,
    iconId: null,
    createdDate: '2026-11-01T09:02:00Z',
  },
  {
    kind: 'Message',
    id: 3,
    role: 'Assistant',
    text: 'Two',
    createdDate: '2026-11-01T09:03:00Z',
    attachments: null,
  },
]

const plan = (status: string) =>
  JSON.stringify({ revision: 1, reason: null, steps: [{ step: 'Look', status, specialist: null }] })

describe('transcript writer', () => {
  it('writes messages, activity and attachment chips in order and returns the times', () => {
    const onMessage = vi.fn()
    const { writer, messages } = setup({ onMessage })

    const times = writer.renderTranscript(entries)

    expect(messages.map((message) => message.role)).toEqual([
      'ai',
      'meta',
      'user',
      'files',
      'meta',
      'activity',
      'ai',
      'meta',
    ])
    expect(messages[3]!.html).toContain('href="/f/7"')
    expect(onMessage.mock.calls.map(([role]) => role)).toEqual(['Assistant', 'User', 'Assistant'])
    expect(times).toEqual({
      startedAt: '2026-11-01T09:00:00Z',
      updatedAt: '2026-11-01T09:03:00Z',
    })
  })

  it('clears what was there before writing again', () => {
    const { writer, messages } = setup()

    writer.renderTranscript(entries)
    writer.renderTranscript(entries)

    expect(messages).toHaveLength(8)
  })

  it('updates the plan in place until the plan is reset', () => {
    const { writer, messages } = setup()

    writer.showPlan('Plan', plan('pending'))
    writer.showPlan('Plan', plan('done'))

    expect(messages).toHaveLength(1)

    writer.resetPlan()
    writer.showPlan('Plan', plan('pending'))

    expect(messages).toHaveLength(2)
  })

  it('offers feedback and flag only when interactive', () => {
    const answered = (interactive: boolean) => {
      const { writer, messages } = setup({ interactive })

      writer.renderTranscript(entries)

      return messages.map((message) => message.html ?? '').join('')
    }

    expect(answered(true)).toContain('jooby-feedback')
    expect(answered(true)).toContain('jooby-flag')
    expect(answered(false)).not.toContain('jooby-feedback')
    expect(answered(false)).not.toContain('jooby-flag')
  })

  it('names an attachment without a link when no file address is given', () => {
    const { writer, messages } = setup({ fileUrl: undefined, fileText: undefined })

    writer.renderTranscript(entries)

    expect(messages[3]!.html).toContain('a.csv')
    expect(messages[3]!.html).not.toContain('href')
  })

  it('shows a validation note as its own card under the reply it belongs to', () => {
    const { writer, messages } = setup()

    writer.addMessage(
      'Assistant',
      'Answer\n\nASKJOOBY_VALIDATION_NOTEUnconfirmed <b>:\n\n- one\n- two/ASKJOOBY_VALIDATION_NOTE',
    )

    expect(messages.map((message) => message.role)).toEqual(['ai', 'note', 'meta'])
    expect(messages[0]!.text).toBe('Answer')
    expect(messages[1]!.html).toContain('class="jooby-note"')
    expect(messages[1]!.html).toContain('<li>two</li>')
    expect(messages[1]!.html).toContain('Unconfirmed &lt;b&gt;:')
    expect(messages[1]!.html).not.toContain('ASKJOOBY')
  })

  it('draws a chart in the place of the reply that carried it, not at the end', async () => {
    const { writer, messages } = setup({
      fileText: async () => '<svg viewBox="0 0 1 1"></svg>',
    })

    writer.addMessage('Assistant', 'First', { attachments: [{ id: 9, name: 'c.svg' }] })
    writer.addMessage('Assistant', 'Second')

    await vi.waitFor(() => expect(messages[1]!.html).toContain('jooby-diagram'))
    expect(messages.map((message) => message.role)).toEqual(['ai', 'files', 'meta', 'ai', 'meta'])
  })

  it('drops a chart that arrives after the transcript was cleared', async () => {
    let deliver: (svg: string) => void = () => undefined
    const { writer, messages } = setup({
      fileText: () => new Promise<string>((resolve) => (deliver = resolve)),
    })

    const drawn = writer.addAttachments([{ id: 9, name: 'c.svg' }])

    writer.clear()
    writer.addMessage('User', 'Another conversation')
    deliver('<svg viewBox="0 0 1 1"></svg>')
    await drawn

    expect(messages.map((message) => message.role)).toEqual(['user'])
    expect(messages[0]!.html).toBeUndefined()
  })
})
