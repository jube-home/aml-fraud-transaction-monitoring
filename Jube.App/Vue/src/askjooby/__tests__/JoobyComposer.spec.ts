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
import { reactive } from 'vue'
import type { JoobyController, JoobyState } from '../controller'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import JoobyComposer from '../JoobyComposer.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

function paste(target: HTMLElement, files: File[], types: string[]): Event {
  const event = new Event('paste', { bubbles: true, cancelable: true })

  Object.assign(event, {
    clipboardData: {
      types,
      items: files.map((file) => ({ kind: 'file', getAsFile: () => file })),
    },
  })
  target.dispatchEvent(event)

  return event
}

function drag(target: HTMLElement, type: 'dragover' | 'drop', files: File[]): Event {
  const event = new Event(type, { bubbles: true, cancelable: true })

  Object.assign(event, { dataTransfer: { types: ['Files'], files } })
  target.dispatchEvent(event)

  return event
}

async function mountComposer(
  state: Partial<JoobyState> = {},
  props: { offline?: boolean; attachments?: boolean } = {},
) {
  const controller = {
    state: reactive({
      busy: false,
      allowStop: true,
      stopping: false,
      pending: [],
      options: [],
      selected: [],
      hint: '',
      ...state,
    }),
    send: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn(),
    attachFile: vi.fn(),
    removeAttachment: vi.fn(),
    toggleOption: vi.fn(),
  }

  harness = await mountWith(JoobyComposer, {
    controller: controller as unknown as JoobyController,
    offline: false,
    attachments: true,
    ...props,
  })

  const box = harness.byTestId('composer-text') as HTMLTextAreaElement
  const send = harness.byTestId('composer-send') as HTMLButtonElement
  const type = async (text: string): Promise<void> => {
    box.value = text
    box.dispatchEvent(new Event('input', { bubbles: true }))
    await harness!.settle()
  }
  const enter = async (init: KeyboardEventInit = {}): Promise<void> => {
    box.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true, ...init }),
    )
    await harness!.settle()
  }

  return { controller, box, send, type, enter }
}

describe('JoobyComposer', () => {
  it('sends the typed text once on Enter, shows it and clears the box', async () => {
    const { controller, box, type, enter } = await mountComposer()

    await type('How many?')
    await enter()

    expect(controller.send.mock.calls).toEqual([['How many?', false]])
    expect(box.value).toBe('')
  })

  it('does not send on Shift and Enter or while composing', async () => {
    const { controller, type, enter } = await mountComposer()

    await type('How many?')
    await enter({ shiftKey: true })
    await enter({ isComposing: true })

    expect(controller.send).not.toHaveBeenCalled()
  })

  it('disables send with a reason when empty and enables it once there is text', async () => {
    const { send, type } = await mountComposer()

    expect(send.disabled).toBe(true)
    expect(send.parentElement?.getAttribute('data-tip')).toBe('Type a message first.')

    await type('Go')

    expect(send.disabled).toBe(false)
    expect(send.parentElement?.getAttribute('data-tip')).toBeNull()
  })

  it('allows a ready attachment alone and holds send back while one is uploading', async () => {
    const ready = await mountComposer({
      pending: [{ key: '1', id: 4, name: 'a.csv', uploading: false }],
    })

    expect(ready.send.disabled).toBe(false)
    harness!.unmount()

    const { send, type } = await mountComposer({
      pending: [{ key: '1', name: 'a.csv', uploading: true }],
    })

    await type('Go')

    expect(send.disabled).toBe(true)
    expect(send.parentElement?.getAttribute('data-tip')).toBe('Wait for the upload to finish.')
  })

  it('offers stop only while busy', async () => {
    await mountComposer()

    expect(harness!.byTestId('stop')).toBeNull()
    harness!.unmount()

    const { controller } = await mountComposer({ busy: true })
    ;(harness!.byTestId('stop') as HTMLButtonElement).click()

    expect(controller.stop).toHaveBeenCalledOnce()
  })

  it('offers attach only where attachments are allowed', async () => {
    await mountComposer()

    expect(harness!.byTestId('attach')).not.toBeNull()
    harness!.unmount()

    await mountComposer({}, { attachments: false })

    expect(harness!.byTestId('attach')).toBeNull()
  })

  it('disables the box when offline', async () => {
    const { box, send } = await mountComposer({}, { offline: true })

    expect(box.disabled).toBe(true)
    expect(send.disabled).toBe(true)
  })

  it('attaches a pasted image under a numbered name and stops the default', async () => {
    const { controller, box } = await mountComposer()
    const event = paste(box, [new File(['x'], 'image.png', { type: 'image/png' })], ['Files'])

    expect(event.defaultPrevented).toBe(true)
    expect(controller.attachFile.mock.calls.map((call) => (call[0] as File).name)).toEqual([
      'pasted-1.png',
    ])
  })

  it('leaves a text paste alone', async () => {
    const { controller, box } = await mountComposer()
    const event = paste(
      box,
      [new File(['x'], 'image.png', { type: 'image/png' })],
      ['text/plain', 'Files'],
    )

    expect(event.defaultPrevented).toBe(false)
    expect(controller.attachFile).not.toHaveBeenCalled()
  })

  it('attaches dropped files and shows where to drop them', async () => {
    const { controller } = await mountComposer()
    const target = harness!.byTestId('composer') as HTMLElement
    const files = [new File(['x'], 'a.pdf')]

    drag(target, 'dragover', files)
    await harness!.settle()
    expect(harness!.byTestId('composer-drop')).not.toBeNull()

    expect(drag(target, 'drop', files).defaultPrevented).toBe(true)
    await harness!.settle()

    expect(controller.attachFile).toHaveBeenCalledOnce()
    expect(harness!.byTestId('composer-drop')).toBeNull()
  })

  it('takes neither paste nor drop where attachments are off', async () => {
    const { controller, box } = await mountComposer({}, { attachments: false })
    const files = [new File(['x'], 'image.png', { type: 'image/png' })]

    paste(box, files, ['Files'])
    drag(harness!.byTestId('composer') as HTMLElement, 'drop', files)

    expect(controller.attachFile).not.toHaveBeenCalled()
  })

  it('ticks a choice by its number but leaves a number to be typed past suggestions', async () => {
    const choices = await mountComposer({ options: ['One', 'Two'], optionsOptional: false })
    const digit = (box: HTMLTextAreaElement): KeyboardEvent => {
      const event = new KeyboardEvent('keydown', { key: '1', cancelable: true })
      box.dispatchEvent(event)
      return event
    }

    expect(digit(choices.box).defaultPrevented).toBe(true)
    expect(choices.controller.toggleOption).toHaveBeenCalledWith('One')
    harness!.unmount()

    const suggestions = await mountComposer({ options: ['One', 'Two'], optionsOptional: true })

    expect(digit(suggestions.box).defaultPrevented).toBe(false)
    expect(suggestions.controller.toggleOption).not.toHaveBeenCalled()
  })
})
