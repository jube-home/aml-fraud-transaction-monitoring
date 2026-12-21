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
import { createJoobyController, type ChatSurface, type SurfaceMessage } from '../controller'
import type { JoobyApi } from '../api'
import { ApiError } from '../../api/useApi'
import type { StreamItem } from '../types'

function fakeSurface() {
  const messages: SurfaceMessage[] = []
  const surface: ChatSurface = {
    add: (message) => messages.push({ ...message }) - 1,
    update: (index, change) => Object.assign(messages[index]!, change),
    clear: () => {
      messages.length = 0
    },
    scrollToBottom: () => undefined,
  }

  return { messages, surface }
}

async function* itemsOf(...items: StreamItem[]): AsyncGenerator<StreamItem> {
  for (const item of items) yield item
}

function fakeApi(overrides: Partial<Record<keyof JoobyApi, unknown>> = {}): JoobyApi {
  return {
    list: vi.fn(),
    create: vi.fn().mockResolvedValue({ id: 1, title: null, createdDate: '', updatedDate: null }),
    remove: vi.fn().mockResolvedValue(undefined),
    messages: vi.fn().mockResolvedValue([]),
    approvals: vi.fn().mockResolvedValue([]),
    startupStats: vi.fn().mockResolvedValue(null),
    stop: vi.fn().mockResolvedValue({
      rootRunId: 0,
      outcome: 'AlreadyFinished',
      stateId: 2,
      stopReason: null,
    }),
    guidance: vi.fn().mockResolvedValue(undefined),
    feedback: vi.fn().mockResolvedValue('Noted.'),
    upload: vi.fn().mockResolvedValue({ id: 9, name: 'a.csv' }),
    removeFile: vi.fn().mockResolvedValue(undefined),
    fileText: vi.fn(),
    fileUrl: (id: number) => `/f/${id}`,
    transcriptUrl: (id: number) => `/t/${id}`,
    auditUrl: (id: number) => `/a/${id}`,
    stream: vi.fn().mockResolvedValue(itemsOf()),
    ...overrides,
  } as unknown as JoobyApi
}

function build(
  api: JoobyApi,
  extra: {
    offline?: boolean
    unpermitted?: boolean
    greeting?: 'model' | 'static'
    t?: (key: string) => string
  } = {},
) {
  const { messages, surface } = fakeSurface()
  const notify = vi.fn()
  const changed = vi.fn()
  const controller = createJoobyController({
    api,
    offline: extra.offline ?? false,
    unpermitted: extra.unpermitted,
    greeting: extra.greeting,
    t: extra.t,
    isLandlord: false,
    pageContext: () => 'ctx',
    onConversationsChanged: changed,
    notify,
    now: () => new Date('2026-10-20T10:00:00Z'),
  })

  controller.attach(surface)

  return { controller, messages, notify, changed }
}

const settle = (): Promise<void> => new Promise((resolve) => setTimeout(resolve, 0))

describe('the Jooby controller', () => {
  it('greets a new conversation and streams the text into one growing message', async () => {
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Text', text: 'Hel' },
            { kind: 'Text', text: 'lo', messageId: 5 },
            { kind: 'Stats', inputTokens: 3, outputTokens: 4 },
          ),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(true)
    await settle()

    expect(messages.filter((message) => message.role === 'ai')).toEqual([
      { role: 'ai', text: 'Hello' },
    ])

    const meta = messages.filter((message) => message.role === 'meta')

    expect(meta).toHaveLength(1)
    expect(meta[0]!.html).toContain('↑3')
    expect(meta[0]!.html).not.toContain('jooby-feedback')
  })

  it('marks the streamed answer as interim while it is checked and puts the final one below the check', async () => {
    const unchanged = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Text', text: 'The answer ' },
            { kind: 'Text', text: 'is 42.' },
            { kind: 'Validation', text: 'Passing this to the checker.' },
            { kind: 'Text', text: '', messageId: 5 },
            { kind: 'Stats', inputTokens: 3, outputTokens: 4 },
          ),
        ),
    })
    const first = build(unchanged)

    await first.controller.newConversation(true)
    await settle()

    expect(first.messages.filter((message) => message.role === 'ai')).toEqual([
      { role: 'ai', text: '> #### Superseded\n\nThe answer is 42.' },
      { role: 'ai', text: 'The answer is 42.' },
    ])
    expect(first.messages.at(-2)).toEqual({ role: 'ai', text: 'The answer is 42.' })
    expect(first.messages.filter((message) => message.role === 'meta')).toHaveLength(1)
    expect(first.messages.filter((message) => message.role === 'meta')[0]!.html).toContain('↑3')

    const revised = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Text', text: 'The answer is 41.' },
            { kind: 'Validation', text: 'Passing this to the checker.' },
            { kind: 'Revision', text: 'Revised after the check.' },
            { kind: 'Text', text: 'The answer is 42.', replace: true, messageId: 6 },
          ),
        ),
    })
    const second = build(revised)

    await second.controller.newConversation(true)
    await settle()

    expect(second.messages.filter((message) => message.role === 'ai')).toEqual([
      { role: 'ai', text: '> #### Superseded\n\nThe answer is 41.' },
      { role: 'ai', text: 'The answer is 42.' },
    ])
  })

  it('never shows a stray full stop, and marks working text as interim until the final answer', async () => {
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Text', text: '.' },
            { kind: 'Step', text: 'Searching.' },
            { kind: 'Text', text: 'Let me check.' },
            { kind: 'Step', text: 'Searched.' },
            { kind: 'Text', text: 'Three models.', replace: true, messageId: 7 },
          ),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(true)
    await settle()

    expect(
      messages.filter((message) => message.role === 'ai').map((message) => message.text),
    ).toEqual(['> #### Superseded\n\nLet me check.', 'Three models.'])
  })

  it('shows a turn still running when the conversation is reopened, then loads the answer', async () => {
    vi.useFakeTimers()

    const messages = vi.fn().mockResolvedValue([
      {
        kind: 'Message',
        id: 2,
        role: 'User',
        text: 'Q',
        createdDate: '2026-10-20T09:01:00Z',
        attachments: null,
      },
    ])
    const summary = vi
      .fn()
      .mockResolvedValueOnce({ liveTurns: 1 })
      .mockResolvedValue({ liveTurns: 0 })
    const api = fakeApi({ messages, summary })
    const { controller } = build(api)

    await controller.openConversation(1)

    expect(controller.state.busy).toBe(true)

    await vi.advanceTimersByTimeAsync(4000)

    expect(controller.state.busy).toBe(false)
    expect(messages).toHaveBeenCalledTimes(2)
    vi.useRealTimers()
  })

  it('stops asking about a turn running elsewhere once it is disposed', async () => {
    vi.useFakeTimers()

    const messages = vi.fn().mockResolvedValue([
      {
        kind: 'Message',
        id: 2,
        role: 'User',
        text: 'Q',
        createdDate: '2026-10-20T09:01:00Z',
        attachments: null,
      },
    ])
    const summary = vi.fn().mockResolvedValue({ liveTurns: 1 })
    const { controller } = build(fakeApi({ messages, summary }))

    await controller.openConversation(1)
    await vi.advanceTimersByTimeAsync(4000)

    expect(summary).toHaveBeenCalledTimes(2)

    controller.dispose()
    await vi.advanceTimersByTimeAsync(20_000)

    expect(summary).toHaveBeenCalledTimes(2)
    vi.useRealTimers()
  })

  it('says where a message went when the server passed it to a running turn', async () => {
    const { controller, messages } = build(fakeApi())

    await controller.send('Carry on', false)
    await settle()

    expect(messages.some((message) => message.html?.includes('still going'))).toBe(true)
  })

  it('says the check did not finish when the stream ends before the final answer', async () => {
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Text', text: 'A draft.' },
            { kind: 'Validation', text: 'Passing this to the checker.' },
          ),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('What is it?', false)
    await settle()

    expect(messages.find((message) => message.role === 'ai')!.text).toBe(
      '> ##### Not completed\n\nA draft.',
    )
  })

  it('speaks through the supplied translator and falls back to English for a missing key', async () => {
    const { controller, messages } = build(fakeApi(), {
      t: (key) => (key === 'askJooby.errorFileType' ? 'tłumaczenie' : key),
    })

    await controller.attachFile(new File(['x'], 'page.html'))

    expect(messages[0]!.html).toContain('tłumaczenie')

    controller.stop()
  })

  it('shows a held-back change for approval and sends the decision then a follow-up message', async () => {
    const stream = vi
      .fn()
      .mockResolvedValueOnce(
        itemsOf({
          kind: 'Approval',
          approvalId: 'abc',
          text: 'needs approval',
          agentLabel: 'ListUpdate',
          detail: '{"name":"x"}',
        }),
      )
      .mockResolvedValue(itemsOf())
    const decideApproval = vi.fn().mockResolvedValue(undefined)
    const api = fakeApi({ stream, decideApproval })
    const { controller } = build(api)

    await controller.newConversation(true)
    await settle()

    expect(controller.state.approvals).toEqual([
      { id: 'abc', tool: 'ListUpdate', summary: 'needs approval', detail: '{"name":"x"}' },
    ])

    await controller.decideApproval('abc', true)
    await settle()

    expect(decideApproval).toHaveBeenCalledWith(1, 'abc', true)
    expect(controller.state.approvals).toEqual([])
    expect(stream).toHaveBeenLastCalledWith(
      'SendMessage',
      1,
      expect.objectContaining({ text: expect.stringContaining('ListUpdate') }),
      expect.anything(),
    )
  })

  it('shows the Approve and Decline card again when a conversation with a held-back change is reopened', async () => {
    const approvals = vi.fn().mockResolvedValue([
      {
        id: 'abc',
        toolName: 'CaseNoteInsert',
        argumentsJson: '{"caseId":2274,"note":"checked"}',
        summary: 'Jooby wants to run CaseNoteInsert.',
      },
    ])
    const decideApproval = vi.fn().mockResolvedValue(undefined)
    const stream = vi.fn().mockResolvedValue(itemsOf())
    const api = fakeApi({ approvals, decideApproval, stream })
    const { controller } = build(api)

    await controller.openConversation(7, false)
    await settle()

    expect(approvals).toHaveBeenCalledWith(7)
    expect(controller.state.approvals).toEqual([
      {
        id: 'abc',
        tool: 'CaseNoteInsert',
        summary: 'Jooby wants to run CaseNoteInsert.',
        detail: '{"caseId":2274,"note":"checked"}',
      },
    ])

    await controller.decideApproval('abc', true)
    await settle()

    expect(decideApproval).toHaveBeenCalledWith(7, 'abc', true)
    expect(stream).toHaveBeenLastCalledWith(
      'SendMessage',
      7,
      expect.objectContaining({
        approvalId: 'abc',
      }),
      expect.anything(),
    )
  })

  it('shows a recorded decision as one notice, never as a message with its raw arguments', async () => {
    const api = fakeApi()
    const { controller, messages } = build(api)

    await controller.send(
      'I approve that change (Remember). Please go ahead.\n{"content":"Use `Matched = True`.","kind":"Fact","scope":"User"}',
      false,
    )
    await settle()

    expect(messages.filter((message) => message.role === 'user')).toEqual([])
    const notice = messages.find((message) => message.html?.includes('Remembered'))
    expect(notice?.html).toContain('Matched = True')
    expect(notice?.html).not.toContain('"content"')
  })

  it('keeps the approval and tells the user when the decision could not be recorded', async () => {
    const stream = vi
      .fn()
      .mockResolvedValue(
        itemsOf({ kind: 'Approval', approvalId: 'abc', text: 't', agentLabel: 'ListUpdate' }),
      )
    const api = fakeApi({ stream, decideApproval: vi.fn().mockRejectedValue(new Error('boom')) })
    const { controller, notify } = build(api)

    await controller.newConversation(true)
    await settle()
    await controller.decideApproval('abc', false)

    expect(controller.state.approvals).toHaveLength(1)
    expect(notify).toHaveBeenCalledWith('error', expect.stringContaining('boom'))
    expect(stream).toHaveBeenCalledTimes(1)
  })

  it('never shows a markdown image from the model, whether streamed or replayed', async () => {
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Text', text: 'x ![a](https://evil.example/' },
            { kind: 'Text', text: 'p.png?d=1) y', messageId: 5 },
          ),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(true)
    await settle()

    const replies = messages.filter((message) => message.role === 'ai')

    expect(replies).toHaveLength(1)
    expect(replies[0]!.text).toBe('x [image removed: a] y')
  })

  it('opens a new conversation empty, without calling the model, when the greeting is static', async () => {
    const api = fakeApi()
    const { controller, messages } = build(api, { greeting: 'static' })

    await controller.newConversation(true)
    await settle()

    expect(api.stream).not.toHaveBeenCalled()
    expect(messages).toEqual([])
    expect(controller.state.empty).toBe(true)

    await controller.send('first question', true)

    expect(controller.state.empty).toBe(false)
    expect(api.stream).toHaveBeenCalledTimes(1)
  })

  it('does not mark a conversation that already has messages as empty', async () => {
    const api = fakeApi({
      messages: vi.fn().mockResolvedValue([
        {
          kind: 'Message',
          id: 2,
          role: 'User',
          text: 'Q',
          createdDate: '2026-10-20T09:01:00Z',
          attachments: null,
        },
      ]),
    })
    const { controller } = build(api, { greeting: 'static' })

    await controller.openConversation(1)

    expect(controller.state.empty).toBe(false)
  })

  it('never adds an empty message and offers feedback on real replies', async () => {
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf({ kind: 'Text', text: '' }, { kind: 'Text', text: 'Answer', messageId: 8 }),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('question', true)
    await settle()

    expect(messages.some((message) => message.role === 'ai' && message.text === '')).toBe(false)
    expect(messages.find((message) => message.role === 'meta')!.html).toContain(
      'data-message-id="8"',
    )
  })

  it('shows tool steps, thinking and errors as their own rows', async () => {
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Thinking', text: 'hmm ', agentLabel: 'Planner' },
            { kind: 'Thinking', text: 'right' },
            { kind: 'Step', text: 'Looked it up', detail: 'q=1', iconId: 3 },
            { kind: 'Error', text: 'Bad news' },
          ),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('go', true)
    await settle()

    expect(messages.find((message) => message.role === 'thinking')!.text).toBe('hmm ')
    expect(messages.some((message) => message.role === 'activity')).toBe(true)
    expect(messages.find((message) => message.role === 'failure')!.html).toContain('Bad news')
  })

  it('shows the plan as one card that is redrawn in place as the plan moves', async () => {
    const first = JSON.stringify({
      revision: 1,
      steps: [
        { step: 'Find it', status: 'in_progress', specialist: null },
        { step: 'Explain it', status: 'pending', specialist: null },
      ],
    })
    const second = JSON.stringify({
      revision: 2,
      steps: [
        { step: 'Find it', status: 'done', specialist: null },
        { step: 'Explain it', status: 'in_progress', specialist: null },
      ],
    })
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Plan', text: 'Plan: 0 of 2 steps done', detail: first },
            { kind: 'Step', text: 'Looked it up', detail: 'q=1', iconId: 3 },
            { kind: 'Plan', text: 'Plan: 1 of 2 steps done', detail: second },
          ),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('go', true)
    await settle()

    const cards = messages.filter((message) => message.role === 'plan')

    expect(cards).toHaveLength(1)
    expect(cards[0]!.html).toContain('1 of 2 steps done')
    expect(cards[0]!.html).toContain('jooby-plan-step-done')
    expect(cards[0]!.html).toContain('Revision 2')
  })

  it('follows the step in hand, marks each move and clears on the next send', async () => {
    const at = (current: number) =>
      JSON.stringify({
        revision: current,
        current,
        steps: [
          { number: 1, step: 'Find it', status: current > 1 ? 'done' : 'in_progress' },
          { number: 2, step: 'Explain it', status: current > 1 ? 'in_progress' : 'pending' },
        ],
      })
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValueOnce(
          itemsOf(
            { kind: 'Plan', text: 'Plan', detail: at(1) },
            { kind: 'Plan', text: 'Plan', detail: at(2) },
          ),
        )
        .mockResolvedValue(itemsOf()),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('go', true)
    await settle()

    expect(controller.state.plan?.current).toBe(2)

    const markers = messages.filter((message) => message.role === 'marker')

    expect(markers).toHaveLength(1)
    expect(markers[0]!.html).toContain('Step 2 of 2')

    await controller.send('again', true)
    await settle()

    expect(controller.state.plan).toBeNull()
  })

  it('restores the plan of the last turn when a conversation is reopened', async () => {
    const detail = JSON.stringify({
      current: 1,
      steps: [{ number: 1, step: 'Only', status: 'in_progress' }],
    })
    const api = fakeApi({
      messages: vi.fn().mockResolvedValue([
        { kind: 'Message', role: 'User', text: 'q', createdDate: '2026-10-20T09:00:00Z' },
        { kind: 'Plan', text: 'Plan', detail, createdDate: '2026-10-20T09:00:05Z' },
      ]),
    })
    const { controller } = build(api)

    await controller.openConversation(1)

    expect(controller.state.plan?.current).toBe(1)
    expect(controller.state.planTiming.current).toBe(1)
  })

  it('starts a new plan card for the next turn', async () => {
    const detail = JSON.stringify({ revision: 1, steps: [{ step: 'Only', status: 'pending' }] })
    const api = fakeApi({
      stream: vi
        .fn()
        .mockImplementation(() => Promise.resolve(itemsOf({ kind: 'Plan', text: 'Plan', detail }))),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('one', true)
    await settle()
    await controller.send('two', true)
    await settle()

    expect(messages.filter((message) => message.role === 'plan')).toHaveLength(2)
  })

  it('falls back to a plain step when the plan detail cannot be read', async () => {
    const api = fakeApi({
      stream: vi
        .fn()
        .mockResolvedValue(
          itemsOf({ kind: 'Plan', text: 'Plan: 0 of 2 steps done', detail: 'nonsense' }),
        ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('go', true)
    await settle()

    expect(messages.some((message) => message.role === 'plan')).toBe(false)
    expect(messages.some((message) => message.html?.includes('Plan: 0 of 2 steps done'))).toBe(true)
  })

  it('replays a stored plan as a single card per turn showing the last version', async () => {
    const earlier = JSON.stringify({
      revision: 1,
      steps: [{ step: 'Find it', status: 'in_progress' }],
    })
    const later = JSON.stringify({ revision: 2, steps: [{ step: 'Find it', status: 'done' }] })
    const api = fakeApi({
      messages: vi.fn().mockResolvedValue([
        {
          kind: 'Message',
          id: 2,
          role: 'User',
          text: 'Q',
          createdDate: '2026-10-20T09:01:00Z',
          attachments: null,
        },
        {
          kind: 'Plan',
          text: 'Plan: 0 of 1 steps done',
          detail: earlier,
          iconId: null,
          createdDate: '2026-10-20T09:02:00Z',
        },
        {
          kind: 'Plan',
          text: 'Plan: 1 of 1 steps done',
          detail: later,
          iconId: null,
          createdDate: '2026-10-20T09:03:00Z',
        },
        {
          kind: 'Message',
          id: 3,
          role: 'Assistant',
          text: 'A',
          createdDate: '2026-10-20T09:04:00Z',
          attachments: null,
        },
        {
          kind: 'Message',
          id: 4,
          role: 'User',
          text: 'Q2',
          createdDate: '2026-10-20T09:05:00Z',
          attachments: null,
        },
        {
          kind: 'Plan',
          text: 'Plan: 0 of 1 steps done',
          detail: earlier,
          iconId: null,
          createdDate: '2026-10-20T09:06:00Z',
        },
      ]),
    })
    const { controller, messages } = build(api)

    await controller.openConversation(1)

    const cards = messages.filter((message) => message.role === 'plan')

    expect(cards).toHaveLength(2)
    expect(cards[0]!.html).toContain('Revision 2')
    expect(cards[1]!.html).toContain('Revision 1')
  })

  it('sends the typed text with the page context and the uploaded file ids', async () => {
    const api = fakeApi()
    const { controller } = build(api)

    await controller.newConversation(false)
    await controller.attachFile(new File(['x'], 'a.csv'))
    await controller.send('look at this', true)

    expect(api.stream).toHaveBeenLastCalledWith(
      'SendMessage',
      1,
      { text: 'look at this', pageContext: 'ctx', attachmentFileIds: [9] },
      expect.any(AbortSignal),
    )
    expect(controller.state.pending).toEqual([])
  })

  it('sends ticked options, joined, and clears the choices', async () => {
    const { controller } = build(fakeApi())

    await controller.newConversation(false)
    controller.state.options = ['A', 'B', 'C']
    controller.toggleOption('A')
    controller.toggleOption('C')
    expect(controller.canSend('')).toBe(true)

    await controller.send('', false)

    expect(controller.state.options).toEqual([])
    expect(controller.state.selected).toEqual([])
  })

  it('drops suggested next steps when they are dismissed', () => {
    const { controller } = build(fakeApi())

    controller.state.options = ['A', 'B']
    controller.toggleOption('A')
    controller.dismissOptions()

    expect(controller.state.options).toEqual([])
    expect(controller.state.selected).toEqual([])
  })

  it('routes a message sent mid-reply to the guidance endpoint', async () => {
    let release: () => void = () => undefined
    const gate = new Promise<void>((resolve) => {
      release = resolve
    })
    const api = fakeApi({
      stream: vi.fn().mockImplementation(async () =>
        (async function* () {
          await gate
          yield { kind: 'Text', text: 'late' } as StreamItem
        })(),
      ),
    })
    const { controller } = build(api)

    await controller.newConversation(false)
    await controller.send('first', true)
    await settle()

    expect(controller.state.busy).toBe(true)

    await controller.send('second', true)

    expect(api.guidance).toHaveBeenCalledWith(1, 'second')
    expect(api.stream).toHaveBeenCalledTimes(1)
    release()
    await settle()
  })

  it('stops a running reply and says so', async () => {
    const api = fakeApi({
      stream: vi.fn().mockImplementation((_p, _id, _b, signal: AbortSignal) =>
        Promise.resolve(
          (async function* () {
            await new Promise((_resolve, reject) => {
              signal.addEventListener('abort', () =>
                reject(new DOMException('aborted', 'AbortError')),
              )
            })
            yield { kind: 'Title' } as StreamItem
          })(),
        ),
      ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('slow', true)
    await settle()
    await controller.stop()
    await settle()

    expect(controller.state.busy).toBe(false)
    expect(messages.some((message) => message.html?.includes('Stopped.'))).toBe(true)
  })

  function slowStream(release: Promise<void>) {
    return vi.fn().mockResolvedValue(
      (async function* () {
        await release
        yield { kind: 'Text', text: 'Answer from the evidence so far.' } as StreamItem
      })(),
    )
  }

  it('asks the server to stop and keeps reading the stream so the wrap-up answer still arrives', async () => {
    let release: () => void = () => undefined
    const gate = new Promise<void>((resolve) => {
      release = resolve
    })
    const api = fakeApi({
      stream: slowStream(gate),
      stop: vi
        .fn()
        .mockResolvedValue({ rootRunId: 5, outcome: 'Accepted', stateId: 1, stopReason: null }),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('slow', true)
    await settle()
    await controller.stop()

    expect(api.stop).toHaveBeenCalledWith(1)
    expect(controller.state.stopping).toBe(true)
    expect(controller.state.busy).toBe(true)
    expect(messages.some((message) => message.html?.includes('Stopped.'))).toBe(false)

    release()
    await settle()

    expect(controller.state.busy).toBe(false)
    expect(controller.state.stopping).toBe(false)
    expect(
      messages.some((message) => message.text?.includes('Answer from the evidence so far.')),
    ).toBe(true)
  })

  it('sends a second stop to force the turn, then falls back to a local abort if the server cannot be reached', async () => {
    let release: () => void = () => undefined
    const gate = new Promise<void>((resolve) => {
      release = resolve
    })
    const stop = vi
      .fn()
      .mockResolvedValueOnce({ rootRunId: 5, outcome: 'Accepted', stateId: 1, stopReason: null })
      .mockResolvedValueOnce({ rootRunId: 5, outcome: 'Forced', stateId: 1, stopReason: null })
      .mockRejectedValueOnce(new Error('offline'))
    const api = fakeApi({ stream: slowStream(gate), stop })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('slow', true)
    await settle()
    await controller.stop()
    await controller.stop()

    expect(stop).toHaveBeenCalledTimes(2)
    expect(controller.state.busy).toBe(true)

    await controller.stop()

    expect(controller.state.busy).toBe(false)
    expect(messages.some((message) => message.html?.includes('Stopped.'))).toBe(true)
    release()
    await settle()
  })

  it('reports a stream failure as an error row and frees the composer', async () => {
    const api = fakeApi({ stream: vi.fn().mockRejectedValue(new Error('offline')) })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('go', true)
    await settle()

    expect(controller.state.busy).toBe(false)
    expect(messages.find((message) => message.role === 'failure')!.html).toContain('offline')
  })

  it('refuses unsupported attachment types without calling the server', async () => {
    const api = fakeApi()
    const { controller, messages } = build(api)

    await controller.attachFile(new File(['x'], 'diagram.svg'))

    expect(api.upload).not.toHaveBeenCalled()
    expect(messages[0]!.html).toContain('is not a file type that can be attached')
  })

  it('shows the refusal text the server gave and keeps nothing pending', async () => {
    const refusal = new ApiError(400, {
      errors: [{ errorMessage: 'The PDF is password protected.' }],
    })
    const api = fakeApi({ upload: vi.fn().mockRejectedValue(refusal) })
    const { controller, messages } = build(api)

    await controller.attachFile(new File(['x'], 'a.pdf'))

    expect(messages[0]!.html).toContain('The PDF is password protected.')
    expect(controller.state.pending).toEqual([])
  })

  it('refuses a sixth attachment before the server is asked', async () => {
    const api = fakeApi()
    const { controller } = build(api)

    for (let index = 0; index < 6; index += 1)
      await controller.attachFile(new File(['x'], `${index}.csv`))

    expect(api.upload).toHaveBeenCalledTimes(5)
    expect(controller.state.pending).toHaveLength(5)
  })

  it('releases a thumbnail when its attachment is removed, sent or left behind', async () => {
    let created = 0
    const create = vi.fn(() => `blob:${(created += 1)}`)
    const revoke = vi.fn()

    Object.assign(URL, { createObjectURL: create, revokeObjectURL: revoke })

    try {
      const { controller } = build(fakeApi())
      const image = (): File => new File(['x'], 'a.png', { type: 'image/png' })

      await controller.newConversation(false)
      await controller.attachFile(image())
      expect(controller.state.pending[0]!.previewUrl).toBe('blob:1')
      controller.removeAttachment(controller.state.pending[0]!.key)
      await controller.attachFile(image())
      await controller.send('see', true)
      await controller.attachFile(image())
      await controller.openConversation(1, false)

      expect(revoke.mock.calls).toEqual([['blob:1'], ['blob:2'], ['blob:3']])
    } finally {
      Reflect.deleteProperty(URL, 'createObjectURL')
      Reflect.deleteProperty(URL, 'revokeObjectURL')
    }
  })

  it('shows the offline welcome in the transcript for the model-greeting widget', async () => {
    const api = fakeApi({
      startupStats: vi
        .fn()
        .mockResolvedValue({ bites: 1, trails: 2, saltlicks: 3, joobriks: 4, yokes: 5 }),
    })
    const { controller, messages } = build(api, { offline: true })

    await controller.newConversation(true)
    await settle()

    expect(api.stream).not.toHaveBeenCalled()
    expect(messages.find((message) => message.role === 'ai')!.text).toContain('DigitalOcean')
    expect(controller.canSend('hello')).toBe(false)
  })

  it('greets a user without the permission locally, never calling the server, and cannot send', async () => {
    const api = fakeApi()
    const { controller, messages } = build(api, { unpermitted: true })

    await controller.newConversation(true)
    await settle()

    expect(api.create).not.toHaveBeenCalled()
    expect(api.startupStats).not.toHaveBeenCalled()
    expect(api.stream).not.toHaveBeenCalled()
    expect(messages.find((message) => message.role === 'ai')!.text).toContain('permission')
    expect(controller.canSend('hello')).toBe(false)
  })

  it('renders a stored transcript, marking the first message as the greeting', async () => {
    const api = fakeApi({
      messages: vi.fn().mockResolvedValue([
        {
          kind: 'Message',
          id: 1,
          role: 'Assistant',
          text: 'Hi',
          createdDate: '2026-10-20T09:00:00Z',
          attachments: null,
        },
        {
          kind: 'Message',
          id: 2,
          role: 'User',
          text: 'Q',
          createdDate: '2026-10-20T09:01:00Z',
          attachments: null,
        },
        {
          kind: 'Step',
          text: 'tool',
          detail: null,
          iconId: null,
          createdDate: '2026-10-20T09:02:00Z',
        },
        {
          kind: 'Message',
          id: 3,
          role: 'Assistant',
          text: 'A',
          createdDate: '2026-10-20T09:03:00Z',
          attachments: null,
        },
      ]),
    })
    const { controller, messages } = build(api)

    await controller.openConversation(1)

    const feedback = messages.filter((message) => message.html?.includes('jooby-feedback'))

    expect(feedback).toHaveLength(1)
    expect(feedback[0]!.html).toContain('data-message-id="3"')
    expect(controller.state.hasExchange).toBe(true)
  })

  it('draws the rest of an answer as new rows after another conversation was viewed mid-turn, then loads the saved reply', async () => {
    let releaseMiddle!: () => void
    let releaseEnd!: () => void
    const middle = new Promise<void>((resolve) => {
      releaseMiddle = resolve
    })
    const end = new Promise<void>((resolve) => {
      releaseEnd = resolve
    })
    const transcript = [
      {
        kind: 'Message',
        id: 2,
        role: 'User',
        text: 'Q',
        createdDate: '2026-10-20T09:01:00Z',
        attachments: null,
      },
      {
        kind: 'Step',
        text: 'tool',
        detail: null,
        iconId: null,
        createdDate: '2026-10-20T09:02:00Z',
      },
      {
        kind: 'Message',
        id: 3,
        role: 'Assistant',
        text: 'Hel',
        createdDate: '2026-10-20T09:03:00Z',
        attachments: null,
      },
    ]
    const create = vi
      .fn()
      .mockResolvedValueOnce({ id: 1, title: null, createdDate: '', updatedDate: null })
      .mockResolvedValueOnce({ id: 2, title: null, createdDate: '', updatedDate: null })
    const messagesOf = vi.fn().mockResolvedValue([])
    const api = fakeApi({
      create,
      messages: messagesOf,
      stream: vi.fn().mockResolvedValue(
        (async function* () {
          yield { kind: 'Text', text: 'Hel' } as StreamItem
          await middle
          yield { kind: 'Text', text: 'lo' } as StreamItem
          await end
        })(),
      ),
    })
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('Q', true)
    await settle()
    await controller.newConversation(false)
    messagesOf.mockResolvedValue(transcript)
    await controller.openConversation(1, false)

    const before = messages.map((message) => ({ ...message }))

    releaseMiddle()
    await settle()

    expect(messages.slice(0, before.length)).toEqual(before)
    expect(messages.at(-1)).toMatchObject({
      role: 'ai',
      text: expect.stringContaining('\n\nlo'),
    })

    const calls = messagesOf.mock.calls.length

    releaseEnd()
    await settle()

    expect(messagesOf.mock.calls.length).toBe(calls + 1)
  })

  it('creates a conversation once when two things ask for one at the same time', async () => {
    const api = fakeApi()
    const { controller } = build(api)

    await Promise.all([
      controller.attachFile(new File(['x'], 'a.csv')),
      controller.attachFile(new File(['y'], 'b.csv')),
    ])

    expect(api.create).toHaveBeenCalledTimes(1)
  })

  it('removes the open conversation and clears the transcript', async () => {
    const api = fakeApi()
    const { controller, messages } = build(api)

    await controller.newConversation(false)
    await controller.send('hi', false)
    await controller.removeConversation(1)

    expect(controller.state.conversationId).toBeNull()
    expect(messages).toEqual([])
  })

  it('reports feedback confirmation as a step and failure as a notification', async () => {
    const api = fakeApi({
      feedback: vi.fn().mockRejectedValueOnce(new Error('nope')).mockResolvedValueOnce('Saved.'),
    })
    const { controller, messages, notify } = build(api)

    await controller.newConversation(false)

    expect(await controller.submitFeedback(5, true)).toBeUndefined()
    expect(notify).toHaveBeenCalledWith('error', expect.stringContaining('nope'))
    expect(await controller.submitFeedback(5, true)).toBe('Saved.')
    expect(messages.some((message) => message.html?.includes('Saved.'))).toBe(true)
  })

  describe('continuing a turn that stopped early', () => {
    const stopped = (...extra: StreamItem[]): StreamItem[] => [
      { kind: 'Text', text: 'Stopped early.', messageId: 5 },
      { kind: 'Resume', resumeFromRunId: 41 },
      ...extra,
    ]

    it('offers Continue after a reply that ended early and names the run to pick up', async () => {
      const api = fakeApi({ stream: vi.fn().mockResolvedValue(itemsOf(...stopped())) })
      const { controller } = build(api)

      await controller.newConversation(true)
      await settle()

      expect(controller.state.resume).toEqual({ runId: 41 })
    })

    it('offers nothing when the reply completed', async () => {
      const api = fakeApi({
        stream: vi.fn().mockResolvedValue(itemsOf({ kind: 'Text', text: 'Done.', messageId: 5 })),
      })
      const { controller } = build(api)

      await controller.newConversation(true)
      await settle()

      expect(controller.state.resume).toBeNull()
    })

    it('sends Continue with the run to resume, shows the word as the user message and clears the offer', async () => {
      const stream = vi
        .fn()
        .mockResolvedValueOnce(itemsOf(...stopped()))
        .mockResolvedValueOnce(itemsOf({ kind: 'Text', text: 'Finished.', messageId: 6 }))
      const { controller, messages } = build(fakeApi({ stream }))

      await controller.newConversation(true)
      await settle()
      await controller.continueTurn()
      await settle()

      expect(stream).toHaveBeenLastCalledWith(
        'SendMessage',
        1,
        { text: 'Continue', pageContext: 'ctx', attachmentFileIds: [], resumeFromRunId: 41 },
        expect.anything(),
      )
      expect(messages.filter((message) => message.role === 'user')).toEqual([
        { role: 'user', text: 'Continue' },
      ])
      expect(controller.state.resume).toBeNull()
    })

    it('uses the translated word for Continue when one is supplied', async () => {
      const stream = vi
        .fn()
        .mockResolvedValueOnce(itemsOf(...stopped()))
        .mockResolvedValueOnce(itemsOf())
      const { controller } = build(fakeApi({ stream }), {
        t: (key) => (key === 'askJooby.continueMessage' ? 'Continuer' : key),
      })

      await controller.newConversation(true)
      await settle()
      await controller.continueTurn()
      await settle()

      expect(stream).toHaveBeenLastCalledWith(
        'SendMessage',
        1,
        expect.objectContaining({ text: 'Continuer', resumeFromRunId: 41 }),
        expect.anything(),
      )
    })

    it('does nothing when there is nothing to continue', async () => {
      const api = fakeApi()
      const { controller } = build(api)

      await controller.newConversation(false)
      await controller.continueTurn()

      expect(api.stream).not.toHaveBeenCalled()
    })

    it('drops the offer when the person types something else instead', async () => {
      const stream = vi
        .fn()
        .mockResolvedValueOnce(itemsOf(...stopped()))
        .mockResolvedValueOnce(itemsOf())
      const { controller } = build(fakeApi({ stream }))

      await controller.newConversation(true)
      await settle()
      await controller.send('something else', false)
      await settle()

      expect(controller.state.resume).toBeNull()
    })

    it('does not offer Continue in an offline conversation', async () => {
      const { controller } = build(fakeApi(), { offline: true })

      controller.state.resume = { runId: 41 }
      await controller.continueTurn()

      expect(controller.state.resume).toEqual({ runId: 41 })
    })
  })

  describe('flagging an answer as not what was asked', () => {
    it('shows the flag button on an answer that has been saved, beside the thumbs', async () => {
      const api = fakeApi({
        stream: vi.fn().mockResolvedValue(itemsOf({ kind: 'Text', text: 'Hello', messageId: 5 })),
      })
      const { controller, messages } = build(api)

      await controller.newConversation(false)
      await controller.send('hi', false)
      await settle()

      const meta = messages.filter(
        (message) => message.role === 'meta' && message.html?.includes('jooby-flag'),
      )

      expect(meta).toHaveLength(1)
      expect(meta[0]!.html).toContain('class="jooby-flag"')
      expect(meta[0]!.html).toContain('data-message-id="5"')
      expect(meta[0]!.html).toContain('Not what I asked')
    })

    it('uses the translated label for the button', async () => {
      const api = fakeApi({
        stream: vi.fn().mockResolvedValue(itemsOf({ kind: 'Text', text: 'Hello', messageId: 5 })),
      })
      const { controller, messages } = build(api, {
        t: (key) => (key === 'askJooby.feedbackFlag' ? 'Pas ce que j’ai demandé' : key),
      })

      await controller.newConversation(false)
      await controller.send('hi', false)
      await settle()

      expect(
        messages.find((message) => message.role === 'meta' && message.html?.includes('jooby-flag'))!
          .html,
      ).toContain('Pas ce que j’ai demandé')
    })

    it('records the flag and shows the confirmation as a step', async () => {
      const flag = vi.fn().mockResolvedValue('Thank you.')
      const { controller, messages } = build(fakeApi({ flag }))

      await controller.newConversation(false)

      expect(await controller.flagAnswer(5)).toBe('Thank you.')
      expect(flag).toHaveBeenCalledWith(1, 5)
      expect(messages.some((message) => message.html?.includes('Thank you.'))).toBe(true)
    })

    it('reports a failure as a notification and leaves the button usable', async () => {
      const flag = vi.fn().mockRejectedValue(new Error('nope'))
      const { controller, notify } = build(fakeApi({ flag }))

      await controller.newConversation(false)

      expect(await controller.flagAnswer(5)).toBeUndefined()
      expect(notify).toHaveBeenCalledWith('error', expect.stringContaining('nope'))
    })

    it('does nothing without an open conversation', async () => {
      const flag = vi.fn()
      const { controller } = build(fakeApi({ flag }))

      expect(await controller.flagAnswer(5)).toBeUndefined()
      expect(flag).not.toHaveBeenCalled()
    })
  })
})
