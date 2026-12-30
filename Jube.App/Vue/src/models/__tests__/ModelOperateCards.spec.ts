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

  it('offers the test request to a user who holds only that permission, and opens it', async () => {
    server()
    harness = await mountWith(
      ModelOperateCards,
      {
        ...base,
        canSample: false,
        canIntegrity: false,
        canAnalytics: false,
        canTestRequest: true,
      },
      ['operate'],
    )

    expect(harness.byTestId('hub-test-request')).not.toBeNull()
    expect(harness.byTestId('hub-sample')).toBeNull()

    harness.byTestId('hub-open-test-request')!.click()

    expect(harness.mounted.emitted.operate).toEqual([['test-request']])
  })

  it('leaves the test request out without the permission and on the pipeline cards', async () => {
    server()
    harness = await mountWith(ModelOperateCards, base)

    expect(harness.byTestId('hub-test-request')).toBeNull()

    harness.unmount()
    harness = await mountWith(ModelOperateCards, { ...base, canTestRequest: true, pipeline: true })

    expect(harness.byTestId('hub-test-request')).toBeNull()
  })

  it('offers approvals required only to a user who may edit the model', async () => {
    server()
    harness = await mountWith(ModelOperateCards, base)

    expect(harness.byTestId('hub-approvals')).toBeNull()

    harness.unmount()
    harness = await mountWith(ModelOperateCards, { ...base, canApprovals: true }, ['operate'])

    expect(harness.byTestId('hub-approvals')!.textContent).toContain('Approvals required')

    harness.byTestId('hub-open-approvals')!.click()

    expect(harness.mounted.emitted.operate).toEqual([['approvals']])
  })

  it('never offers approvals required on the pipeline cards', async () => {
    server()
    harness = await mountWith(ModelOperateCards, { ...base, canApprovals: true, pipeline: true })

    expect(harness.byTestId('hub-approvals')).toBeNull()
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

  it('counts the live analytics instances of this model and of no model, and says how many are active', async () => {
    server(report(0, 0), [
      instance({ id: 1 }),
      instance({ id: 2, entityAnalysisModelId: null, active: false }),
      instance({ id: 3, entityAnalysisModelId: 99 }),
      instance({ id: 4, deletedUser: 'ada' }),
    ])
    harness = await mountWith(ModelOperateCards, { ...base, pipeline: true }, ['operate'])
    await harness.settle()

    expect(harness.byTestId('hub-total-analytics')!.textContent).toBe('2')
    expect(harness.byTestId('hub-open-analytics')!.textContent).toContain('1 active')
    expect(harness.byTestId('hub-pill-analytics')).toBeNull()

    harness.byTestId('hub-open-analytics')!.click()

    expect(harness.mounted.emitted.operate).toEqual([['analytics']])
  })

  describe('Archive Keys tile', () => {
    const modelGuid = '0b000000-0000-4000-8000-000000000001'

    const summary = (patch: object) => ({
      entityAnalysisModelGuid: modelGuid,
      entityAnalysisModelName: 'Payments',
      total: 5,
      awaitingSynchronisation: 0,
      pending: 0,
      running: 0,
      indexed: 5,
      failed: 0,
      retired: 0,
      indexing: 0,
      fields: [],
      ...patch,
    })

    function serverWith(body: object, status = 200) {
      api = stubApi([
        [
          'GET',
          /^\/api\/EntityAnalysisModelIntegrity\/41$/,
          () => ({ status: 200, body: report(0, 0) }),
        ],
        ['GET', /^\/api\/ArchiveKeyReindex\/ByModel\//, () => ({ status, body })],
      ])
    }

    it('does not ask without a model guid', async () => {
      serverWith(summary({}))
      harness = await mountWith(ModelOperateCards, base)
      await harness.settle()

      expect(harness.byTestId('hub-archive-keys')).toBeNull()
      expect(api!.calls.map((call) => call.path).join()).not.toContain('ArchiveKeyReindex')
    })

    it('counts the fields and says how many have their history written, with an all-written pill', async () => {
      serverWith(summary({ total: 5, indexed: 4, indexing: 0, failed: 0 }))
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid })
      await harness.settle()

      expect(api!.calls.map((call) => call.path)).toContain(
        `/api/ArchiveKeyReindex/ByModel/${modelGuid}`,
      )
      expect(harness.byTestId('hub-total-archive-keys')!.textContent).toBe('5')
      expect(harness.byTestId('hub-archive-keys')!.textContent).toContain('4 of 5 with history')
      expect(harness.byTestId('hub-pill-archive-keys')!.textContent).toBe('All written')
    })

    it('pills the fields in progress and then the failed ones, which win', async () => {
      serverWith(summary({ indexed: 2, indexing: 3 }))
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid })
      await harness.settle()

      expect(harness.byTestId('hub-pill-archive-keys')!.textContent).toBe('3 in progress')
      harness.unmount()

      serverWith(summary({ indexed: 1, indexing: 3, failed: 1 }))
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid })
      await harness.settle()

      expect(harness.byTestId('hub-pill-archive-keys')!.textContent).toBe('1 failed')
    })

    it('leaves the tile out when the model has no field that writes keys, or the request fails', async () => {
      serverWith(summary({ total: 0, indexed: 0 }))
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid })
      await harness.settle()

      expect(harness.byTestId('hub-archive-keys')).toBeNull()
      harness.unmount()

      serverWith({}, 403)
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid })
      await harness.settle()

      expect(harness.byTestId('hub-archive-keys')).toBeNull()
    })

    it('opens the Administration page for a landlord and is only a readout for anyone else', async () => {
      serverWith(summary({}))
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid, landlord: true }, [
        'archiveKeys',
      ])
      await harness.settle()

      harness.byTestId('hub-open-archive-keys')!.click()

      expect(harness.mounted.emitted.archiveKeys).toEqual([[modelGuid]])
      harness.unmount()

      serverWith(summary({}))
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid })
      await harness.settle()

      expect(harness.byTestId('hub-archive-keys')).not.toBeNull()
      expect(harness.byTestId('hub-open-archive-keys')).toBeNull()
    })

    it('does not draw the tile on the pipeline side', async () => {
      serverWith(summary({}))
      harness = await mountWith(ModelOperateCards, { ...base, modelGuid, pipeline: true })
      await harness.settle()

      expect(harness.byTestId('hub-archive-keys')).toBeNull()
    })
  })
})
