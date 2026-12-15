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
import { nextTick } from 'vue'
import { TabulatorFull } from 'tabulator-tables'
import DataGridSummaryHost from './DataGridSummaryHost.vue'
import { createI18nInstance } from '../../i18n'
import { mountVapor, type MountedVapor } from '../../test-support/mountVapor'

const columns = [{ title: 'Name', field: 'name' }]

const rows = [
  { id: 1, name: 'Alpha' },
  { id: 2, name: 'Beta' },
]

interface FakeObserver {
  callback: ResizeObserverCallback
  targets: Element[]
  disconnected: boolean
}

let observers: FakeObserver[] = []
let mounted: MountedVapor | undefined

async function settle(): Promise<void> {
  await nextTick()
  await new Promise((resolve) => setTimeout(resolve, 40))
}

const sizes = ['offsetHeight', 'offsetWidth', 'clientHeight', 'clientWidth'] as const
const originals = sizes.map((name) => Object.getOwnPropertyDescriptor(HTMLElement.prototype, name))

describe('DataGrid expanded rows', () => {
  beforeEach(() => {
    observers = []

    for (const name of sizes) {
      Object.defineProperty(HTMLElement.prototype, name, { configurable: true, value: 600 })
    }

    vi.stubGlobal(
      'ResizeObserver',
      class {
        private readonly record: FakeObserver

        constructor(callback: ResizeObserverCallback) {
          this.record = { callback, targets: [], disconnected: false }
          observers.push(this.record)
        }

        observe(target: Element): void {
          this.record.targets.push(target)
        }

        unobserve(): void {}

        disconnect(): void {
          this.record.disconnected = true
        }
      },
    )
  })

  afterEach(() => {
    mounted?.unmount()
    mounted = undefined
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
    sizes.forEach((name, index) => {
      const original = originals[index]

      if (original) Object.defineProperty(HTMLElement.prototype, name, original)
      else delete (HTMLElement.prototype as unknown as Record<string, unknown>)[name]
    })
  })

  async function mountGrid(): Promise<MountedVapor> {
    mounted = mountVapor(DataGridSummaryHost, {
      props: { columns, rows },
      plugins: [createI18nInstance()],
    })
    await settle()

    return mounted
  }

  function expander(): HTMLButtonElement {
    return document.querySelector<HTMLButtonElement>('[data-testid="grid-expand"]')!
  }

  function grid(): HTMLElement {
    return document.querySelector<HTMLElement>('.tabulator')!
  }

  function notify(observer: FakeObserver, width = 600): void {
    observer.callback(
      [{ target: observer.targets[0], contentRect: { width } } as unknown as ResizeObserverEntry],
      undefined as unknown as ResizeObserver,
    )
  }

  it('lets go of a detail that new rows removed from the page', async () => {
    const grid = await mountGrid()

    expander().click()
    await settle()

    const detail = document.querySelector('[data-detail]')!
    const observer = observers.find((one) => one.targets.includes(detail))!

    grid.setProps({ rows: rows.map((row) => ({ ...row })) })
    await settle()

    expect(detail.isConnected).toBe(false)
    expect(() => notify(observer)).not.toThrow()
    expect(observer.disconnected).toBe(true)
    expect(document.querySelector('[data-testid="summary-body"]')?.textContent).toBe('1:Alpha')
  })

  it('keeps the scroll position when a width change redraws the grid', async () => {
    await mountGrid()

    const holder = document.querySelector<HTMLElement>('.tabulator-tableholder')!
    const position = { scrollLeft: 0, scrollTop: 0 }

    for (const name of ['scrollLeft', 'scrollTop'] as const) {
      Object.defineProperty(holder, name, {
        configurable: true,
        get: () => position[name],
        set: (value: number) => (position[name] = value),
      })
    }

    const redraw = vi.spyOn(TabulatorFull.prototype, 'redraw').mockImplementation(() => {
      position.scrollLeft = 0
      position.scrollTop = 0
    })

    position.scrollLeft = 500
    position.scrollTop = 200
    notify(
      observers.find((one) => one.targets.includes(grid()))!,
      880,
    )

    expect(redraw).toHaveBeenCalledWith(true)
    expect(position).toEqual({ scrollLeft: 500, scrollTop: 200 })
  })

  it('follows the width of the port when its scroll bar comes and goes', async () => {
    await mountGrid()

    const holder = document.querySelector<HTMLElement>('.tabulator-tableholder')!
    const observer = observers.find((one) => one.targets.includes(holder))!

    Object.defineProperty(holder, 'clientWidth', { configurable: true, get: () => 585 })
    observer.callback(
      [{ target: holder, contentRect: { width: 585 } } as unknown as ResizeObserverEntry],
      undefined as unknown as ResizeObserver,
    )

    expect(grid().style.getPropertyValue('--grid-view')).toBe('585px')
  })
})
