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

import { createComponent, defineVaporComponent } from 'vue'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory, createRouter, RouterView, type Router } from 'vue-router'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import { forgetViewStates } from '../../story/viewState'
import type {
  FirstResponderThreshold,
  FirstResponderThresholdList,
} from '../firstResponderThresholdsApi'
import FirstResponderPage from '../FirstResponderPage.vue'

const me = vi.fn<() => Promise<unknown>>()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-first-responder-thresholds-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `grid-${action}-${String(row.key ?? row.guid ?? row.id ?? row.version)}`,
  ),
}))

const routerHost = defineVaporComponent(() => createComponent(RouterView as never))
const guid = '0a000000-0000-4000-8000-000000000001'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined
let router: Router | undefined

afterEach(() => {
  forgetViewStates()
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  router = undefined
  vi.clearAllMocks()
})

function threshold(patch: Partial<FirstResponderThreshold> = {}): FirstResponderThreshold {
  return {
    key: 'Runtime.CpuShare',
    familyId: 1,
    severityId: 1,
    title: 'Processor share',
    meaning: 'How much of the processor the node used.',
    unit: 'percent',
    comparisonId: 1,
    default: 80,
    overrideValue: null,
    effectiveValue: 80,
    sourceId: 1,
    active: true,
    isSet: false,
    valueEditable: true,
    orphaned: false,
    min: 0,
    max: 100,
    version: 0,
    updatedUser: null,
    updatedDate: null,
    ...patch,
  }
}

const cpu = threshold()
const memory = threshold({
  key: 'Runtime.ContainerMemoryShare',
  title: 'Container memory share',
  meaning: 'How much of the container memory limit the node used.',
  default: 85,
  overrideValue: 90,
  effectiveValue: 90,
  sourceId: 2,
  isSet: true,
  version: 2,
})
const offTrack = threshold({
  key: 'AskJooby.OffTrackTurns',
  familyId: 9,
  severityId: 2,
  title: 'Off track turns',
  meaning: 'Turns that strayed from the trail.',
  unit: 'count',
  default: 0,
  effectiveValue: 0,
  max: 1e12,
  active: false,
  isSet: true,
  sourceId: 1,
  version: 1,
})
const failed = threshold({
  key: 'Runtime.Failed',
  title: 'Runtime source could not be read',
  meaning: 'The source failed.',
  unit: 'count',
  default: 0,
  effectiveValue: 0,
  valueEditable: false,
  max: 1e12,
})
const orphan = threshold({
  key: 'Gone.Check',
  familyId: 1,
  title: '',
  meaning: '',
  default: null,
  overrideValue: 5,
  effectiveValue: null,
  sourceId: 2,
  isSet: true,
  orphaned: true,
  version: 1,
})

function list(thresholds = [cpu, memory, offTrack, failed]): FirstResponderThresholdList {
  return {
    overrideCount: thresholds.filter((item) => item.overrideValue !== null).length,
    mutedCount: thresholds.filter((item) => !item.active).length,
    thresholds,
  }
}

function routes(body = list(), extra: StubRoute[] = []): StubRoute[] {
  return [
    ...extra,
    ['GET', /\/api\/FirstResponderThreshold$/, () => ({ status: 200, body })],
    ['GET', /\/api\/FirstResponderThreshold\/[^/]+\/Versions$/, () => ({ status: 200, body: [] })],
    ['GET', /\/api\/FirstResponderInstance$/, () => ({ status: 200, body: [] })],
  ]
}

function landlord(is = true): void {
  me.mockResolvedValue({ userName: 'x', permissions: [], landlord: is })
}

async function mount(query = ''): Promise<Harness> {
  router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: FirstResponderPage as never }],
  })

  await router.push(`/${query}`)
  await router.isReady()

  harness = await mountWith(routerHost, {}, [], [router])

  return harness
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const input = harness!.byTestId(testId) as HTMLInputElement

  expect(input).not.toBeNull()
  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

function text(testId: string): string {
  return harness!.byTestId(testId)?.textContent ?? ''
}

function sent(method: string): unknown {
  return api!.calls.find((call) => call.method === method)?.body
}

describe('FirstResponderPage tabs', () => {
  it('denies someone who is not a landlord, shows no tabs and requests no thresholds', async () => {
    landlord(false)
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('first-responder-denied')).not.toBeNull()
    expect(harness!.byTestId('first-responder-tabs')).toBeNull()
    expect(api.calls.some((call) => call.path.includes('FirstResponderThreshold'))).toBe(false)
  })

  it('opens on the reports and moves to the thresholds on the second tab and back', async () => {
    landlord()
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('thresholds-card')).toBeNull()

    await click('tab-thresholds')

    expect(router!.currentRoute.value.query.tab).toBe('thresholds')
    expect(harness!.byTestId('thresholds-card')).not.toBeNull()

    await click('tab-reports')

    expect(router!.currentRoute.value.query.tab).toBe('reports')
    expect(harness!.byTestId('thresholds-card')).toBeNull()
  })
})

describe('FirstResponderPage thresholds list', () => {
  it('lists every check with the threshold in use and totals the changed and switched off on the beat', async () => {
    landlord()
    api = stubApi(routes())
    await mount('?tab=thresholds')

    const row = text('thresholds-row-Runtime.ContainerMemoryShare')

    expect(row).toContain('Container memory share')
    expect(row).toContain('Runtime.ContainerMemoryShare')
    expect(row).toContain('90 percent')
    expect(harness!.byTestId('thresholds-row-AskJooby.OffTrackTurns')).not.toBeNull()
    expect(text('thresholds-count')).toBe('4')
    expect(text('beat-thresholds')).toContain('4 in total')
    expect(text('beat-thresholds')).toContain('1 changed')
    expect(text('beat-thresholds')).toContain('1 switched off')
  })

  it('filters by key, title and meaning from the card header', async () => {
    landlord()
    api = stubApi(routes())
    await mount('?tab=thresholds')

    await type('thresholds-filter', 'processor')
    expect(harness!.byTestId('thresholds-row-Runtime.CpuShare')).not.toBeNull()
    expect(harness!.byTestId('thresholds-row-Runtime.ContainerMemoryShare')).toBeNull()

    await type('thresholds-filter', 'offtrack')
    expect(harness!.byTestId('thresholds-row-AskJooby.OffTrackTurns')).not.toBeNull()

    await type('thresholds-filter', 'nothing like it')
    expect(text('thresholds-table')).toContain('No check matches.')
  })

  it('says it could not load inside the card when the server fails', async () => {
    landlord()
    api = stubApi([['GET', /\/api\/FirstResponderThreshold$/, () => ({ status: 500 })]])
    await mount('?tab=thresholds')

    expect(
      harness!.byTestId('thresholds-card')!.contains(harness!.byTestId('thresholds-failed')),
    ).toBe(true)
  })
})

describe('FirstResponderPage threshold record', () => {
  it('opens a check from the list with its meaning, limits and the address of the edit step', async () => {
    landlord()
    api = stubApi(routes())
    await mount('?tab=thresholds')
    await click('grid-edit-Runtime.CpuShare')

    expect(harness!.byTestId('thresholds-card')).toBeNull()
    expect(text('threshold-record')).toContain('How much of the processor the node used.')
    expect(text('threshold-limits')).toContain('Default: 80')
    expect(text('threshold-limits')).toContain('Allowed: 0 to 100')
    expect(router!.currentRoute.value.query.path).toBe('threshold:Runtime.CpuShare')
  })

  it('saves the threshold, whether it is evaluated, the note and the version seen, then returns to the list', async () => {
    landlord()
    api = stubApi(
      routes(list(), [
        [
          'PUT',
          /\/api\/FirstResponderThreshold\/Runtime\.CpuShare$/,
          () => ({ status: 200, body: cpu }),
        ],
      ]),
    )
    await mount('?tab=thresholds&path=threshold:Runtime.CpuShare')
    await type('threshold-input', '95')
    await type('threshold-note-input', 'busy node')
    await click('threshold-save')

    expect(sent('PUT')).toEqual({
      overrideValue: 95,
      active: true,
      changeNote: 'busy node',
      expectedVersion: 0,
    })
    expect(harness!.byTestId('thresholds-card')).not.toBeNull()
  })

  it('switches a check off without a threshold of its own', async () => {
    landlord()
    api = stubApi(
      routes(list(), [
        [
          'PUT',
          /\/api\/FirstResponderThreshold\/Runtime\.CpuShare$/,
          () => ({ status: 200, body: cpu }),
        ],
      ]),
    )
    await mount('?tab=thresholds&path=threshold:Runtime.CpuShare')
    await click('threshold-active')
    await click('threshold-save')

    expect(sent('PUT')).toEqual({
      overrideValue: null,
      active: false,
      changeNote: '',
      expectedVersion: 0,
    })
  })

  it('resets an overridden check when its threshold is emptied and it stays evaluated', async () => {
    landlord()
    api = stubApi(
      routes(list(), [
        [
          'POST',
          /\/api\/FirstResponderThreshold\/Runtime\.ContainerMemoryShare\/Reset$/,
          () => ({ status: 200, body: memory }),
        ],
      ]),
    )
    await mount('?tab=thresholds&path=threshold:Runtime.ContainerMemoryShare')

    expect((harness!.byTestId('threshold-input') as HTMLInputElement).value).toBe('90')

    await type('threshold-input', '')
    await click('threshold-save')

    expect(sent('POST')).toEqual({ changeNote: '', expectedVersion: 2 })
    expect(api.calls.some((call) => call.method === 'PUT')).toBe(false)
  })

  it('refuses locally above 100 percent, below 0 and not a number, sending nothing', async () => {
    landlord()
    api = stubApi(routes())
    await mount('?tab=thresholds&path=threshold:Runtime.CpuShare')

    await type('threshold-input', '101')
    await click('threshold-save')
    expect(text('threshold-issue')).toContain('at most 100')

    await type('threshold-input', '-1')
    await click('threshold-save')
    expect(text('threshold-issue')).toContain('at least 0')

    await type('threshold-input', 'abc')
    await click('threshold-save')
    expect(text('threshold-issue')).toContain('Enter a number')
    expect(api.calls.some((call) => call.method === 'PUT')).toBe(false)
  })

  it('offers only the switch and the note on a check whose threshold is fixed', async () => {
    landlord()
    api = stubApi(routes())
    await mount('?tab=thresholds&path=threshold:Runtime.Failed')

    expect(harness!.byTestId('threshold-fixed')).not.toBeNull()
    expect(harness!.byTestId('threshold-locked')).not.toBeNull()
    expect(harness!.byTestId('threshold-input')).toBeNull()
    expect(harness!.byTestId('threshold-active')).not.toBeNull()
  })

  it('offers only reset on an orphaned override', async () => {
    landlord()
    api = stubApi(routes(list([cpu, orphan])))
    await mount('?tab=thresholds&path=threshold:Gone.Check')

    expect(harness!.byTestId('threshold-orphaned')).not.toBeNull()
    expect(harness!.byTestId('threshold-save')).toBeNull()
    expect(harness!.byTestId('threshold-active')).toBeNull()
    expect(harness!.byTestId('threshold-reset')).not.toBeNull()
  })

  it('shows a refusal from the server at the top of the check and keeps the draft', async () => {
    landlord()
    api = stubApi(
      routes(list(), [
        [
          'PUT',
          /\/api\/FirstResponderThreshold\/Runtime\.CpuShare$/,
          () => ({ status: 409, body: 'The threshold changed while you were editing.' }),
        ],
      ]),
    )
    await mount('?tab=thresholds&path=threshold:Runtime.CpuShare')
    await type('threshold-input', '95')
    await click('threshold-save')

    expect(text('threshold-reasons')).toContain('changed while you were editing')
    expect((harness!.byTestId('threshold-input') as HTMLInputElement).value).toBe('95')
  })

  it('closes back to the list and warns about an unknown check', async () => {
    landlord()
    api = stubApi(routes())
    await mount('?tab=thresholds&path=threshold:Runtime.CpuShare')
    await click('threshold-close')

    expect(harness!.byTestId('thresholds-card')).not.toBeNull()

    harness!.unmount()
    await mount('?tab=thresholds&path=threshold:Nothing.Here')

    expect(text('threshold-missing')).toContain('No check matches.')
  })
})

describe('FirstResponderPage result shortcut', () => {
  it('moves from a result to the edit step of its check on the thresholds tab', async () => {
    landlord()
    api = stubApi(
      routes(list(), [
        [
          'GET',
          /\/api\/FirstResponderInstance\/ByGuid\/[^/]+\/Results$/,
          () => ({
            status: 200,
            body: [
              {
                id: 7,
                checkKey: 'Runtime.CpuShare',
                title: 'Processor share',
                meaning: 'How much of the processor the node used.',
                familyId: 1,
                severityId: 1,
                subject: null,
                value: 93,
                threshold: 80,
                comparisonId: 1,
                thresholdSourceId: 1,
                unit: 'percent',
                sampleCount: 4,
                baselineMean: null,
                baselineStandardDeviation: null,
                createdDate: '2026-12-08T10:00:00Z',
                contrastValue: null,
                contrastMatched: null,
              },
            ],
          }),
        ],
        [
          'GET',
          /\/api\/FirstResponderInstance\/ByGuid\/[^/]+$/,
          () => ({
            status: 200,
            body: {
              guid,
              statusId: 3,
              windowFromDate: '2026-12-08T09:45:00Z',
              windowToDate: '2026-12-08T10:00:00Z',
              checksEvaluated: 4,
              alertCount: 1,
              noteCount: 0,
              sourcesFailed: 0,
              resultsDropped: 0,
              catalogueHash: 'abc',
              thresholdHash: null,
              progress: 1,
              error: null,
              createdUser: 'x',
              createdDate: '2026-12-08T10:00:00Z',
              startedDate: null,
              completedDate: null,
              contrastFromDate: null,
              contrastToDate: null,
              newAlertCount: 1,
            },
          }),
        ],
      ]),
    )
    await mount(`?path=instance:${guid}/result:7`)
    await click('first-responder-result-threshold')

    expect(router!.currentRoute.value.query.tab).toBe('thresholds')
    expect(router!.currentRoute.value.query.path).toBe('threshold:Runtime.CpuShare')
    expect(harness!.byTestId('threshold-editor')).not.toBeNull()

    await click('threshold-close')

    expect(harness!.byTestId('thresholds-card')).not.toBeNull()
  })
})
