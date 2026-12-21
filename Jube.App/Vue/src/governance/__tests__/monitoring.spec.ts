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

import { describe, expect, it } from 'vitest'
import {
  governancePath,
  offeredReviewDate,
  type DriftObservation,
  type InventoryRow,
  type SignalAnalysis,
  type SignalRow,
} from '../governanceApi'
import {
  activationRuleSource,
  defaultPeriod,
  driftStatus,
  latestDrift,
  monthsOf,
  periodOf,
  scoreSources,
  share,
  signalRows,
  tagField,
  totalsOf,
} from '../monitoring'

const signal = (over: Partial<SignalRow>): SignalRow => ({
  sourceId: 5,
  name: 'StructuringBroad',
  month: '',
  modelKindId: null,
  modelGuid: null,
  threshold: null,
  transactions: 1000,
  observed: 1000,
  fired: 40,
  held: 4,
  declined: 1,
  untagged: 20,
  tagCounts: [5, 15],
  ...over,
})

const analysis: SignalAnalysis = {
  days: 90,
  from: '2026-09-01T00:00:00Z',
  tags: ['ConfirmedFraud', 'CustomerVerified'],
  rows: [
    signal({ sourceId: 0, name: '', fired: 1000, held: 30, declined: 2, tagCounts: [9, 31] }),
    signal({ sourceId: 0, name: '', month: '2026-11', transactions: 600, observed: 600 }),
    signal({}),
    signal({ month: '2026-11', transactions: 600, observed: 600, fired: 25, tagCounts: [3, 9] }),
    signal({ month: '2026-10', transactions: 400, observed: 400, fired: 15, tagCounts: [2, 6] }),
    signal({
      sourceId: 1,
      name: 'FraudScore',
      modelKindId: 2,
      modelGuid: 'e1',
      threshold: 0.5,
      observed: 300,
      fired: 60,
      tagCounts: [30, 4],
    }),
  ],
}

const observation: DriftObservation = {
  sourceId: 5,
  scoreName: 'StructuringBroad',
  observedDate: '2026-11-02T00:00:00Z',
  modelGuid: null,
  psi: 0.08,
  statusId: 1,
  fixedPsi: 0.12,
  fixedStatusId: 2,
}

const scoring: InventoryRow = {
  kindId: 2,
  modelGuid: 'e1',
  name: 'FraudScore',
  recorded: true,
  ownerUser: 'a',
  riskTierId: 2,
  nextReviewDate: null,
  reviewStatusId: 3,
  parentModelGuid: 'm1',
}

describe('model signal monitoring', () => {
  it('shapes a rule as fired against all transactions with one field per tag', () => {
    const [rule] = signalRows(analysis, [activationRuleSource], [observation], [])

    expect(rule).toMatchObject({
      key: '5:StructuringBroad',
      fired: 40,
      rate: 0.04,
      untagged: 20,
      driftStatusId: 2,
      reviewStatusId: null,
    })
    expect(rule![tagField(0)]).toBe(5)
    expect(rule![tagField(1)]).toBe(15)
  })

  it('shapes a score as breached against the transactions that carry it, with its review status', () => {
    const [score] = signalRows(analysis, scoreSources, [observation], [scoring])

    expect(score).toMatchObject({
      key: '1:FraudScore',
      threshold: 0.5,
      observed: 300,
      fired: 60,
      rate: 0.2,
      driftStatusId: null,
      reviewStatusId: 3,
    })
  })

  it('keeps only the latest drift check of a signal and takes the worse of its two baselines', () => {
    const latest = latestDrift([
      { ...observation, observedDate: '2026-10-01T00:00:00Z', statusId: 3 },
      observation,
    ])

    expect(latest.get('5:StructuringBroad')).toBe(observation)
    expect(driftStatus(observation)).toBe(2)
    expect(driftStatus(undefined)).toBeNull()
  })

  it('reads the months of a signal and the totals of the model', () => {
    expect(monthsOf(analysis, 5, 'StructuringBroad').map((row) => row.month)).toEqual([
      '2026-11',
      '2026-10',
    ])
    expect(totalsOf(analysis)).toMatchObject({ transactions: 1000, held: 30, tagCounts: [9, 31] })
    expect(share(5, 0)).toBeNull()
  })

  it('falls back to the default period for a period it does not offer', () => {
    expect(periodOf('365')).toBe(365)
    expect(periodOf('12')).toBe(defaultPeriod)
  })

  it('offers 6, 12 and 24 months by model risk tier', () => {
    const today = new Date('2026-08-31T10:00:00Z')

    expect(offeredReviewDate(3, today)).toBe('2027-02-28')
    expect(offeredReviewDate(2, today)).toBe('2027-08-31')
    expect(offeredReviewDate(1, today)).toBe('2028-08-31')
    expect(governancePath(7)).toBe('EntityAnalysisModel:7,~governance')
  })
})
