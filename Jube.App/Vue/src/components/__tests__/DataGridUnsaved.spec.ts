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
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter } from 'vue-router'
import { createI18nInstance } from '../../i18n'
import { useConfirmStore } from '../../stores/confirm'
import { mountVapor, type MountedVapor } from '../../test-support/mountVapor'
import DataGridUnsavedHost from './DataGridUnsavedHost.vue'

let mounted: MountedVapor | undefined

const settle = () => new Promise((resolve) => setTimeout(resolve, 60))

const find = <T extends Element>(selector: string) => mounted!.root.querySelector<T>(selector)

async function open() {
  for (const name of ['offsetHeight', 'offsetWidth', 'clientHeight', 'clientWidth'] as const) {
    vi.spyOn(HTMLElement.prototype, name, 'get').mockReturnValue(600)
  }

  const pinia = createPinia()
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { render: () => null } }],
  })

  setActivePinia(pinia)
  mounted = mountVapor(DataGridUnsavedHost, {
    plugins: [pinia, createI18nInstance(), router],
  })
  await settle()
  find<HTMLButtonElement>('[data-testid="grid-expand"]')!.click()
  await settle()

  return useConfirmStore(pinia)
}

async function type(text: string) {
  const input = find<HTMLInputElement>('[data-testid="draft"]')!

  input.value = text
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await settle()
}

async function click(testid: string) {
  find<HTMLButtonElement>(`[data-testid="${testid}"]`)!.click()
  await settle()
}

describe('DataGrid with unsaved input in an open row', () => {
  afterEach(() => {
    mounted?.unmount()
    mounted = undefined
    vi.restoreAllMocks()
  })

  it('collapses a clean row without asking', async () => {
    const confirm = await open()

    await click('grid-expand')

    expect(confirm.request).toBeUndefined()
    expect(find('[data-testid="draft"]')).toBeNull()
  })

  it.each(['grid-expand', 'grid-reset'])('asks before %s drops typed input', async (testid) => {
    const confirm = await open()

    await type('kept')
    await click(testid)

    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await settle()
    expect(find<HTMLInputElement>('[data-testid="draft"]')?.value).toBe('kept')

    await click(testid)
    confirm.answer(true)
    await settle()
    expect(find('[data-testid="draft"]')).toBeNull()
  })

  it('keeps typed input across a page change and back', async () => {
    await open()
    await type('kept')
    await click('grid-pager-next')
    await click('grid-pager-previous')

    expect(find<HTMLInputElement>('[data-testid="draft"]')?.value).toBe('kept')
  })
})
