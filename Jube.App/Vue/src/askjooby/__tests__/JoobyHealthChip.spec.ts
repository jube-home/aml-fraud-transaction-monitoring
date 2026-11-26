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
import type { TurnHealth } from '../turnHealth'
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

function health(patch: Partial<TurnHealth> = {}): TurnHealth {
  return {
    level: 'OnTrack',
    effort: 'Proportionate',
    advice: 'Continue',
    summary: 'On track.',
    reasons: [],
    meters: [{ key: 'ModelCalls', used: 2, limit: 150, percent: 1 }],
    peakLevel: 'OnTrack',
    peakEffort: 'Proportionate',
    ...patch,
  }
}

const wandering = health({
  level: 'Watching',
  effort: 'Heavy',
  advice: 'StopDelegating',
  reasons: [
    { code: 'OffPlanSpawns', severity: 'Watching', value: 1, limit: 0, text: '', subject: '' },
    { code: 'EffortRagSearches', severity: 'Watching', value: 8, limit: 6, text: '', subject: '' },
  ],
  meters: [{ key: 'RagSearches', used: 8, limit: 64, percent: 12 }],
  peakLevel: 'Watching',
  peakEffort: 'Heavy',
})

function itemsOf(...items: StreamItem[]): AsyncGenerator<StreamItem> {
  return (async function* () {
    for (const item of items) yield item
  })()
}

function held(...items: StreamItem[]): { stream: ReturnType<typeof vi.fn>; release: () => void } {
  let release: () => void = () => undefined
  const gate = new Promise<void>((resolve) => {
    release = resolve
  })

  const stream = vi.fn().mockResolvedValue(
    (async function* () {
      for (const item of items) yield item

      await gate
    })(),
  )

  return { stream, release }
}

function controllerWith(
  stream: ReturnType<typeof vi.fn>,
  guidance = vi.fn().mockResolvedValue(undefined),
) {
  const api = {
    create: vi.fn().mockResolvedValue({ id: 1, title: null, createdDate: '', updatedDate: null }),
    messages: vi.fn().mockResolvedValue([]),
    startupStats: vi.fn().mockResolvedValue(null),
    stop: vi.fn().mockResolvedValue(undefined),
    guidance,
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

  return { controller, api }
}

async function mounted(controller: ReturnType<typeof createJoobyController>): Promise<Harness> {
  return mountWith(JoobyChat, { controller, landlord: false, offline: false, attachments: false })
}

describe('the turn health chip in the chat', () => {
  it('is not there before any health arrives', async () => {
    const { controller } = controllerWith(vi.fn().mockResolvedValue(itemsOf()))

    harness = await mounted(controller)

    expect(harness.byTestId('turn-health')).toBeNull()
  })

  it('stays out of the way while the turn is on track and proportionate', async () => {
    const { controller } = controllerWith(
      vi
        .fn()
        .mockResolvedValue(
          itemsOf(
            { kind: 'Health', health: health() },
            { kind: 'Text', text: 'Done.', messageId: 3 },
          ),
        ),
    )

    harness = await mounted(controller)
    await controller.send('How many cases are open?', false)
    await harness.settle()

    expect(controller.state.health?.level).toBe('OnTrack')
    expect(harness.byTestId('turn-health')).toBeNull()
  })

  it('appears when the turn is watched, and its popover gives the reasons and the meters in plain words', async () => {
    const { controller } = controllerWith(
      vi
        .fn()
        .mockResolvedValue(
          itemsOf({ kind: 'Health', health: health() }, { kind: 'Health', health: wandering }),
        ),
    )

    harness = await mounted(controller)
    await controller.send('Why was the rule changed?', false)
    await harness.settle()

    const chip = harness.byTestId('turn-health-chip')

    expect(chip?.textContent).toContain('Watching')
    expect(chip?.textContent).toContain('Heavy effort')
    expect(chip?.getAttribute('aria-label')).toBe('Turn health: open details')

    const popover = harness.byTestId('turn-health-popover')?.textContent ?? ''

    expect(popover).toContain('A specialist was sent out that the plan did not ask for.')
    expect(popover).toContain('8 documentation searches, where 6 is already heavy.')
    expect(popover).toContain('Stop sending out specialists and use what they returned.')
    expect(popover).toContain('Documentation searches')
    expect(popover).toContain('This only informs. It does not stop or steer the turn.')
  })

  it('goes off track and shows the worst level reached', async () => {
    const off = health({
      level: 'OffTrack',
      effort: 'Extreme',
      advice: 'AnswerNow',
      reasons: [
        {
          code: 'BudgetNearLimit',
          severity: 'OffTrack',
          value: 110,
          limit: 120,
          text: '',
          subject: 'ToolCalls',
        },
      ],
      peakLevel: 'OffTrack',
      peakEffort: 'Extreme',
    })
    const { controller } = controllerWith(
      vi
        .fn()
        .mockResolvedValue(
          itemsOf({ kind: 'Health', health: wandering }, { kind: 'Health', health: off }),
        ),
    )

    harness = await mounted(controller)
    await controller.send('Summarise everything', false)
    await harness.settle()

    expect(harness.byTestId('turn-health-chip')?.textContent).toContain('Off track')
    expect(harness.byTestId('turn-health-chip')?.textContent).toContain('Extreme effort')
    expect(harness.byTestId('turn-health-popover')?.textContent).toContain(
      'Tool calls is at 92% of its limit (110 of 120).',
    )
  })

  it('lets the person stop or steer the turn from the popover while it runs', async () => {
    const guidance = vi.fn().mockResolvedValue(undefined)
    const { stream, release } = held({ kind: 'Health', health: wandering })
    const { controller, api } = controllerWith(stream, guidance)

    harness = await mounted(controller)
    void controller.send('Why was the rule changed?', false)
    await harness.settle()

    expect(harness.byTestId('turn-health-stop')).not.toBeNull()

    const input = harness.byTestId('turn-health-steer-text') as HTMLInputElement

    input.value = 'Just answer from what you have'
    input.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    ;(harness.byTestId('turn-health-steer') as HTMLButtonElement).click()
    await harness.settle()

    expect(guidance).toHaveBeenCalledWith(1, 'Just answer from what you have')

    ;(harness.byTestId('turn-health-stop') as HTMLButtonElement).click()
    await harness.settle()

    expect(api.stop).toHaveBeenCalled()

    release()
  })

  it('offers neither once the turn has ended, and clears when the next turn starts', async () => {
    const stream = vi
      .fn()
      .mockResolvedValueOnce(
        itemsOf(
          { kind: 'Health', health: wandering },
          { kind: 'Text', text: 'Done.', messageId: 3 },
        ),
      )
      .mockResolvedValueOnce(itemsOf({ kind: 'Text', text: 'Again.', messageId: 4 }))
    const { controller } = controllerWith(stream)

    harness = await mounted(controller)
    await controller.send('first', false)
    await harness.settle()

    expect(harness.byTestId('turn-health-chip')).not.toBeNull()
    expect(harness.byTestId('turn-health-stop')).toBeNull()
    expect(harness.byTestId('turn-health-steer')).toBeNull()

    await controller.send('second', false)
    await harness.settle()

    expect(controller.state.health).toBeNull()
    expect(harness.byTestId('turn-health')).toBeNull()
  })
})
