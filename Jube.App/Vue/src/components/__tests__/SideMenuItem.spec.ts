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

import { createMemoryHistory, createRouter, type Router } from 'vue-router'
import { Cog } from 'lucide-vue-next'
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { MenuNode } from '../../layout/menuTree'
import SideMenuItem from '../SideMenuItem.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

function routerAt(name: string, menuRoute?: string): Router {
  const empty = { render: () => null }
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', name: 'home', component: empty },
      { path: '/cases', name: 'cases', component: empty, meta: menuRoute ? { menuRoute } : {} },
      { path: '/rules', name: 'rules', component: empty },
    ],
  })

  void router.push({ name })

  return router
}

async function mount(node: MenuNode, current = 'home', menuRoute?: string): Promise<Harness> {
  const router = routerAt(current, menuRoute)

  await router.isReady()

  return mountWith(SideMenuItem, { node }, [], [router])
}

describe('SideMenuItem', () => {
  it('links a route node to its route with its label', async () => {
    harness = await mount({ key: 'cases', label: 'Cases', routeName: 'cases' })

    const link = harness.byTestId('menu-link-cases')!

    expect(link.tagName).toBe('A')
    expect(link.getAttribute('href')).toBe('/cases')
    expect(link.textContent?.trim()).toBe('Cases')
  })

  it('takes its text from a message key when it has one', async () => {
    harness = await mount({ key: 'cases', labelKey: 'nav.askJooby', routeName: 'cases' })

    expect(harness.byTestId('menu-link-cases')?.textContent?.trim()).not.toBe('')
    expect(harness.byTestId('menu-link-cases')?.textContent).not.toContain('nav.askJooby')
  })

  it('links a node without a route to the legacy page', async () => {
    harness = await mount({ key: 'old', label: 'Old page', legacyPath: '/Old/Page' })

    expect(harness.byTestId('menu-link-old')?.getAttribute('href')).toBe('/Old/Page')
  })

  it('draws the icon hidden from assistive technology', async () => {
    harness = await mount({ key: 'cases', label: 'Cases', routeName: 'cases', icon: Cog })

    expect(
      harness.byTestId('menu-link-cases')?.querySelector('svg[aria-hidden="true"]'),
    ).not.toBeNull()
  })

  it('draws a group as a summary over its children', async () => {
    harness = await mount({
      key: 'work',
      label: 'Work',
      children: [
        { key: 'cases', label: 'Cases', routeName: 'cases' },
        { key: 'rules', label: 'Rules', routeName: 'rules' },
      ],
    })

    expect(harness.byTestId('menu-group-work')?.tagName).toBe('SUMMARY')
    expect(harness.byTestId('menu-link-cases')).not.toBeNull()
    expect(harness.byTestId('menu-link-rules')).not.toBeNull()
  })

  it('opens a group that contains the current route and closes the others', async () => {
    const node: MenuNode = {
      key: 'work',
      label: 'Work',
      children: [{ key: 'cases', label: 'Cases', routeName: 'cases' }],
    }

    harness = await mount(node, 'cases')
    expect(harness.root.querySelector('details')?.hasAttribute('open')).toBe(true)
    harness.unmount()

    harness = await mount(node, 'home')
    expect(harness.root.querySelector('details')?.hasAttribute('open')).toBe(false)
  })

  it('opens the group of the page named by the route menu route', async () => {
    harness = await mount(
      {
        key: 'work',
        label: 'Work',
        children: [{ key: 'rules', label: 'Rules', routeName: 'rules' }],
      },
      'cases',
      'rules',
    )

    expect(harness.root.querySelector('details')?.hasAttribute('open')).toBe(true)
  })

  it('highlights the link of the current menu route', async () => {
    harness = await mount({ key: 'cases', label: 'Cases', routeName: 'cases' }, 'cases', 'cases')

    expect(harness.byTestId('menu-link-cases')?.className).toContain('font-semibold')
  })
})
