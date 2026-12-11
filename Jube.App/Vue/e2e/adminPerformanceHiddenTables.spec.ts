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

import AxeBuilder from '@axe-core/playwright'
import { expect, type Page, type Route } from '@playwright/test'
import { test } from './fixtures'
import { setTheme, settleAnimations } from './support'

const me = {
  userName: 'root',
  landlord: true,
  permissions: [],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

type Column = {
  field: string
  title: string
  type: string
  format: string
  order: number
  unit: string | null
}

type Grid = {
  area: string
  family: 'Engine' | 'RESP'
  title: string
  searchLabel: string
  columns: Column[]
  row: Record<string, string | number>
  marker: [string, string]
  intcol: string
  unitcol: Column | null
}

const grids: Grid[] = [
  {
    area: 'BackgroundQueuePerformanceCounter',
    family: 'Engine',
    title: 'Background queue performance counter',
    searchLabel: 'Queue or instance contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'queue',
        title: 'Queue',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'instance',
        title: 'Instance',
        type: 'string',
        format: 'default',
        order: 30,
        unit: null,
      },
      {
        field: 'depth',
        title: 'Depth',
        type: 'integer',
        format: 'integer',
        order: 40,
        unit: null,
      },
      {
        field: 'maximumDepth',
        title: 'Max depth',
        type: 'integer',
        format: 'integer',
        order: 50,
        unit: null,
      },
      {
        field: 'enqueued',
        title: 'Enqueued',
        type: 'integer',
        format: 'integer',
        order: 60,
        unit: null,
      },
      {
        field: 'dequeued',
        title: 'Dequeued',
        type: 'integer',
        format: 'integer',
        order: 70,
        unit: null,
      },
      {
        field: 'dropped',
        title: 'Dropped',
        type: 'integer',
        format: 'integer',
        order: 80,
        unit: null,
      },
      {
        field: 'oldestMilliseconds',
        title: 'Oldest waiting',
        type: 'integer',
        format: 'integer',
        order: 90,
        unit: 'ms',
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      queue: 'zz-Backgr-queue',
      instance: 'zz-Backgr-instance',
      depth: 4321,
      maximumDepth: 4321,
      enqueued: 4321,
      dequeued: 4321,
      dropped: 4321,
      oldestMilliseconds: 4321,
    },
    marker: ['queue', 'zz-Backgr-queue'],
    intcol: 'depth',
    unitcol: {
      field: 'oldestMilliseconds',
      title: 'Oldest waiting',
      type: 'integer',
      format: 'integer',
      order: 90,
      unit: 'ms',
    },
  },
  {
    area: 'CachePayloadRemovalBatch',
    family: 'RESP',
    title: 'Cache payload removal batch',
    searchLabel: 'Model name or identifier contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'modelName',
        title: 'Entity Analysis Model',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'referenceDate',
        title: 'Reference date',
        type: 'datetime',
        format: 'dateTime',
        order: 30,
        unit: null,
      },
      {
        field: 'expiredSortedSetCount',
        title: 'Expired entries',
        type: 'integer',
        format: 'integer',
        order: 40,
        unit: null,
      },
      {
        field: 'firstExpiredSortedSetReferenceDate',
        title: 'Oldest expired',
        type: 'datetime',
        format: 'dateTime',
        order: 50,
        unit: null,
      },
      {
        field: 'lastExpiredSortedSetReferenceDate',
        title: 'Newest expired',
        type: 'datetime',
        format: 'dateTime',
        order: 60,
        unit: null,
      },
      {
        field: 'finishedDate',
        title: 'Finished',
        type: 'datetime',
        format: 'dateTime',
        order: 70,
        unit: null,
      },
      {
        field: 'durationMilliseconds',
        title: 'Duration',
        type: 'integer',
        format: 'integer',
        order: 80,
        unit: 'ms',
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      modelName: 'zz-CacheP-modelName',
      referenceDate: '2026-11-22T10:00:00Z',
      expiredSortedSetCount: 4321,
      firstExpiredSortedSetReferenceDate: '2026-11-22T10:00:00Z',
      lastExpiredSortedSetReferenceDate: '2026-11-22T10:00:00Z',
      finishedDate: '2026-11-22T10:00:00Z',
      durationMilliseconds: 4321,
    },
    marker: ['modelName', 'zz-CacheP-modelName'],
    intcol: 'expiredSortedSetCount',
    unitcol: {
      field: 'durationMilliseconds',
      title: 'Duration',
      type: 'integer',
      format: 'integer',
      order: 80,
      unit: 'ms',
    },
  },
  {
    area: 'CachePayloadLatestRemovalBatch',
    family: 'RESP',
    title: 'Cache payload latest removal batch',
    searchLabel: 'Model name, key or identifier contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'modelName',
        title: 'Entity Analysis Model',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'key',
        title: 'Latest count',
        type: 'string',
        format: 'default',
        order: 30,
        unit: null,
      },
      {
        field: 'referenceDate',
        title: 'Reference date',
        type: 'datetime',
        format: 'dateTime',
        order: 40,
        unit: null,
      },
      {
        field: 'expiredSortedSetCount',
        title: 'Expired entries',
        type: 'integer',
        format: 'integer',
        order: 50,
        unit: null,
      },
      {
        field: 'firstExpiredSortedSetReferenceDate',
        title: 'Oldest expired',
        type: 'datetime',
        format: 'dateTime',
        order: 60,
        unit: null,
      },
      {
        field: 'lastExpiredSortedSetReferenceDate',
        title: 'Newest expired',
        type: 'datetime',
        format: 'dateTime',
        order: 70,
        unit: null,
      },
      {
        field: 'finishedDate',
        title: 'Finished',
        type: 'datetime',
        format: 'dateTime',
        order: 80,
        unit: null,
      },
      {
        field: 'durationMilliseconds',
        title: 'Duration',
        type: 'integer',
        format: 'integer',
        order: 90,
        unit: 'ms',
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      modelName: 'zz-CacheP-modelName',
      key: 'zz-CacheP-key',
      referenceDate: '2026-11-22T10:00:00Z',
      expiredSortedSetCount: 4321,
      firstExpiredSortedSetReferenceDate: '2026-11-22T10:00:00Z',
      lastExpiredSortedSetReferenceDate: '2026-11-22T10:00:00Z',
      finishedDate: '2026-11-22T10:00:00Z',
      durationMilliseconds: 4321,
    },
    marker: ['modelName', 'zz-CacheP-modelName'],
    intcol: 'expiredSortedSetCount',
    unitcol: {
      field: 'durationMilliseconds',
      title: 'Duration',
      type: 'integer',
      format: 'integer',
      order: 90,
      unit: 'ms',
    },
  },
  {
    area: 'CacheTtlCounterEntryRemovalBatch',
    family: 'RESP',
    title: 'Cache TTL counter entry removal batch',
    searchLabel: 'Counter, model or identifier contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'counterName',
        title: 'TTL counter',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'modelName',
        title: 'Entity Analysis Model',
        type: 'string',
        format: 'default',
        order: 30,
        unit: null,
      },
      {
        field: 'referenceDate',
        title: 'Reference date',
        type: 'datetime',
        format: 'dateTime',
        order: 40,
        unit: null,
      },
      {
        field: 'expiredHashSetCount',
        title: 'Expired entries',
        type: 'integer',
        format: 'integer',
        order: 50,
        unit: null,
      },
      {
        field: 'firstExpiredHashSetReferenceDate',
        title: 'Oldest expired',
        type: 'datetime',
        format: 'dateTime',
        order: 60,
        unit: null,
      },
      {
        field: 'lastExpiredHashSetReferenceDate',
        title: 'Newest expired',
        type: 'datetime',
        format: 'dateTime',
        order: 70,
        unit: null,
      },
      {
        field: 'finishedDate',
        title: 'Finished',
        type: 'datetime',
        format: 'dateTime',
        order: 80,
        unit: null,
      },
      {
        field: 'durationMilliseconds',
        title: 'Duration',
        type: 'integer',
        format: 'integer',
        order: 90,
        unit: 'ms',
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      counterName: 'zz-CacheT-counterName',
      modelName: 'zz-CacheT-modelName',
      referenceDate: '2026-11-22T10:00:00Z',
      expiredHashSetCount: 4321,
      firstExpiredHashSetReferenceDate: '2026-11-22T10:00:00Z',
      lastExpiredHashSetReferenceDate: '2026-11-22T10:00:00Z',
      finishedDate: '2026-11-22T10:00:00Z',
      durationMilliseconds: 4321,
    },
    marker: ['counterName', 'zz-CacheT-counterName'],
    intcol: 'expiredHashSetCount',
    unitcol: {
      field: 'durationMilliseconds',
      title: 'Duration',
      type: 'integer',
      format: 'integer',
      order: 90,
      unit: 'ms',
    },
  },
  {
    area: 'LocalCacheInstanceKey',
    family: 'RESP',
    title: 'Local cache key counter',
    searchLabel: 'Instance or key contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'instance',
        title: 'Instance',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'key',
        title: 'Key',
        type: 'string',
        format: 'default',
        order: 30,
        unit: null,
      },
      {
        field: 'requests',
        title: 'Requests',
        type: 'integer',
        format: 'integer',
        order: 40,
        unit: null,
      },
      {
        field: 'misses',
        title: 'Misses',
        type: 'integer',
        format: 'integer',
        order: 50,
        unit: null,
      },
      {
        field: 'unpackResponseTime',
        title: 'Unpack',
        type: 'integer',
        format: 'integer',
        order: 60,
        unit: 'µs',
      },
      {
        field: 'hashSetSubscriptions',
        title: 'Hash-set subscriptions',
        type: 'integer',
        format: 'integer',
        order: 70,
        unit: null,
      },
      {
        field: 'hashRemove',
        title: 'Hash removes',
        type: 'integer',
        format: 'integer',
        order: 80,
        unit: null,
      },
      {
        field: 'hashRemoveMiss',
        title: 'Hash remove misses',
        type: 'integer',
        format: 'integer',
        order: 90,
        unit: null,
      },
      {
        field: 'hashRemoveSubscription',
        title: 'Hash remove subscriptions',
        type: 'integer',
        format: 'integer',
        order: 100,
        unit: null,
      },
      {
        field: 'hashRemoveSubscriptionMiss',
        title: 'Hash remove subscription misses',
        type: 'integer',
        format: 'integer',
        order: 110,
        unit: null,
      },
      {
        field: 'dualMiss',
        title: 'Dual misses',
        type: 'integer',
        format: 'integer',
        order: 120,
        unit: null,
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      instance: 'zz-LocalC-instance',
      key: 'zz-LocalC-key',
      requests: 4321,
      misses: 4321,
      unpackResponseTime: 4321,
      hashSetSubscriptions: 4321,
      hashRemove: 4321,
      hashRemoveMiss: 4321,
      hashRemoveSubscription: 4321,
      hashRemoveSubscriptionMiss: 4321,
      dualMiss: 4321,
    },
    marker: ['instance', 'zz-LocalC-instance'],
    intcol: 'requests',
    unitcol: {
      field: 'unpackResponseTime',
      title: 'Unpack',
      type: 'integer',
      format: 'integer',
      order: 60,
      unit: 'µs',
    },
  },
  {
    area: 'LocalCacheInstanceLru',
    family: 'RESP',
    title: 'Local cache LRU counter',
    searchLabel: 'Instance contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'instance',
        title: 'Instance',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'bytes',
        title: 'Size',
        type: 'integer',
        format: 'integer',
        order: 30,
        unit: 'B',
      },
      {
        field: 'count',
        title: 'Entries',
        type: 'integer',
        format: 'integer',
        order: 40,
        unit: null,
      },
      {
        field: 'requestBytes',
        title: 'Requested',
        type: 'integer',
        format: 'integer',
        order: 50,
        unit: 'B',
      },
      {
        field: 'requestCount',
        title: 'Requests',
        type: 'integer',
        format: 'integer',
        order: 60,
        unit: null,
      },
      {
        field: 'addBytes',
        title: 'Added',
        type: 'integer',
        format: 'integer',
        order: 70,
        unit: 'B',
      },
      {
        field: 'addCount',
        title: 'Adds',
        type: 'integer',
        format: 'integer',
        order: 80,
        unit: null,
      },
      {
        field: 'removeBytes',
        title: 'Removed',
        type: 'integer',
        format: 'integer',
        order: 90,
        unit: 'B',
      },
      {
        field: 'removeCount',
        title: 'Removes',
        type: 'integer',
        format: 'integer',
        order: 100,
        unit: null,
      },
      {
        field: 'evictionBytes',
        title: 'Evicted',
        type: 'integer',
        format: 'integer',
        order: 110,
        unit: 'B',
      },
      {
        field: 'evictionCount',
        title: 'Evictions',
        type: 'integer',
        format: 'integer',
        order: 120,
        unit: null,
      },
      {
        field: 'updateBytes',
        title: 'Updated',
        type: 'integer',
        format: 'integer',
        order: 130,
        unit: 'B',
      },
      {
        field: 'updateCount',
        title: 'Updates',
        type: 'integer',
        format: 'integer',
        order: 140,
        unit: null,
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      instance: 'zz-LocalC-instance',
      bytes: 4321,
      count: 4321,
      requestBytes: 4321,
      requestCount: 4321,
      addBytes: 4321,
      addCount: 4321,
      removeBytes: 4321,
      removeCount: 4321,
      evictionBytes: 4321,
      evictionCount: 4321,
      updateBytes: 4321,
      updateCount: 4321,
    },
    marker: ['instance', 'zz-LocalC-instance'],
    intcol: 'bytes',
    unitcol: {
      field: 'bytes',
      title: 'Size',
      type: 'integer',
      format: 'integer',
      order: 30,
      unit: 'B',
    },
  },
  {
    area: 'HashCacheAssemblyInstanceJournal',
    family: 'RESP',
    title: 'Hash cache assembly journal',
    searchLabel: 'Instance contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'instance',
        title: 'Instance',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'count',
        title: 'Assemblies',
        type: 'integer',
        format: 'integer',
        order: 30,
        unit: null,
      },
      {
        field: 'bytes',
        title: 'Size',
        type: 'integer',
        format: 'integer',
        order: 40,
        unit: 'B',
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      instance: 'zz-HashCa-instance',
      count: 4321,
      bytes: 4321,
    },
    marker: ['instance', 'zz-HashCa-instance'],
    intcol: 'count',
    unitcol: {
      field: 'bytes',
      title: 'Size',
      type: 'integer',
      format: 'integer',
      order: 40,
      unit: 'B',
    },
  },
  {
    area: 'VisualisationRegistryDatasourceExecutionLog',
    family: 'Engine',
    title: 'Dashboard datasource execution log',
    searchLabel: 'Datasource, dashboard or user contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'datasourceName',
        title: 'Datasource',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'dashboardName',
        title: 'Dashboard',
        type: 'string',
        format: 'default',
        order: 30,
        unit: null,
      },
      {
        field: 'createdUser',
        title: 'User',
        type: 'string',
        format: 'default',
        order: 40,
        unit: null,
      },
      {
        field: 'outcome',
        title: 'Outcome',
        type: 'string',
        format: 'default',
        order: 50,
        unit: null,
      },
      {
        field: 'records',
        title: 'Records',
        type: 'integer',
        format: 'integer',
        order: 60,
        unit: null,
      },
      {
        field: 'responseTime',
        title: 'Duration',
        type: 'integer',
        format: 'integer',
        order: 70,
        unit: 'ms',
      },
      {
        field: 'error',
        title: 'Error',
        type: 'string',
        format: 'default',
        order: 80,
        unit: null,
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      datasourceName: 'zz-Visual-datasourceName',
      dashboardName: 'zz-Visual-dashboardName',
      createdUser: 'zz-Visual-createdUser',
      outcome: 'zz-Visual-outcome',
      records: 4321,
      responseTime: 4321,
      error: 'zz-Visual-error',
    },
    marker: ['datasourceName', 'zz-Visual-datasourceName'],
    intcol: 'records',
    unitcol: {
      field: 'responseTime',
      title: 'Duration',
      type: 'integer',
      format: 'integer',
      order: 70,
      unit: 'ms',
    },
  },
  {
    area: 'DynamicSqlQueryLog',
    family: 'Engine',
    title: 'Ask Jooby SQL query log',
    searchLabel: 'User contains',
    columns: [
      {
        field: 'createdDate',
        title: 'Created date',
        type: 'datetime',
        format: 'dateTime',
        order: 10,
        unit: null,
      },
      {
        field: 'createdUser',
        title: 'User',
        type: 'string',
        format: 'default',
        order: 20,
        unit: null,
      },
      {
        field: 'outcome',
        title: 'Outcome',
        type: 'string',
        format: 'default',
        order: 30,
        unit: null,
      },
      {
        field: 'rowCount',
        title: 'Rows',
        type: 'integer',
        format: 'integer',
        order: 40,
        unit: null,
      },
      {
        field: 'durationMs',
        title: 'Duration',
        type: 'integer',
        format: 'integer',
        order: 50,
        unit: 'ms',
      },
    ],
    row: {
      createdDate: '2026-11-22T10:00:00Z',
      createdUser: 'zz-Dynami-createdUser',
      outcome: 'zz-Dynami-outcome',
      rowCount: 4321,
      durationMs: 4321,
    },
    marker: ['createdUser', 'zz-Dynami-createdUser'],
    intcol: 'rowCount',
    unitcol: {
      field: 'durationMs',
      title: 'Duration',
      type: 'integer',
      format: 'integer',
      order: 50,
      unit: 'ms',
    },
  },
]

const queueBalance = {
  area: 'EntityAnalysisAsynchronousQueueBalance',
  endpoint: '/api/EntityAnalysisAsynchronousQueueBalance',
  title: 'Entity analysis asynchronous queue balance',
  snapshot: false,
  sortField: 'createdDate',
  sortDirection: 'desc',
  take: 2000,
  timeField: 'createdDate',
  windowMinutes: 60,
  search: null,
  filters: [],
  columns: [
    model('instance', 'Instance', 'string', 'default', 10),
    model('createdDate', 'Created date', 'datetime', 'dateTime', 20),
    model('asynchronousInvoke', 'Asynchronous Invoke', 'integer', 'integer', 65),
    model('callback', 'Callback', 'integer', 'integer', 70),
    model('implicitAsyncOverdue', 'Implicit Async Overdue', 'integer', 'integer', 75),
  ],
}

const queueBalanceRows = [
  {
    instance: 'node-a',
    createdDate: '2026-11-22T10:00:00Z',
    asynchronousInvoke: 17,
    callback: 4,
    implicitAsyncOverdue: 9,
  },
]

function model(
  field: string,
  title: string,
  type: string,
  format: string,
  order: number,
  unit: string | null = null,
) {
  return {
    field,
    title,
    description: '',
    type,
    format,
    unit,
    order,
    sortable: true,
    hidden: false,
    numerator: null,
    denominator: null,
  }
}

function gridModel(grid: Grid) {
  return {
    area: grid.area,
    endpoint: `/api/${grid.area}`,
    title: grid.title,
    snapshot: false,
    sortField: 'createdDate',
    sortDirection: 'desc',
    take: 2000,
    timeField: 'createdDate',
    windowMinutes: 60,
    search: { param: 'search', label: grid.searchLabel, kind: 'text', options: [] },
    filters: [],
    columns: grid.columns.map((c) => model(c.field, c.title, c.type, c.format, c.order, c.unit)),
  }
}

type Mode = 'rows' | 'empty' | 'error'

async function stub(page: Page, mode: Mode = 'rows', landlord = true) {
  const requests: string[] = []

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...me, landlord } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/GridModel', (route) =>
    route.fulfill({
      json: [...grids.map((g) => g.area), 'EntityAnalysisAsynchronousQueueBalance'],
    }),
  )

  const respond = (rows: unknown[]) => (route: Route) => {
    requests.push(route.request().url())

    if (mode === 'error') return route.fulfill({ status: 500, json: {} })

    const list = mode === 'empty' ? [] : rows

    return route.fulfill({
      json: { rows: list, total: list.length, statistics: { columns: {} } },
    })
  }

  for (const grid of grids) {
    await page.route(`**/api/GridModel/${grid.area}`, (route) =>
      route.fulfill({ json: gridModel(grid) }),
    )
    await page.route(`**/api/${grid.area}?**`, respond([grid.row]))
  }

  await page.route('**/api/GridModel/EntityAnalysisAsynchronousQueueBalance', (route) =>
    route.fulfill({ json: queueBalance }),
  )
  await page.route('**/api/EntityAnalysisAsynchronousQueueBalance?**', respond(queueBalanceRows))

  return requests
}

function headerPattern(column: Column): RegExp {
  const label = column.unit ? `${column.title} (${column.unit})` : column.title

  return new RegExp(label.replace(/[()]/g, '\\$&'))
}

const open = (grid: Grid) =>
  `/administration/performance?path=family:${grid.family},area:${grid.area}`

test.describe('Performance hub: the tables that were written but shown nowhere', () => {
  test.use({ viewport: { width: 1400, height: 1000 } })

  test('the Engine family holds eighteen counters including the three new ones', async ({
    page,
  }) => {
    await stub(page)
    await page.goto('/administration/performance?path=family:Engine')

    await expect(page.getByTestId('perf-areas').getByTestId(/^hub-open-/)).toHaveCount(18)

    for (const grid of grids.filter((g) => g.family === 'Engine'))
      await expect(page.getByTestId(`hub-open-${grid.area}`)).toContainText(grid.title)
  })

  test('the RESP family holds sixteen counters including the orchestrator and six cache tables', async ({
    page,
  }) => {
    await stub(page)
    await page.goto('/administration/performance?path=family:RESP')

    await expect(page.getByTestId('perf-areas').getByTestId(/^hub-open-/)).toHaveCount(16)

    for (const area of [
      'RespOrchestratorQuorum',
      'RespOrchestratorStatus',
      'RespOrchestratorEvent',
    ])
      await expect(page.getByTestId(`hub-open-${area}`)).toBeVisible()

    for (const grid of grids.filter((g) => g.family === 'RESP'))
      await expect(page.getByTestId(`hub-open-${grid.area}`)).toContainText(grid.title)
  })

  test('the family cards count the new counters', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/performance')

    await expect(page.getByTestId('hub-pill-Engine')).toHaveText('18 counters')
    await expect(page.getByTestId('hub-pill-RESP')).toHaveText('16 counters')
  })

  for (const grid of grids) {
    test.describe(grid.area, () => {
      test('drills in from its family with its columns, units and rows', async ({ page }) => {
        await stub(page)
        await page.goto(`/administration/performance?path=family:${grid.family}`)

        await page.getByTestId(`hub-open-${grid.area}`).click()

        await expect(page).toHaveURL(
          new RegExp(`path=section:performance~family:${grid.family},area:${grid.area}$`),
        )
        const table = page.getByTestId(`payload-grid-${grid.area}`)
        await expect(table).toBeVisible()
        await expect(page.getByTestId('payload-count')).toContainText('1')

        for (const column of grid.columns) {
          await expect(
            table.getByRole('columnheader', { name: headerPattern(column) }),
          ).toBeVisible()
        }

        const row = page.locator('.tabulator-row').filter({ hasText: grid.marker[1] })
        await expect(row).toBeVisible()
        await expect(row.locator(`[tabulator-field="${grid.intcol}"]`)).toHaveText('4,321')
      })

      test('sends the search and the time window to the endpoint', async ({ page }) => {
        const requests = await stub(page)
        await page.goto(open(grid))
        await expect(page.getByTestId('payload-count')).toBeVisible()

        await page.getByTestId('payload-search').fill('zz-probe')
        await page.getByTestId('payload-apply').click()
        await expect.poll(() => requests.at(-1) ?? '').toContain('search=zz-probe')

        await page.getByTestId('payload-from').fill('2026-11-20T00:00')
        await page.getByTestId('payload-apply').click()
        await expect.poll(() => requests.at(-1) ?? '').toMatch(/from=2026-11-(19|20)/)
      })

      test('says so when there are no rows', async ({ page }) => {
        await stub(page, 'empty')
        await page.goto(open(grid))

        await expect(page.getByTestId('payload-count')).toContainText('0')
        await expect(page.getByText('No rows')).toBeVisible()
      })

      test('says so when the rows cannot be loaded and offers a retry', async ({ page }) => {
        await stub(page, 'error')
        await page.goto(open(grid))

        await expect(page.getByTestId('payload-error')).toBeVisible()
        await expect(page.getByTestId('payload-error').getByRole('button')).toBeVisible()
      })
    })
  }

  test('a tenant user is told the counters are for the landlord and sees none of them', async ({
    page,
  }) => {
    await stub(page, 'rows', false)

    for (const family of ['Engine', 'RESP']) {
      await page.goto(`/administration/performance?path=family:${family}`)

      await expect(page.getByTestId('perf-denied')).toBeVisible()

      for (const grid of grids)
        await expect(page.getByTestId(`hub-open-${grid.area}`)).toHaveCount(0)
    }
  })

  test('a tenant user who asks for a new grid by address is refused too', async ({ page }) => {
    await stub(page, 'rows', false)

    for (const grid of grids) {
      await page.goto(open(grid))

      await expect(page.getByTestId('perf-denied')).toBeVisible()
      await expect(page.getByTestId(`payload-grid-${grid.area}`)).toHaveCount(0)
    }
  })

  test('the asynchronous queue balance shows the three columns that were stored but hidden', async ({
    page,
  }) => {
    await stub(page)
    await page.goto(
      '/administration/performance?path=family:Engine,area:EntityAnalysisAsynchronousQueueBalance',
    )

    const table = page.getByTestId('payload-grid-EntityAnalysisAsynchronousQueueBalance')
    await expect(table.getByRole('columnheader', { name: /Asynchronous Invoke/ })).toBeVisible()
    await expect(table.getByRole('columnheader', { name: /Callback/ })).toBeVisible()
    await expect(table.getByRole('columnheader', { name: /Implicit Async Overdue/ })).toBeVisible()

    const row = page.locator('.tabulator-row').filter({ hasText: 'node-a' })
    await expect(row.locator('[tabulator-field="asynchronousInvoke"]')).toHaveText('17')
    await expect(row.locator('[tabulator-field="callback"]')).toHaveText('4')
    await expect(row.locator('[tabulator-field="implicitAsyncOverdue"]')).toHaveText('9')
  })

  for (const theme of ['light', 'dark'] as const) {
    test(`has no accessibility violations in ${theme} on any new grid`, async ({ page }) => {
      test.setTimeout(240_000)
      await stub(page)
      await page.goto('/administration/performance')
      await expect(page.getByTestId('story')).toBeVisible()
      await page.getByTestId('account-button').click()
      await setTheme(page, theme)
      await page.keyboard.press('Escape')

      for (const grid of grids) {
        await page.evaluate((target) => {
          window.history.pushState({}, '', target)
          window.dispatchEvent(new PopStateEvent('popstate'))
        }, open(grid))
        await expect(page.getByTestId(`payload-grid-${grid.area}`)).toBeVisible()
        await expect(page.getByTestId('payload-count')).toBeVisible()
        await settleAnimations(page)

        const results = await new AxeBuilder({ page })
          .include('[data-testid="adminPerformance-page"]')
          .analyze()

        expect(
          results.violations.map(
            (v) => `${grid.area} ${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90))}`,
          ),
        ).toEqual([])
      }
    })
  }
})
