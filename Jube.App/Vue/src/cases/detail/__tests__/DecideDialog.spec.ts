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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useConfirmStore } from '../../../stores/confirm'
import { installDialogStubs, mountWith, type Harness } from '../../checklist/__tests__/support'
import DecideDialogHost from './DecideDialogHost.vue'

let harness: Harness | undefined

beforeEach(() => installDialogStubs())

afterEach(() => harness?.unmount())

async function mount(props: Record<string, unknown> = {}, events: string[] = []): Promise<Harness> {
  return mountWith(DecideDialogHost, props, events)
}

const box = (): Element => harness!.root.querySelector('.modal-box')!

function submitKey(): void {
  harness!.byTestId('field')!.dispatchEvent(
    new KeyboardEvent('keydown', {
      key: 'Enter',
      ctrlKey: true,
      bubbles: true,
      cancelable: true,
    }),
  )
}

describe('DecideDialog shell', () => {
  it('keeps the box it had when no new prop is given', async () => {
    harness = await mount()

    expect([...box().classList].sort()).toEqual([
      'flex',
      'flex-col',
      'gap-4',
      'max-w-lg',
      'modal-box',
      'p-0',
    ])
    expect(box().querySelector('footer')).toBeNull()
    expect(harness.root.querySelector('[role="alert"]')).toBeNull()
    expect(harness.byTestId('shell-subtitle')).toBeNull()
  })

  it.each([
    [{ size: 'sm' }, 'max-w-lg'],
    [{ size: 'md' }, 'max-w-3xl'],
    [{ size: 'lg' }, 'max-w-5xl'],
    [{ wide: true }, 'max-w-5xl'],
  ])('sizes the box for %o', async (props, expected) => {
    harness = await mount(props)

    expect(box().classList).toContain(expected)
  })

  it('shows the subtitle under the title', async () => {
    harness = await mount({ subtitle: 'AML-9041 A-1' })

    expect(harness.byTestId('shell-subtitle')!.textContent).toContain('AML-9041 A-1')
  })

  it('draws the footer after the body, inside the dialog, with the body scrolling', async () => {
    harness = await mount({ size: 'md', footed: true })
    harness.byTestId('field')!.click()
    await harness.settle()

    const bar = box().querySelector('footer')!

    expect(harness.byTestId('shell')!.contains(bar)).toBe(true)
    expect(box().lastElementChild).toBe(bar)
    expect(bar.previousElementSibling!.classList).toContain('overflow-y-auto')
    expect(box().classList).toContain('max-h-[calc(100dvh-4rem)]')
    expect(bar.querySelector('[data-testid="decide-submit-key"]')).not.toBeNull()
  })

  it('clicks the enabled primary of the footer on Ctrl and Enter', async () => {
    harness = await mount({ footed: true }, ['save'])
    submitKey()

    expect(harness.mounted.emitted.save).toHaveLength(1)
  })

  it('does nothing on Ctrl and Enter when the primary of the footer is disabled', async () => {
    harness = await mount({ footed: true, disabled: true }, ['save'])
    submitKey()

    expect(harness.mounted.emitted.save).toBeUndefined()
  })

  it('draws a problem as an alert and nothing for an empty one', async () => {
    harness = await mount({ problem: 'The server refused.' })

    expect(harness.root.querySelector('[role="alert"]')!.textContent).toContain(
      'The server refused.',
    )
    harness.unmount()
    harness = await mount({ problem: '' })

    expect(harness.root.querySelector('[role="alert"]')).toBeNull()
  })

  it('still asks before closing over typed text', async () => {
    harness = await mount({ size: 'md', footed: true }, ['close'])

    const field = harness.byTestId('field') as HTMLInputElement

    field.value = 'typed'
    field.dispatchEvent(new Event('input', { bubbles: true }))
    const ask = vi.spyOn(useConfirmStore(harness.pinia), 'ask').mockResolvedValue(false)

    ;(harness.root.querySelector('header button') as HTMLButtonElement).click()
    await harness.settle()

    expect(ask).toHaveBeenCalled()
    expect(harness.mounted.emitted.close).toBeUndefined()
  })

  it('names the dialog by its title and describes it by its subtitle', async () => {
    harness = await mount({ subtitle: 'AML-9041 A-1' })

    const dialog = harness.byTestId('shell')!
    const named = harness.root.querySelector(`[id="${dialog.getAttribute('aria-labelledby')}"]`)
    const described = harness.root.querySelector(
      `[id="${dialog.getAttribute('aria-describedby')}"]`,
    )

    expect(named!.textContent).toBe('Title')
    expect(described!.textContent).toContain('AML-9041 A-1')
  })

  it('has no description when there is no subtitle', async () => {
    harness = await mount()

    expect(harness.byTestId('shell')!.hasAttribute('aria-describedby')).toBe(false)
  })

  describe('focus', () => {
    async function opened(props: Record<string, unknown> = {}, events: string[] = ['close']) {
      harness = await mount({ footed: true, shown: false, ...props }, events)
      const launcher = harness.byTestId('launcher') as HTMLButtonElement

      launcher.focus()
      harness.mounted.setProps({ shown: true })
      await harness.settle()

      return launcher
    }

    it('moves to the first field of the body on open', async () => {
      await opened()

      expect(document.activeElement).toBe(harness!.byTestId('other'))
    })

    it('moves to the field the caller names', async () => {
      await opened({ autofocus: '[data-testid="field"]' })

      expect(document.activeElement).toBe(harness!.byTestId('field'))
    })

    it('returns to the element that launched it on close', async () => {
      const launcher = await opened()

      harness!.mounted.setProps({ shown: false })
      await harness!.settle()

      expect(document.activeElement).toBe(launcher)
    })

    it('returns to the launcher by test id when it was drawn again meanwhile', async () => {
      const launcher = await opened()
      const again = launcher.cloneNode(true) as HTMLButtonElement

      launcher.replaceWith(again)
      harness!.mounted.setProps({ shown: false })
      await harness!.settle()

      expect(document.activeElement).toBe(again)
    })

    it('returns to the element the caller names when the launcher is gone', async () => {
      const launcher = await opened({ returnTo: '[data-testid="fallback"]' })
      const fallback = document.createElement('button')

      fallback.dataset.testid = 'fallback'
      harness!.root.append(fallback)
      launcher.remove()
      harness!.mounted.setProps({ shown: false })
      await harness!.settle()

      expect(document.activeElement).toBe(fallback)
    })
  })

  describe('closing', () => {
    async function ready(props: Record<string, unknown>) {
      harness = await mount({ footed: true, ...props }, ['close'])

      return vi.spyOn(useConfirmStore(harness.pinia), 'ask').mockResolvedValue(false)
    }

    function type(): void {
      const field = harness!.byTestId('field') as HTMLInputElement

      field.value = 'typed'
      field.dispatchEvent(new Event('input', { bubbles: true }))
    }

    function escape(): void {
      harness!
        .byTestId('shell')!
        .dispatchEvent(new Event('cancel', { bubbles: false, cancelable: true }))
    }

    function backdrop(): void {
      ;(harness!.root.querySelector('.modal-backdrop button') as HTMLButtonElement).click()
    }

    it.each([
      ['escape', escape],
      ['the backdrop', backdrop],
    ])('asks on %s when the caller says it is dirty, even with nothing typed', async (_, act) => {
      const ask = await ready({ dirty: true })

      act()
      await harness!.settle()

      expect(ask).toHaveBeenCalledTimes(1)
      expect(harness!.mounted.emitted.close).toBeUndefined()
    })

    it.each([
      ['escape', escape],
      ['the backdrop', backdrop],
    ])('closes on %s without asking when the caller says it is clean', async (_, act) => {
      const ask = await ready({ dirty: false })

      type()
      act()
      await harness!.settle()

      expect(ask).not.toHaveBeenCalled()
      expect(harness!.mounted.emitted.close).toHaveLength(1)
    })

    it('closes after the discard question is confirmed', async () => {
      const ask = await ready({ dirty: true })

      ask.mockResolvedValue(true)
      escape()
      await harness!.settle()

      expect(harness!.mounted.emitted.close).toHaveLength(1)
    })

    it('closes on escape without asking when nothing was typed and no flag is given', async () => {
      const ask = await ready({})

      escape()
      await harness!.settle()

      expect(ask).not.toHaveBeenCalled()
      expect(harness!.mounted.emitted.close).toHaveLength(1)
    })
  })

  describe('loading', () => {
    it('draws a status skeleton instead of the body and disables the footer', async () => {
      harness = await mount({ footed: true, loading: true }, ['save'])

      const status = harness.root.querySelector('[role="status"]')!

      expect(status.textContent).toContain('Loading')
      expect(status.querySelector('.skeleton')).not.toBeNull()
      expect(harness.byTestId('field')).toBeNull()
      expect(harness.byTestId('shell')!.getAttribute('aria-busy')).toBe('true')
      expect(
        box().querySelector<HTMLButtonElement>('footer .btn-primary')!.matches(':disabled'),
      ).toBe(true)
      expect(box().querySelector('[data-testid="decide-submit-key"]')).toBeNull()
    })

    it('draws the body again when loading ends', async () => {
      harness = await mount({ footed: true, loading: true, shown: false }, ['save'])
      harness.mounted.setProps({ shown: true })
      await harness.settle()
      harness.mounted.setProps({ loading: false })
      await harness.settle()

      expect(harness.root.querySelector('[role="status"]')).toBeNull()
      expect(harness.byTestId('field')).not.toBeNull()
      expect(harness.byTestId('shell')!.hasAttribute('aria-busy')).toBe(false)
      expect(document.activeElement).toBe(harness.byTestId('other'))
    })
  })
})
