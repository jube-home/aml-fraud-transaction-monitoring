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
import { setApiLanguage } from '../language'
import { queryKeys, typeModelFamily } from '../queryKeys'

afterEach(() => {
  setApiLanguage('en')
})

describe('queryKeys', () => {
  it('builds a key from the area and the identifiers it was given, in order', () => {
    expect(queryKeys.formRecord('Widget', 7)).toEqual(['service', 'Widget', 'record', 7])
    expect(queryKeys.valueGrid('/api/Grid', 3)).toEqual(['valueGrid', '/api/Grid', 3])
    expect(queryKeys.approvalCompare('/api/Rule', 4, 9)).toEqual([
      'approval',
      '/api/Rule',
      'compare',
      4,
      9,
    ])
  })

  it('uses zero as the parent of a record list that has none', () => {
    expect(queryKeys.formRecords('Widget', undefined)).toEqual(['service', 'Widget', 'records', 0])
    expect(queryKeys.formRecords('Widget', 'abc')).toEqual(['service', 'Widget', 'records', 'abc'])
  })

  it('falls back to the tenant when an integrity schedule has no model', () => {
    expect(queryKeys.integritySchedule()).toEqual(['integrity', 'schedule', 'tenant'])
    expect(queryKeys.integritySchedule(12)).toEqual(['integrity', 'schedule', 12])
  })

  it('replaces missing graph edge dates with empty strings', () => {
    expect(queryKeys.graphEdgeTransactions(5, undefined, undefined)).toEqual([
      'graph',
      'edgeTransactions',
      5,
      '',
      '',
    ])
    expect(queryKeys.graphEdgeTransactions(5, '2026-01-01', '2026-02-01')).toEqual([
      'graph',
      'edgeTransactions',
      5,
      '2026-01-01',
      '2026-02-01',
    ])
  })

  it('defaults the visualisation card context to zero and spreads extra exhaustive parts', () => {
    expect(queryKeys.visualisationCard(1, { a: 1 }, 2)).toEqual([
      'visualisation',
      'card',
      1,
      { a: 1 },
      2,
      0,
      'en',
    ])
    expect(queryKeys.exhaustive(3, 'rows', 'x', 4)).toEqual(['exhaustive', 3, 'rows', 'x', 4])
  })

  it('includes the api language in keys whose content is translated', () => {
    setApiLanguage('fr')

    expect(queryKeys.formModels()).toEqual(['typeModel', 'form', 'fr'])
    expect(queryKeys.gridModel('Widget')).toEqual(['typeModel', 'grid', 'Widget', 'fr'])
    expect(queryKeys.graphNode(8)).toEqual(['graph', 'node', 8, 'fr'])
  })

  it('puts the form and grid model keys under the one type model family', () => {
    expect(typeModelFamily).toBe('typeModel')
    expect(queryKeys.formModels()[0]).toBe(typeModelFamily)
    expect(queryKeys.gridModel('Widget')[0]).toBe(typeModelFamily)
  })

  it('keys a form lookup by its source alone', () => {
    expect(queryKeys.formLookup('Widget')).toEqual(['lookup', 'Widget'])
  })

  it('leaves language out of keys whose content is not translated', () => {
    setApiLanguage('fr')

    expect(queryKeys.tenants()).toEqual(['tenants'])
    expect(queryKeys.me()).toEqual(['me'])
    expect(queryKeys.apiKeys(6)).toEqual(['service', 'UserRegistryApiKey', 6])
  })

  it('gives different keys for different mappings so a changed mapping refetches', () => {
    const a = queryKeys.datasourceIntrospect(1, 'select 1', 2, [], 't')
    const b = queryKeys.datasourceIntrospect(
      1,
      'select 1',
      2,
      [{ name: 'x' }] as unknown as Parameters<typeof queryKeys.datasourceIntrospect>[3],
      't',
    )

    expect(JSON.stringify(a)).not.toEqual(JSON.stringify(b))
  })
})
