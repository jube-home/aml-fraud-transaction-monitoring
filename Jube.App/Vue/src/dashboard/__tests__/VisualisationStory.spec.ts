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
import { defineComponent, h } from 'vue'
import { createMemoryHistory, createRouter, type Router } from 'vue-router'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'

const directory = vi.hoisted(() => vi.fn())
const registry = vi.hoisted(() => vi.fn())
const parameters = vi.hoisted(() => vi.fn())
const tiles = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({
  dashboardApi: {
    directory,
    registry,
    parameters,
    tiles,
    createParameter: vi.fn(),
    updateParameter: vi.fn(),
    deleteParameter: vi.fn(),
  },
}))

vi.mock('../VisualisationDirectory.vue', async () => ({
  default: defineComponent({
    emits: ['edit', 'open'],
    setup:
      (_props, { emit }) =>
      () =>
        h('div', { 'data-testid': 'stub-directory' }, [
          h('button', { 'data-testid': 'stub-new', onClick: () => emit('edit', { kind: 'new' }) }),
        ]),
  }),
}))

vi.mock('../VisualisationDashboard.vue', async () => {
  const { useBeatContext } = await import('../../story/beatContext')
  const { default: VisualisationParameters } = await import('../VisualisationParameters.vue')

  return {
    default: defineComponent({
      props: { parameters: { type: Object, default: () => ({}) } },
      emits: ['edit', 'run'],
      setup(props, { emit }) {
        const arrange = useBeatContext('arrange', () => ({ editing: false }))

        return () =>
          h('div', { 'data-testid': 'stub-dashboard' }, [
            h('span', { 'data-testid': 'stub-arranging' }, String(arrange.editing)),
            h('button', {
              'data-testid': 'stub-arrange',
              onClick: () => {
                arrange.editing = true
              },
            }),
            h('span', { 'data-testid': 'stub-parameters' }, JSON.stringify(props.parameters)),
            h(VisualisationParameters, {
              definitions: [
                { id: 4, name: 'Region', dataTypeId: 1, defaultValue: null, required: false },
              ],
              values: {},
              missing: [],
              editable: arrange.editing,
              registryId: 9,
              tiles: [],
            }),
            h('button', {
              'data-testid': 'stub-settings',
              onClick: () => emit('edit', { kind: 'settings' }),
            }),
            h('button', {
              'data-testid': 'stub-tile',
              onClick: () => emit('edit', { kind: 'tile', id: 21 }),
            }),
          ])
      },
    }),
  }
})

vi.mock('../RecordWorkspace.vue', async () => ({
  default: defineComponent({
    props: { path: { type: String, default: '' }, testid: { type: String, default: '' } },
    setup: (props) => () => h('div', { 'data-testid': props.testid }, props.path),
  }),
}))

vi.mock('../TileWorkspace.vue', async () => ({
  default: defineComponent({
    props: { tileId: { type: Number, default: 0 } },
    emits: ['saved'],
    setup:
      (props, { emit }) =>
      () =>
        h('div', { 'data-testid': 'tile-workspace' }, [
          h('span', String(props.tileId)),
          h('button', { 'data-testid': 'stub-saved', onClick: () => emit('saved', {}) }),
        ]),
  }),
}))

import VisualisationStory from '../VisualisationStory.vue'

let harness: Harness | undefined
let router: Router | undefined

beforeEach(() => {
  directory.mockResolvedValue([{ id: 9, guid: 'g', name: 'Overview', contextKindId: 1 }])
  registry.mockResolvedValue({ id: 9, guid: 'g', name: 'Overview', columns: 12, rowHeight: 80 })
  parameters.mockResolvedValue([{ id: 4, name: 'Region', dataTypeId: 1, required: false }])
  tiles.mockResolvedValue([{ id: 21, name: 'Totals', priority: 1 }])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  router = undefined
  vi.clearAllMocks()
})

async function mountAt(location: string, guid = ''): Promise<void> {
  router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/visualisation', name: 'visualisation', component: { template: '<div/>' } },
      {
        path: '/visualisation/:guid',
        name: 'visualisationView',
        component: { template: '<div/>' },
      },
    ],
  })

  await router.push(location)
  await router.isReady()
  harness = await mountWith(VisualisationStory, { guid }, [], [router])
}

function click(testId: string): Promise<void> {
  harness!.byTestId(testId)!.click()

  return harness!.settle()
}

describe('VisualisationStory edit beat', () => {
  it('shows no edit beat without the query and keeps the directory as the content', async () => {
    await mountAt('/visualisation')

    expect(harness!.byTestId('stub-directory')).not.toBeNull()
    expect(harness!.byTestId('directory-setup')).toBeNull()
  })

  it('opens the new record beat from the directory', async () => {
    await mountAt('/visualisation')

    await click('stub-new')
    expect(router!.currentRoute.value.query.path).toBe('new')
    expect(harness!.byTestId('directory-setup')!.textContent).toBe('adminVisualisations')
    expect(harness!.byTestId('stub-directory')).toBeNull()
  })

  it('reads the edit query as a deep link and adds the beat after the dashboard', async () => {
    await mountAt('/visualisation/g?Region=West&path=settings', 'g')

    expect(harness!.byTestId('record-workspace')!.textContent).toBe('adminVisualisations:9')
    expect(router!.currentRoute.value.query.Region).toBe('West')
    expect(harness!.byTestId('stub-dashboard')).toBeNull()
    expect(harness!.root.querySelector('[id^="beat-title-edit-settings"]')).not.toBeNull()
  })

  it('opens a tile from the dashboard keeping the parameter query, and closes on save', async () => {
    await mountAt('/visualisation/g?Region=West', 'g')

    await click('stub-tile')
    expect(router!.currentRoute.value.query).toEqual({ Region: 'West', path: 'tile:21' })
    expect(harness!.byTestId('tile-workspace')).not.toBeNull()

    await click('stub-saved')
    expect(router!.currentRoute.value.query).toEqual({ Region: 'West' })
    expect(harness!.byTestId('tile-workspace')).toBeNull()
  })

  it('mounts no hidden copy of the dashboard in the tile beat', async () => {
    await mountAt('/visualisation/g?Region=West', 'g')

    await click('stub-tile')
    expect(harness!.byTestId('stub-dashboard')).toBeNull()
  })

  it('keeps the dashboard arranging after a trip to a tile beat and back', async () => {
    await mountAt('/visualisation/g?Region=West', 'g')

    await click('stub-arrange')
    expect(harness!.byTestId('stub-arranging')!.textContent).toBe('true')

    await click('stub-tile')
    await click('stub-saved')
    expect(harness!.byTestId('stub-arranging')!.textContent).toBe('true')
  })

  it('keeps an open parameter editor and its unsaved draft across a tile beat', async () => {
    await mountAt('/visualisation/g', 'g')

    await click('stub-arrange')
    await click('param-edit-4')

    const name = harness!.byTestId('param-name') as HTMLInputElement

    name.value = 'Area'
    name.dispatchEvent(new Event('input', { bubbles: true }))
    await harness!.settle()
    expect(harness!.byTestId('unsaved-dashboard-g')).not.toBeNull()

    await click('stub-tile')
    expect(harness!.byTestId('tile-workspace')).not.toBeNull()

    await click('stub-saved')
    expect((harness!.byTestId('param-name') as HTMLInputElement).value).toBe('Area')
  })

  it('ignores an edit value that does not belong to the page', async () => {
    await mountAt('/visualisation?path=tile:3')

    expect(harness!.byTestId('record-workspace')).toBeNull()
    expect(harness!.byTestId('tile-workspace')).toBeNull()
  })
})
