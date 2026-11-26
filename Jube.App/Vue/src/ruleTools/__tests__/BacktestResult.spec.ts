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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import type { BacktestRequest, BacktestResult } from '../types'
import BacktestResultView from '../BacktestResult.vue'

vi.mock('../../components/ServerChart.vue', async () => ({
  default: (await import('../../test-support/chartStub')).chartStub,
}))

vi.mock('../BacktestExampleGroup.vue', async () => {
  const { defineComponent, h } = await import('vue')

  return {
    default: defineComponent({
      props: ['title', 'samples', 'request'],
      setup: (props) => () =>
        h('div', {
          'data-testid': `group-${props.title}`,
          'data-count': String(props.samples.length),
        }),
    }),
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const request = { entityAnalysisModelId: 41, ruleType: 'Activation', ruleId: 5 } as BacktestRequest

const sample = (guid: string) => ({
  entityAnalysisModelInstanceEntryGuid: guid,
  entryKeyValue: guid,
  referenceDate: null,
  fired: true,
  positive: false,
  error: null,
})

function result(patch: Partial<BacktestResult> = {}): BacktestResult {
  return {
    valid: true,
    scanned: 1000,
    filteredOut: 100,
    filterErrors: 0,
    evaluated: 900,
    limitReached: false,
    earliestReferenceDate: '2026-01-01T00:00:00Z',
    latestReferenceDate: '2026-02-01T00:00:00Z',
    fired: 50,
    notFired: 850,
    runtimeErrors: 0,
    aborted: false,
    abortReason: null,
    classDefined: true,
    positives: 40,
    falsePositives: 10,
    falseNegatives: 5,
    trueNegatives: 845,
    truePositives: 40,
    durationMicroseconds: 1,
    tagsInSample: [{ name: 'risky', count: 3 }],
    truePositiveSamples: [sample('tp')],
    falsePositiveSamples: [],
    falseNegativeSamples: [sample('fn1'), sample('fn2')],
    errorSamples: [],
    errors: [],
    ...patch,
  }
}

async function mount(body: object | null, status = 200) {
  api = stubApi([
    [
      'GET',
      /^\/api\/EntityAnalysisModelBacktest\/7\/Result$/,
      () => ({ status, body: body ?? undefined }),
    ],
  ])
  harness = await mountWith(BacktestResultView, { instanceId: 7, request })
  await harness.settle()

  return harness
}

describe('BacktestResult', () => {
  it('reads the result of the backtest instance', async () => {
    await mount(result())

    expect(api!.calls.map((call) => call.path)).toEqual([
      '/api/EntityAnalysisModelBacktest/7/Result',
    ])
  })

  it('draws the funnel, confusion matrix, rates and tags charts from the result figures', async () => {
    await mount(result())

    const chart = (label: string) => harness!.byTestId(`chart-${label}`)!

    expect(chart('From archive to firing').dataset.url).toBe('/api/Chart/Backtest/Funnel')
    expect(chart('Confusion matrix').dataset.url).toBe('/api/Chart/Backtest/Confusion')
    expect(chart('Rates').dataset.url).toBe('/api/Chart/Backtest/Rates')
    expect(chart('Tags on the evaluated transactions').dataset.url).toBe('/api/Chart/Backtest/Tags')
    expect(JSON.parse(chart('Rates').dataset.body!)).toMatchObject({
      scanned: 1000,
      evaluated: 900,
      fired: 50,
      truePositives: 40,
      classDefined: true,
    })
  })

  it('leaves out the confusion matrix when no class is defined and the tags chart when there are no tags', async () => {
    await mount(result({ classDefined: false, tagsInSample: [] }))

    expect(harness!.byTestId('chart-Confusion matrix')).toBeNull()
    expect(harness!.byTestId('chart-Tags on the evaluated transactions')).toBeNull()
    expect(harness!.byTestId('chart-Rates')).not.toBeNull()
  })

  it('shows precision and recall as percentages', async () => {
    await mount(result())

    expect(harness!.byTestId('backtest-figures')!.textContent).toContain('80.0%')
    expect(harness!.byTestId('backtest-figures')!.textContent).toContain('88.9%')
  })

  it('says precision and recall are not available when nothing fired or was positive', async () => {
    await mount(result({ truePositives: 0, falsePositives: 0, falseNegatives: 0 }))

    expect(harness!.byTestId('backtest-figures')!.textContent).toContain('n/a')
  })

  it('explains what each rate means', async () => {
    await mount(result())

    expect(harness!.byTestId('backtest-rates-help')!.querySelectorAll('dt')).toHaveLength(6)
  })

  it('shows the range of reference dates the backtest read', async () => {
    await mount(result())

    expect(harness!.byTestId('backtest-range')!.querySelector('span')!.textContent).toContain('–')
  })

  it('says when the limit was reached, the backtest stopped early or there were errors', async () => {
    await mount(
      result({
        limitReached: true,
        aborted: true,
        abortReason: 'cancelled',
        runtimeErrors: 2,
        filterErrors: 1,
      }),
    )

    const text = harness!.byTestId('backtest-range')!.textContent!

    expect(text).toContain('Limit reached, older transactions not read.')
    expect(text).toContain('Stopped early: cancelled')
    expect(text).toContain('2 rule errors')
    expect(text).toContain('1 filter errors')
  })

  it('says nothing was evaluated and draws only the funnel when no transaction was evaluated', async () => {
    await mount(result({ evaluated: 0 }))

    expect(harness!.byTestId('backtest-nothing')!.textContent).toContain(
      'No transactions were evaluated',
    )
    expect(harness!.byTestId('chart-From archive to firing')).not.toBeNull()
    expect(harness!.byTestId('chart-Rates')).toBeNull()
    expect(harness!.byTestId('chart-Confusion matrix')).toBeNull()
  })

  it('groups the example transactions, leaving out the empty groups', async () => {
    await mount(result())

    expect(harness!.byTestId('group-True positives')!.dataset.count).toBe('1')
    expect(harness!.byTestId('group-False negatives')!.dataset.count).toBe('2')
    expect(harness!.byTestId('group-False positives')).toBeNull()
    expect(harness!.byTestId('group-Errors')).toBeNull()
  })

  it('says the result could not be loaded when the server refuses', async () => {
    await mount(null, 500)

    expect(harness!.byTestId('backtest-result')!.textContent).toContain(
      'The result could not be loaded.',
    )
  })
})
