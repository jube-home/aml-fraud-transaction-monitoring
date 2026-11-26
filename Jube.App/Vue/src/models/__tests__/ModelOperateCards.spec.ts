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
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import ModelOperateCards from '../ModelOperateCards.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const report = (errors: number, warnings: number) => ({
  entityAnalysisModelId: 41,
  modelName: 'Fraud',
  checkedDate: '2026-03-01T00:00:00Z',
  engineSource: 'engine',
  errors,
  warnings,
  infos: 0,
  checks: [],
})

const instance = (patch: object) => ({
  id: 1,
  active: true,
  deletedUser: null,
  entityAnalysisModelId: 41,
  ...patch,
})

function server(integrity = report(0, 0), instances: object[] = []) {
  api = stubApi([
    ['GET', /^\/api\/EntityAnalysisModelIntegrity\/41$/, () => ({ status: 200, body: integrity })],
    ['GET', /^\/api\/AskJoobyAnalyticsInstance/, () => ({ status: 200, body: instances })],
  ])
}

const base = { modelId: 41, canSample: true, canIntegrity: true, canAnalytics: true }

describe('ModelOperateCards', () => {
  it('offers sample and integrity for an ordinary model, and not analytics', async () => {
    server()
    harness = await mountWith(ModelOperateCards, base)

    expect(harness.byTestId('hub-sample')).not.toBeNull()
    expect(harness.byTestId('hub-integrity')).not.toBeNull()
    expect(harness.byTestId('hub-analytics')).toBeNull()
  })

  it('offers only analytics for a pipeline model', async () => {
    server()
    harness = await mountWith(ModelOperateCards, { ...base, pipeline: true })

    expect(harness.byTestId('hub-analytics')).not.toBeNull()
    expect(harness.byTestId('hub-sample')).toBeNull()
    expect(harness.byTestId('hub-integrity')).toBeNull()
  })

  it('draws analytics between the exhaustive and HTTP adaptations, where the engine runs it', async () => {
    server()
    harness = await mountWith(ModelOperateCards, { ...base, pipeline: true })

    expect((harness.byTestId('hub-analytics') as HTMLElement).style.order).toBe('135')
  })

  it('leaves out each card the user may not use', async () => {
    server()
    harness = await mountWith(ModelOperateCards, { ...base, canSample: false, canIntegrity: false })

    expect(harness.byTestId('hub-sample')).toBeNull()
    expect(harness.byTestId('hub-integrity')).toBeNull()
    expect(api!.calls.map((call) => call.path)).not.toContain(
      '/api/EntityAnalysisModelIntegrity/41',
    )
  })

  it.each([
    [report(2, 1), 'Not sound'],
    [report(0, 3), 'Sound, with warnings'],
    [report(0, 0), 'Sound'],
  ])('pills the integrity card with the verdict of the report', async (found, verdict) => {
    server(found)
    harness = await mountWith(ModelOperateCards, base)
    await harness.settle()

    expect(harness.byTestId('hub-pill-integrity')!.textContent).toBe(verdict)
  })

  it('asks the parent to operate on sample or integrity when the card is opened', async () => {
    server()
    harness = await mountWith(ModelOperateCards, base, ['operate'])

    harness.byTestId('hub-open-sample')!.click()
    harness.byTestId('hub-open-integrity')!.click()

    expect(harness.mounted.emitted.operate).toEqual([['sample'], ['integrity']])
  })

  it('counts the live analytics instances of this model and of no model, pilling it active when one is', async () => {
    server(report(0, 0), [
      instance({ id: 1 }),
      instance({ id: 2, entityAnalysisModelId: null, active: false }),
      instance({ id: 3, entityAnalysisModelId: 99 }),
      instance({ id: 4, deletedUser: 'ada' }),
    ])
    harness = await mountWith(ModelOperateCards, { ...base, pipeline: true }, ['operate'])
    await harness.settle()

    expect(harness.byTestId('hub-total-analytics')!.textContent).toBe('2')
    expect(harness.byTestId('hub-pill-analytics')!.textContent).toBe('Active')

    harness.byTestId('hub-open-analytics')!.click()

    expect(harness.mounted.emitted.operate).toEqual([['analytics']])
  })
})
