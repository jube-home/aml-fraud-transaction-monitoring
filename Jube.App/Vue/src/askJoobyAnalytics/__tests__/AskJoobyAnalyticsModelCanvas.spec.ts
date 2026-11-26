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

import { defineComponent, h } from 'vue'
import { createMemoryHistory, createRouter } from 'vue-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'

const model = vi.hoisted(() => vi.fn())
const versions = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({ analyticsApi: { model, versions } }))

function stub(testid: string, version = true) {
  return {
    default: defineComponent({
      props: {
        versionId: { type: Number, default: undefined },
        modelId: { type: Number, default: undefined },
      },
      emits: ['show', 'live'],
      setup:
        (props, { emit }) =>
        () =>
          h('div', {
            'data-testid': testid,
            'data-version': String(version ? props.versionId : props.modelId),
            onClick: () => emit('show', 3),
          }),
    }),
  }
}

vi.mock('../AnalyticsVersions.vue', () => stub('stub-versions', false))
vi.mock('../AnalyticsVersionStory.vue', () => stub('stub-says'))
vi.mock('../AnalyticsPerformance.vue', () => stub('stub-performs'))
vi.mock('../AnalyticsDiagram.vue', () => stub('stub-looks'))
vi.mock('../AnalyticsEvidence.vue', () => stub('stub-evidence'))
vi.mock('../../components/CanvasIndex.vue', () => ({
  default: defineComponent({
    props: { items: { type: Array, default: () => [] }, label: { type: String, default: '' } },
    emits: ['pick'],
    setup: (props) => () =>
      h(
        'nav',
        { 'aria-label': props.label },
        (props.items as { id: string; label: string }[]).map((item) => h('span', item.label)),
      ),
  }),
}))
vi.mock('../AnalyticsStatusBand.vue', () => ({
  default: defineComponent({
    props: {
      standing: { type: Object, default: undefined },
      viewed: { type: Object, default: undefined },
    },
    emits: ['live'],
    setup:
      (props, { emit }) =>
      () =>
        h(
          'button',
          {
            'data-testid': 'stub-band',
            'data-viewed': String((props.viewed as { id?: number } | undefined)?.id),
            onClick: () => emit('live'),
          },
          'band',
        ),
  }),
}))

import AskJoobyAnalyticsModelCanvas from '../AskJoobyAnalyticsModelCanvas.vue'

let harness: Harness | undefined

function mount(props: Record<string, unknown>): Promise<Harness> {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/:path(.*)*', component: { render: () => null } }],
  })

  return mountWith(AskJoobyAnalyticsModelCanvas, props, [], [router])
}

const version = (id: number, patch: Record<string, unknown> = {}) => ({
  id,
  trainedModelId: 4,
  versionNumber: id,
  isActive: false,
  createdDate: null,
  testRows: null,
  testRocAuc: null,
  testAveragePrecision: null,
  testLogLoss: null,
  testBrierScore: null,
  testExpectedCalibrationError: null,
  warningCodes: [],
  transformedVariableCount: null,
  ...patch,
})

beforeEach(() => {
  localStorage.clear()
  model.mockReset()
  versions.mockReset()
  model.mockResolvedValue({ id: 4, name: 'Fraud model' })
  versions.mockResolvedValue([version(1), version(2, { isActive: true }), version(3)])
})

afterEach(() => harness?.unmount())

describe('AskJoobyAnalyticsModelCanvas', () => {
  it('asks for the model and its versions', async () => {
    harness = await mount({ modelId: 4 })

    expect(model).toHaveBeenCalledWith(4)
    expect(versions).toHaveBeenCalledWith(4)
  })

  it('shows a loading status until the model arrives', async () => {
    model.mockReturnValue(new Promise(() => undefined))

    harness = await mount({ modelId: 4 })

    expect(harness.root.querySelector('[role="status"]')?.getAttribute('aria-label')).toBe(
      'Loading the model',
    )
    expect(harness.byTestId('stub-band')).toBeNull()
  })

  it('says the model could not be loaded when the request fails', async () => {
    model.mockRejectedValue(new Error('refused'))

    harness = await mount({ modelId: 4 })

    expect(harness.root.querySelector('[role="alert"]')?.textContent).toContain(
      'The model could not be loaded.',
    )
    expect(harness.byTestId('stub-band')).toBeNull()
  })

  it('draws the five sections once the model is loaded', async () => {
    harness = await mount({ modelId: 4 })

    for (const id of ['versions', 'says', 'performs', 'looks', 'evidence']) {
      expect(harness.byTestId(`canvas-${id}`), id).not.toBeNull()
    }

    expect(harness.root.querySelector('nav')?.getAttribute('aria-label')).toBe(
      'Sections of the model',
    )
  })

  it('views the live version first and shows it in the hints', async () => {
    harness = await mount({ modelId: 4 })

    expect(harness.byTestId('stub-band')?.getAttribute('data-viewed')).toBe('2')
    expect(harness.byTestId('stub-says')?.getAttribute('data-version')).toBe('2')
    expect(harness.byTestId('canvas-says')?.textContent).toContain('Viewing v2')
  })

  it('views the newest version when none is live', async () => {
    versions.mockResolvedValue([version(1), version(3), version(2)])

    harness = await mount({ modelId: 4 })

    expect(harness.byTestId('stub-band')?.getAttribute('data-viewed')).toBe('3')
  })

  it('says there is no version to show when the model has none', async () => {
    versions.mockResolvedValue([])

    harness = await mount({ modelId: 4 })

    expect(harness.byTestId('canvas-says')?.textContent).toContain(
      'This model has no version to show.',
    )
    expect(harness.byTestId('canvas-says')?.textContent).toContain('No version')
    expect(harness.byTestId('stub-says')).toBeNull()
  })

  it('switches the viewed version when the versions section picks one', async () => {
    harness = await mount({ modelId: 4 })

    harness.byTestId('stub-versions')!.click()
    await harness.settle()

    expect(harness.byTestId('stub-band')?.getAttribute('data-viewed')).toBe('3')
    expect(harness.byTestId('stub-says')?.getAttribute('data-version')).toBe('3')
  })

  it('returns to the live version when the status band asks', async () => {
    harness = await mount({ modelId: 4 })

    harness.byTestId('stub-versions')!.click()
    await harness.settle()
    harness.byTestId('stub-band')!.click()
    await harness.settle()

    expect(harness.byTestId('stub-band')?.getAttribute('data-viewed')).toBe('2')
  })

  it('opens the first three sections and leaves the looks and evidence closed', async () => {
    harness = await mount({ modelId: 4 })

    const open = (id: string) =>
      harness!.byTestId(`canvas-${id}`)!.querySelector('details')!.hasAttribute('open')

    expect([
      open('versions'),
      open('says'),
      open('performs'),
      open('looks'),
      open('evidence'),
    ]).toEqual([true, true, true, false, false])
    expect(harness.byTestId('stub-looks')).toBeNull()
  })
})
