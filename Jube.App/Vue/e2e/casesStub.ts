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

import { expect, type Page, type Route } from '@playwright/test'
import { row } from '../src/cases/__tests__/fixtures'
import type { CaseSummary } from '../src/cases/types'
import { me } from './hierarchyStub'

export function journalParams(route: Route): URLSearchParams {
  const request = route.request()
  const params = new URL(request.url()).searchParams
  const body = request.postData() ? (request.postDataJSON() as Record<string, unknown>) : {}

  for (const [name, value] of Object.entries(body))
    if (value !== null && value !== undefined) params.set(name, String(value))

  return params
}

export const workflow = '11111111-1111-1111-1111-111111111111'
export const filter = '33333333-3333-3333-3333-333333333333'
export const own = '44444444-4444-4444-4444-444444444444'
export const role = '55555555-5555-5555-5555-555555555555'

export const chartSvg =
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 40" role="img"><title>Chart</title><rect width="120" height="40" fill="#cfccc4"/></svg>'

export const emptyGroup = { condition: 'AND', rules: [], valid: true }

export const builderCompletions = [
  {
    name: 'Payload.Name',
    value: 'Payload.Name',
    meta: 'Name:string',
    score: 1000,
    dataType: 'string',
    group: 'Payload',
    field: `"Json" ->> 'Name'`,
  },
  {
    name: 'Payload.Amount',
    value: 'Payload.Amount',
    meta: 'Amount:double',
    score: 1000,
    dataType: 'double',
    group: 'Payload',
    field: `("Json" ->> 'Amount')::double precision`,
  },
  {
    name: 'Payload.Counterparty',
    value: 'Payload.Counterparty',
    meta: 'Counterparty:string',
    score: 1000,
    dataType: 'string',
    group: 'Payload',
    field: `"Json" ->> 'Counterparty'`,
  },
]

export const rows = [
  row({ checklistOpen: 2, checklistBreached: 1 }),
  row({
    caseId: 9042,
    caseKeyValue: 'ACC-502',
    qaSample: true,
    value: null,
    locked: true,
    lockedUser: 'sam',
    attention: {
      needed: true,
      reasons: [{ code: 1, text: null }],
      lastViewedDate: '2026-10-21T09:00:00Z',
      changesSince: 2,
      priorityRise: 8,
    },
  }),
]

export const filterColumns = [
  { field: 'CreatedDate', label: 'CreatedDate', kindId: 3 },
  { field: 'ClosedStatusId', label: 'ClosedStatusId', kindId: 5 },
  { field: 'Payload.Amount', label: 'Payload.Amount', kindId: 2 },
]

export const filterRows = [
  row({ caseId: 9051, columnValues: ['2026-10-20T09:30:00Z', 0, 1250.5] }),
  row({ caseId: 9052, columnValues: ['2026-10-21T09:30:00Z', 3, 75] }),
  row({ caseId: 9053, columnValues: ['2026-10-22T09:30:00Z', 1, null] }),
]

export const counts = [
  { kindId: 1, key: '1', name: 'Mine', count: 2, mine: false, failed: false },
  { kindId: 1, key: '2', name: 'Returned', count: 1, mine: false, failed: false },
  { kindId: 1, key: '6', name: 'All', count: 120, mine: false, failed: false },
  { kindId: 1, key: '7', name: 'QA', count: 2, mine: false, failed: false },
  { kindId: 1, key: '8', name: 'Checklist breached', count: 1, mine: false, failed: false },
  { kindId: 1, key: '9', name: 'Checklist open', count: 3, mine: false, failed: false },
  { kindId: 2, key: filter, name: 'Structuring', count: 14, mine: false, failed: false },
  { kindId: 3, key: own, name: 'High value', count: 3, mine: true, failed: false },
]

export const summary: CaseSummary = {
  case: rows[0]!,
  checklist: {
    required: 5,
    done: 3,
    open: 2,
    breached: 1,
    nextDueDate: '2026-10-24T09:00:00Z',
    complete: false,
  },
  contributions: [
    {
      family: 'Rule',
      label: 'Structuring 9d',
      source: 'rule',
      confirmed: 30,
      closed: 50,
      precision: 0.6,
      logLikelihoodRatio: 1.2,
      decay: 1,
      weight: 1,
      logOdds: 1.2,
      sharesInputs: false,
    },
  ],
  baseRate: 0.2,
  impact: {
    typologySeverity: 3,
    moneyBand: 4,
    value: 12500,
    exposureUplift: 1,
    breadthUplift: 0,
    floor: 1,
  },
  riskHistory: [
    {
      sequence: 1,
      createdDate: '2026-10-20T09:00:00Z',
      trigger: 1,
      lane: 4,
      likelihood: 0.2,
      impact: 2,
      priority: 20,
    },
    {
      sequence: 2,
      createdDate: '2026-10-20T10:00:00Z',
      trigger: 2,
      lane: 3,
      likelihood: 0.4,
      impact: 3,
      priority: 41,
    },
    {
      sequence: 3,
      createdDate: '2026-10-20T12:00:00Z',
      trigger: 7,
      lane: 3,
      likelihood: 0.5,
      impact: 3,
      priority: 48,
    },
    {
      sequence: 4,
      createdDate: '2026-10-21T12:00:00Z',
      trigger: 6,
      lane: 1,
      likelihood: 0.8,
      impact: 4,
      priority: 77,
    },
    {
      sequence: 5,
      createdDate: '2026-10-23T12:00:00Z',
      trigger: 5,
      lane: 2,
      likelihood: 0.9,
      impact: 5,
      priority: 90,
    },
  ],
  stays: [
    {
      caseWorkflowStatusGuid: '22222222-2222-2222-2222-222222222222',
      statusName: 'Awaiting review',
      enterReason: 1,
      enteredDate: '2026-10-20T09:00:00Z',
      enteredUser: null,
      exitedDate: null,
      exitReason: null,
      minutes: 300,
      maxMinutes: null,
    },
  ],
  recentEvents: [],
  notes: [],
  keyHistory: { closed: 3, confirmed: 1, newestClosedDate: null, otherOpenCases: 0 },
  since: {
    firstLook: true,
    lastViewedDate: null,
    priorityThen: null,
    priorityNow: 62,
    changes: [],
  },
}

export const analytics = {
  from: '2026-09-23T00:00:00Z',
  to: '2026-10-23T00:00:00Z',
  casesAnalysed: 400,
  truncated: false,
  qaSample: {
    picked: 12,
    open: 2,
    closed: 10,
    decided: 10,
    confirmed: 3,
    confirmedRate: 0.3,
    overallConfirmedRate: 0.35,
    enough: true,
  },
  headline: {
    opened: 100,
    closed: 90,
    openNow: 120,
    netChange: 10,
    unassessedOpen: 0,
    urgentOpen: 7,
    decided: 60,
    confirmedRate: 0.35,
    medianFirstViewMinutes: 95,
    medianResolutionMinutes: 2000,
    slaBreachedOpen: 4,
    slaAtRiskOpen: 9,
    reopenRate: 0.02,
  },
  flow: Array.from({ length: 14 }, (_, index) => ({
    date: `2026-10-${String(10 + index).padStart(2, '0')}T00:00:00Z`,
    opened: 8 + (index % 3),
    closed: 5 + (index % 4),
    backlog: 100 + index,
  })),
  myDay: {
    goal: 10,
    closedToday: 7,
    streak: 4,
    bestDay: 12,
    typicalDay: 5,
    days: Array.from({ length: 14 }, (_, index) => ({
      date: `2026-10-${String(10 + index).padStart(2, '0')}T00:00:00Z`,
      closed: index % 5,
    })),
  },
}

export const caseDetail = {
  id: 9041,
  entityAnalysisModelInstanceEntryGuid: '33333333-3333-3333-3333-333333333333',
  diaryDate: '2026-10-25T09:00:00Z',
  caseWorkflowGuid: workflow,
  caseWorkflowStatusGuid: '22222222-2222-2222-2222-222222222222',
  createdDate: '2026-10-20T09:00:00Z',
  locked: true,
  lockedUser: 'alex',
  lockedDate: '2026-10-24T09:00:00Z',
  closedStatusId: 0,
  closedDate: '2026-10-24T09:00:00Z',
  closedUser: null,
  caseKey: 'AccountId',
  diary: true,
  diaryUser: 'alex',
  rating: 3,
  caseKeyValue: 'ACC-441',
  foreColor: '#112233',
  backColor: '#e8eef2',
  formattedPayload: [
    {
      name: 'Amount',
      value: '45000',
      cellFormatForeColor: null,
      cellFormatForeRow: false,
      cellFormatBackColor: null,
      cellFormatBackRow: false,
      existsMatch: false,
      conditionalRegularExpressionFormatting: false,
    },
    {
      name: 'Counterparty',
      value: 'ACME Ltd',
      cellFormatForeColor: null,
      cellFormatForeRow: false,
      cellFormatBackColor: null,
      cellFormatBackRow: false,
      existsMatch: false,
      conditionalRegularExpressionFormatting: false,
    },
  ],
  activation: [{ name: 'Structuring 9d' }, { name: 'High value' }],
  enableVisualisation: false,
  entityAnalysisModelId: 1,
}

export const graphRegistry = {
  id: 3,
  guid: 'graph-guid',
  name: 'Demonstration payments network',
  active: true,
  contextKindId: 2,
  defaultLayoutId: 1,
  defaultHops: 2,
  defaultWindowDays: 30,
  renderCap: 150,
  hubPolicyId: 1,
}

export const graphNode = (id: number, key: string, value: string, seed = false) => ({
  id,
  key,
  value,
  hub: false,
  degree: 4,
  degreeMoney: 1,
  degreeIdentity: 3,
  hubNeighbourCount: 0,
  componentId: 1,
  componentSize: 3,
  communityId: 812,
  coreNumber: 1,
  pageRank: 0.1,
  clusteringCoefficient: 0,
  distanceToConfirmed: 1,
  confirmedWithin1: 1,
  confirmedWithin2: 1,
  confirmedWithin3: 1,
  propagationScore: 0.1,
  hubOverrideId: 0,
  firstSeen: '2026-10-01T00:00:00Z',
  lastSeen: '2026-10-20T00:00:00Z',
  depth: seed ? 0 : 1,
  viaNodeId: seed ? null : 1,
  seed,
  cases: { open: 0, closed: 0, confirmed: 0, latestCaseId: null, latestOpenCaseId: null },
})

export const graphEdge = (id: number, from: number, to: number, archiveIds: number[]) => ({
  id,
  definitionGuid: 'def-device',
  definitionName: 'Shares device',
  kindId: 1,
  fromNodeId: from,
  toNodeId: to,
  count: archiveIds.length,
  amountSum: 0,
  windowCount: archiveIds.length,
  windowAmount: 0,
  firstSeen: '2026-10-02T00:00:00Z',
  lastSeen: '2026-10-19T00:00:00Z',
  windowFirst: '2026-10-02T00:00:00Z',
  windowLast: '2026-10-19T00:00:00Z',
  weight: 0.5,
  specificity: 0.6,
  restricted: false,
  archiveIds,
})

export const graphSvg =
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 300 120" width="300" height="120" role="img" aria-label="Network">' +
  '<g data-edge="11" data-from="1" data-to="5" data-first="1759363200" data-last="1760832000" data-kind="undirected"><path class="ep" d="M40 60 L150 60" stroke="#000"/></g>' +
  '<g data-edge="12" data-from="5" data-to="2" data-first="1759363200" data-last="1760832000" data-kind="undirected"><path class="ep" d="M150 60 L260 60" stroke="#000"/></g>' +
  '<g data-node="1" data-kind="circle"><circle class="nb" cx="40" cy="60" r="12" fill="#ccc"/></g>' +
  '<g data-node="5" data-kind="square"><rect class="nb" x="138" y="48" width="24" height="24" fill="#ccc"/></g>' +
  '<g data-node="2" data-kind="circle"><circle class="nb" cx="260" cy="60" r="12" fill="#ccc"/></g>' +
  '</svg>'

export const graphRender = {
  svg: graphSvg,
  positions: [
    { id: '1', x: 40, y: 60 },
    { id: '5', x: 150, y: 60 },
    { id: '2', x: 260, y: 60 },
  ],
  layoutId: 1,
  graph: {
    seed: graphNode(1, 'AccountId', 'ACC-441', true),
    nodes: [
      graphNode(1, 'AccountId', 'ACC-441', true),
      graphNode(5, 'DeviceId', 'DEV-8831A'),
      graphNode(2, 'AccountId', 'ACC-778'),
    ],
    edges: [graphEdge(11, 1, 5, [1101, 1102]), graphEdge(12, 5, 2, [1201])],
    combos: [],
    definitions: [
      { guid: 'def-device', name: 'Shares device', kindId: 1, restricted: false, visible: true },
    ],
    hiddenHubs: 1,
    overCap: 0,
    from: '2026-09-20T00:00:00Z',
    to: '2026-10-20T00:00:00Z',
    hops: 2,
    builtDate: new Date().toISOString(),
    noDefinitions: false,
  },
}

export const graphTimeStrip =
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 300 40" width="300" height="40" role="img" aria-label="Time strip">' +
  '<rect data-bin="0" data-from="1758326400" data-to="1759622400" x="0" y="10" width="140" height="30" fill="#005F7F"/>' +
  '<rect data-bin="1" data-from="1759622400" data-to="1760918400" x="150" y="20" width="140" height="20" fill="#005F7F"/>' +
  '</svg>'

export const graphNodeFacts = {
  node: graphNode(5, 'DeviceId', 'DEV-8831A'),
  definitions: [{ guid: 'def-device', name: 'Shares device', counterparts: 4, count: 9, total: 0 }],
  patterns: [],
  sentences: ['Shared by 4 accounts.'],
}

export const graphExplode = {
  node: graphNode(5, 'DeviceId', 'DEV-8831A'),
  from: '2026-09-20T00:00:00Z',
  to: '2026-10-20T00:00:00Z',
  lanes: [
    {
      node: graphNode(1, 'AccountId', 'ACC-441', true),
      count: 2,
      total: 0,
      first: '2026-10-02T00:00:00Z',
      last: '2026-10-19T00:00:00Z',
      definitions: ['Shares device'],
      edgeIds: [11],
    },
  ],
}

export const keyCases = [
  {
    id: 9040,
    caseWorkflowStatusName: 'Closed',
    createdDate: '2026-09-20T09:00:00Z',
    locked: false,
    lockedUser: null,
    closedStatusId: 1,
    closedDate: '2026-09-21T09:00:00Z',
    closedUser: 'sam',
    caseKey: 'AccountId',
    caseKeyValue: 'ACC-441',
  },
]

export const keyNotes = [
  {
    id: 1,
    caseId: 9040,
    createdDate: '2026-09-21T09:00:00Z',
    createdUser: 'sam',
    note: '<p>Customer <b>confirmed</b> the transfer</p><script>window.hacked = true</script>',
    action: 'Close',
    priority: 'Normal',
  },
]

export const noteFile = {
  id: 70,
  caseNoteId: 1,
  caseResearchId: null,
  caseId: 9040,
  createdDate: '2026-10-01T09:00:00Z',
  createdUser: 'sam',
  name: 'statement.pdf',
  extension: '.pdf',
  contentType: 'application/pdf',
  size: 20480,
}

export const researchFile = {
  id: 72,
  caseNoteId: null,
  caseResearchId: 21,
  caseId: 9041,
  createdDate: '2026-11-02T10:00:00Z',
  createdUser: 'alex',
  name: 'filing.pdf',
  extension: '.pdf',
  contentType: 'application/pdf',
  size: 4096,
}

export const noteBase = {
  caseId: 9041,
  action: null,
  priority: null,
  isFinding: false,
  supersedesNoteId: null,
  askJoobyConversationId: null,
  files: [],
}

export const richKeyNotes = [
  {
    ...noteBase,
    id: 4,
    createdDate: '2026-11-02T09:00:00Z',
    createdUser: 'AskJooby',
    note: 'Second narrative: three further deposits.',
    sourceId: 3,
    kindId: 2,
    version: 2,
    supersedesNoteId: 3,
    askJoobyConversationId: 12,
    files: [{ ...noteFile, id: 73, caseNoteId: 4, name: 'narrative-basis.pdf' }],
  },
  {
    ...noteBase,
    id: 3,
    createdDate: '2026-11-02T08:00:00Z',
    createdUser: 'AskJooby',
    note: 'First narrative: one deposit.',
    sourceId: 3,
    kindId: 2,
    version: 1,
    askJoobyConversationId: 11,
  },
  {
    ...noteBase,
    id: 2,
    createdDate: '2026-11-01T09:00:00Z',
    createdUser: 'alex',
    note: 'Spoke to the branch',
    action: 'Close',
    priority: 'Normal',
    sourceId: 1,
    kindId: 1,
    version: 1,
  },
  {
    ...noteBase,
    id: 1,
    caseId: 9040,
    createdDate: '2026-10-01T09:00:00Z',
    createdUser: 'sam',
    note: 'Migrated Document',
    sourceId: 2,
    kindId: 4,
    version: 1,
    files: [noteFile],
  },
]

export const richResearch = [
  {
    id: 22,
    caseId: 9041,
    topic: 'Is ACME Ltd trading?',
    findings: 'The company is dormant.',
    sourceId: 2,
    sources: [
      {
        id: 2,
        title: 'Filing',
        url: 'https://filings.example.org/acme',
        retrievedDate: '2026-11-02T10:00:00Z',
      },
    ],
    files: [],
    createdUser: 'alex',
    createdDate: '2026-11-02T10:05:00Z',
  },
  {
    id: 21,
    caseId: 9041,
    topic: 'Who owns ACME Ltd?',
    findings: 'ACME Ltd is owned by a holding company in Cyprus.',
    sourceId: 1,
    sources: [
      {
        id: 1,
        title: 'Registry entry',
        url: 'https://registry.example.org/acme',
        retrievedDate: '2026-11-02T10:00:00Z',
      },
      { id: 3, title: 'Unsafe', url: 'javascript:alert(1)', retrievedDate: null },
    ],
    files: [researchFile],
    createdUser: 'alex',
    createdDate: '2026-11-02T10:00:00Z',
  },
]

export const keyEvents = [
  {
    id: 1,
    caseId: 9040,
    caseEventType: 'Status change',
    createdDate: '2026-09-21T09:00:00Z',
    createdUser: 'sam',
    before: 'Open',
    after: 'Closed',
  },
]

export const journalColumns = (lens: string) => {
  const base = [
    ['Id', 'number', 'base'],
    ['EntityAnalysisModelInstanceEntryGuid', 'string', 'base'],
    ['ReferenceDate', 'date', 'base'],
    ['CreatedDate', 'date', 'base'],
    ['ResponseElevation', 'number', 'base'],
    ['EntryKeyValue', 'string', 'base'],
    ['Activations', 'string', 'base'],
    ['ActivationCount', 'number', 'base'],
    ['Tag', 'array', 'base'],
  ].map(([name, type, group]) => ({
    name,
    title: name,
    type,
    roleId: 1,
    roleInferred: true,
    lens: 'base',
    group,
    drill: false,
  }))

  const own =
    lens === 'rules'
      ? [{ name: 'rule:Velocity', title: 'Velocity', type: 'string', group: 'rule' }]
      : [
          { name: 'Amount', title: 'Amount', type: 'number', group: 'payload' },
          { name: 'Counterparty', title: 'Counterparty', type: 'string', group: 'payload' },
        ]

  return [
    ...base,
    ...own.map((column) => ({ ...column, roleId: 1, roleInferred: true, lens, drill: false })),
  ]
}

export const journalRows = (lens: string) => ({
  meta: {
    key: 'AccountId',
    value: 'ACC-441',
    caseWorkflowGuid: workflow,
    lens,
    rowCount: 2,
    total: 2,
    drillKeys: [
      { key: 'DeviceId', title: 'Device' },
      { key: 'IpAddress', title: 'Ip address' },
    ],
    limit: 1000,
    truncated: false,
    from: '2026-07-26T00:00:00Z',
    to: '2026-10-24T00:00:00Z',
  },
  columns: journalColumns(lens),
  lenses: [
    { lens: 'payload', rows: 2 },
    { lens: 'rules', rows: 1 },
    { lens: 'features', rows: 2 },
    { lens: 'models', rows: 1 },
    { lens: 'sanctions', rows: 0 },
  ],
  rows: [
    {
      Id: 1,
      EntityAnalysisModelInstanceEntryGuid: 'tx-1',
      ReferenceDate: '2026-10-19T09:00:00Z',
      CreatedDate: '2026-10-19T09:00:00Z',
      ResponseElevation: 2,
      Activations: '',
      ActivationCount: 0,
      Tag: ['mule'],
      Amount: 120.5,
      Counterparty: 'ACME Ltd',
    },
    {
      Id: 2,
      EntityAnalysisModelInstanceEntryGuid: 'tx-2',
      ReferenceDate: '2026-10-20T09:00:00Z',
      CreatedDate: '2026-10-20T09:00:00Z',
      ResponseElevation: 9,
      Activations: 'Velocity',
      ActivationCount: 1,
      Tag: [],
      Amount: 45000,
      Counterparty: 'Globex',
      'rule:Velocity': 'fired',
    },
  ],
})

export const journalAnalytics = {
  meta: { rowCount: 2, limit: 2000, truncated: false, lowConfidence: true, sections: [] },
  fields: [
    {
      name: 'Amount',
      title: 'Amount',
      lens: 'payload',
      group: 'payload',
      roleId: 1,
      roleInferred: true,
      kind: 'measure',
    },
  ],
  summary: {
    count: 2,
    first: '2026-10-19T09:00:00Z',
    last: '2026-10-20T09:00:00Z',
    activeDays: 2,
    activations: 1,
    activationRows: 1,
    maxElevation: 9,
    fields: [
      {
        field: 'Amount',
        count: 2,
        sum: 45120.5,
        mean: 22560,
        median: 120.5,
        max: 45000,
        latest: 45000,
      },
    ],
  },
  notable: {
    rows: [
      {
        id: 2,
        score: 5,
        worst: 'Amount',
        reasons: [{ field: 'Amount', value: 45000, median: 120.5, z: 5 }],
      },
    ],
    lowConfidenceFields: ['Amount'],
  },
  novelty: { fields: [], rows: {} },
  peers: {
    available: true,
    reason: null,
    computedDate: '2026-10-20T03:00:00Z',
    windowDays: 90,
    segment: 'Tier',
    segmentValue: 'Gold',
    segmentFallback: false,
    comparisons: [
      {
        field: 'Amount',
        keyMedian: 22800,
        keyRows: 2,
        peerMedian: 310,
        peerScale: 140,
        peerQ1: 200,
        peerQ3: 420,
        peerKeys: 412,
        z: 5,
        percentile: 0.998,
        direction: 'above',
        lowConfidence: true,
      },
    ],
  },
}

export const transactionCard = {
  id: 2,
  entityAnalysisModelInstanceEntryGuid: '55555555-5555-5555-5555-555555555555',
  referenceDate: '2026-10-20T09:00:00Z',
  createdDate: '2026-10-20T09:00:00Z',
  responseElevation: 9,
  entryKeyValue: 'ACC-441',
  modelName: 'Retail',
  tags: [],
  activations: [{ name: 'Velocity', forced: false }],
  values: [{ group: 'abstraction', name: 'Volume', value: 12.5 }],
  keys: [
    { name: 'Device', value: 'D-9', drill: true, payloadKey: 'Device' },
    { name: 'Account', value: 'A1', drill: false, payloadKey: null },
  ],
  adaptations: [
    {
      sourceId: 1,
      name: 'StructNet',
      value: 0.91,
      error: null,
      humanLabel: 'Very likely',
      narrative: 'Large cash in, then out.',
      model: {
        name: 'StructNet',
        family: 'NeuralNetwork',
        version: '7',
        artifactHash: 'abcdef1234',
        trainedDate: null,
        featureCount: 4,
      },
      result: { threshold: 0.8, activated: true, expectedPositiveRate: 0.31 },
      calibration: {
        space: 'Probability',
        calibrated: true,
        method: 'Platt',
        sample: 212,
        brier: 0.12,
        bands: [{ lower: 0, upper: 1, expected: 0.8, observed: 0.7, count: 112 }],
      },
      contribution: {
        space: 'LogOdds',
        method: 'TreePathContribution',
        exact: true,
        baseValue: -3.18,
        items: [
          {
            name: 'Amount',
            weight: 2.2,
            direction: null,
            significance: null,
            source: 'Payload',
            humanLabel: null,
            signed: 2.2,
            hidden: false,
          },
          {
            name: null,
            weight: null,
            direction: null,
            significance: null,
            source: 'Payload',
            humanLabel: null,
            signed: null,
            hidden: true,
          },
        ],
        hiddenItems: 1,
      },
      journey: [
        {
          feature: 'Amount',
          operator: '>',
          threshold: 5000,
          thresholdCategory: null,
          source: 'Payload',
          humanLabel: null,
          hidden: false,
        },
        {
          feature: null,
          operator: null,
          threshold: null,
          thresholdCategory: null,
          source: 'Payload',
          humanLabel: null,
          hidden: true,
        },
      ],
    },
  ],
}

export const activationCards = [
  {
    kindId: 2,
    sourceId: 1,
    name: 'StructNet',
    humanLabel: null,
    fired: 2,
    forced: false,
    anchorId: 2,
    anchorDate: '2026-10-20T09:00:00Z',
    value: 0.91,
    threshold: 0.8,
    calibrated: true,
    bandId: 4,
    observedRate: 0.31,
    expectedRate: 0.7,
    bandSample: 212,
    modelName: 'StructNet',
    modelVersion: '7',
    drivers: [
      { label: 'Cash deposits in 9 days', signed: 2.2 },
      { label: 'Account age', signed: -0.16 },
    ],
    otherDrivers: 3,
    path: [],
    hiddenPath: 0,
  },
  {
    kindId: 1,
    sourceId: null,
    name: 'Structuring 9d',
    humanLabel: null,
    fired: 3,
    forced: true,
    anchorId: 2,
    anchorDate: '2026-10-20T09:00:00Z',
    value: null,
    threshold: null,
    calibrated: false,
    bandId: null,
    observedRate: null,
    expectedRate: null,
    bandSample: null,
    modelName: null,
    modelVersion: null,
    drivers: [],
    otherDrivers: 0,
    path: [
      { groupId: 2, name: 'Deposits9d', value: 11 },
      { groupId: 1, name: 'Amount', value: 9500 },
    ],
    hiddenPath: 1,
  },
  {
    kindId: 1,
    sourceId: null,
    name: 'Velocity',
    humanLabel: null,
    fired: 1,
    forced: false,
    anchorId: 1,
    anchorDate: '2026-10-19T09:00:00Z',
    value: null,
    threshold: null,
    calibrated: false,
    bandId: null,
    observedRate: null,
    expectedRate: null,
    bandSample: null,
    modelName: null,
    modelVersion: null,
    drivers: [],
    otherDrivers: 0,
    path: [],
    hiddenPath: 0,
  },
]

export const activationsPayload = {
  meta: {
    key: 'AccountId',
    value: 'ACC-441',
    rowCount: 3,
    limit: 1000,
    truncated: false,
    from: '2026-07-24T00:00:00Z',
    to: '2026-10-22T00:00:00Z',
  },
  cards: activationCards,
}

export const similarity = {
  built: true,
  checkedDate: '2026-11-14T08:00:00Z',
  similar: 12,
  closed: 6,
  confirmed: 5,
  open: 1,
  enoughToJudge: true,
  neighbours: [
    {
      caseId: 9100,
      caseKey: 'AccountId',
      caseKeyValue: 'ACC-900',
      status: 'Filed',
      closedStatusId: 3,
      outcomeId: 1,
      createdDate: '2026-10-01T08:00:00Z',
      closedDate: '2026-10-03T09:30:00Z',
      bandId: 3,
      score: 0.91,
      linked: true,
      reasons: [
        { kindId: 4, name: 'Device' },
        { kindId: 1, name: 'Structuring 9d' },
        { kindId: 6, name: 'Amount' },
      ],
    },
    {
      caseId: 9101,
      caseKey: 'AccountId',
      caseKeyValue: 'ACC-901',
      status: 'Awaiting review',
      closedStatusId: 0,
      outcomeId: 0,
      createdDate: '2026-11-01T08:00:00Z',
      closedDate: null,
      bandId: 2,
      score: 0.44,
      linked: false,
      reasons: [{ kindId: 3, name: 'Mule' }],
    },
  ],
}

export async function openDecideMore(page: Page) {
  const more = page.getByTestId('case-decide-more')

  await expect(more).toBeVisible()

  if ((await more.getAttribute('open')) === null) await more.locator('summary').click()

  await expect(more).toHaveAttribute('open', '')
}

export async function stub(
  page: Page,
  options: {
    permissions?: number[]
    skim?: unknown
    peersNotComputed?: boolean
    layout?: string
    holds?: boolean
    holdStatus?: number
    richNotes?: boolean
    filterColumns?: boolean
    many?: number
  } = {},
) {
  const pages: URLSearchParams[] = []
  const skims: unknown[] = []
  const saves: { method: string; body: unknown }[] = []
  const charts: URL[] = []
  const chartBodies = new Map<URL, Record<string, unknown>>()
  const journalCalls: URLSearchParams[] = []
  const analyticsCalls: URLSearchParams[] = []
  const activationCalls: URLSearchParams[] = []
  const payloadCalls: URLSearchParams[] = []
  const tagPuts: { path: string; body: Record<string, unknown> }[] = []
  const pinPuts: Record<string, unknown>[] = []
  const layoutPosts: { caseWorkflowGuid: string; json: string }[] = []
  let storedLayout: string | null = options.layout ?? null
  const jobCalls: { path: string; method: string; body: unknown }[] = []
  let jobPolls = 0
  let jobHeld: 'Queued' | 'Running' | 'Done' | null = null
  const pinned = new Set<string>()
  const transactionCharts: { pathname: string; body: Record<string, unknown> }[] = []
  const changes: Record<string, unknown>[] = []
  const notesPosted: Record<string, unknown>[] = []
  const findingsPosted: Record<string, unknown>[] = []
  const narrativeFixes: Record<string, unknown>[] = []
  const narrativeRefreshes: Record<string, unknown>[] = []
  const researchPosted: Record<string, unknown>[] = []
  const uploadsPosted: string[] = []
  const macrosRun: Record<string, unknown>[] = []
  const formsPosted: Record<string, unknown>[] = []
  const holdDecisions: { path: string; body: Record<string, unknown> }[] = []
  const tagMerges: Record<string, unknown>[] = []
  let caseTags = [
    {
      id: 1,
      caseId: 9041,
      name: 'Mule',
      createdUser: 'Administrator',
      createdDate: '2026-11-01T09:00:00Z',
    },
  ]
  let heldState = 1
  let decisionReason = ''

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, permissions: options.permissions ?? [1] } }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/CaseSearch/Workflows', (route) =>
    route.fulfill({ json: [{ guid: workflow, name: 'AML structuring', modelName: 'Retail' }] }),
  )
  await page.route('**/api/CaseSearch/Counts/**', (route) => route.fulfill({ json: counts }))
  await page.route('**/api/GetCaseByIdQuery/*', (route) => route.fulfill({ json: caseDetail }))
  await page.route(/\/api\/GetCaseByCaseKeyValueQuery/, (route) =>
    route.fulfill({ json: keyCases }),
  )
  await page.route(/\/api\/GetCaseNoteByCaseKeyValueQuery/, (route) =>
    route.fulfill({ json: options.richNotes ? richKeyNotes : keyNotes }),
  )
  await page.route(/\/api\/CaseResearch\/ByCaseKeyValue/, (route) =>
    route.fulfill({ json: options.richNotes ? richResearch : [] }),
  )
  await page.route('**/api/CaseResearch', (route) => {
    if (route.request().method() !== 'POST') return route.fallback()

    researchPosted.push(route.request().postDataJSON())

    return route.fulfill({ json: { id: 77 } })
  })
  await page.route('**/api/CaseFile/Upload', (route) => {
    uploadsPosted.push(route.request().postData() ?? '')

    return route.fulfill({ json: { id: 71 } })
  })
  await page.route(/\/api\/CaseFile\?id=(70|72)/, (route) =>
    route.fulfill({
      body: '%PDF-1.4',
      contentType: 'application/pdf',
      headers: { 'Content-Disposition': 'attachment; filename="statement.pdf"' },
    }),
  )
  await page.route('**/api/CaseNote/Finding', (route) => {
    findingsPosted.push(route.request().postDataJSON())

    return route.fulfill({ json: {} })
  })
  await page.route('**/api/CaseNote/NarrativeFix', (route) => {
    narrativeFixes.push(route.request().postDataJSON())

    return route.fulfill({ json: {} })
  })
  await page.route('**/api/CaseNote/NarrativeRefresh', (route) => {
    if (route.request().method() === 'GET')
      return route.fulfill({ json: { available: true, queued: false, outcome: '' } })

    narrativeRefreshes.push(route.request().postDataJSON())

    return route.fulfill({ json: { available: true, queued: false, outcome: 'fixed' } })
  })
  await page.route(/\/api\/GetCaseEventByCaseKeyValueQuery/, (route) =>
    route.fulfill({ json: keyEvents }),
  )
  await page.route('**/api/CaseTag/ByCaseId/*', (route) => route.fulfill({ json: caseTags }))
  await page.route('**/api/CaseTag/Choices/*', (route) =>
    route.fulfill({ json: ['Mule', 'Victim', 'Reviewed'] }),
  )
  await page.route('**/api/CaseTag/Merge', (route) => {
    const body = route.request().postDataJSON() as { caseId: number; tags: string[] }

    tagMerges.push(body)

    if (body.tags.includes('Reviewed'))
      return route.fulfill({
        status: 400,
        json: {
          errors: [
            { propertyName: 'Tags', errorMessage: 'Tag Reviewed is not in the vocabulary.' },
          ],
        },
      })

    caseTags = body.tags.map((name, index) => ({
      id: 10 + index,
      caseId: body.caseId,
      name,
      createdUser: 'Administrator',
      createdDate: '2026-11-02T09:00:00Z',
    }))

    return route.fulfill({ json: caseTags })
  })
  await page.route('**/api/Case/9041', (route) =>
    route.fulfill({
      json: {
        id: 9041,
        caseWorkflowStatusGuid: caseDetail.caseWorkflowStatusGuid,
        locked: false,
        lockedUser: null,
        closedStatusId: 0,
        rating: 0,
        diary: false,
        diaryDate: null,
        caseKey: 'AccountId',
        caseKeyValue: 'ACC-441',
      },
    }),
  )
  await page.route('**/api/Case', (route) => {
    if (route.request().method() !== 'PUT') return route.fallback()

    changes.push(route.request().postDataJSON())

    return route.fulfill({ json: route.request().postDataJSON() })
  })
  await page.route('**/api/CaseWorkflowAction/**', (route) =>
    route.fulfill({ json: [{ id: 7, name: 'Called customer' }] }),
  )
  await page.route('**/api/CaseWorkflowPriority/**', (route) =>
    route.fulfill({ json: [{ id: 2, name: 'Normal' }] }),
  )
  await page.route('**/api/CaseWorkflowMacro/**', (route) =>
    route.fulfill({ json: [{ id: 5, name: 'Email the branch', description: 'Tells the branch' }] }),
  )
  await page.route('**/api/CaseWorkflowMacroExecution', (route) => {
    macrosRun.push(route.request().postDataJSON())

    return route.fulfill({ json: route.request().postDataJSON() })
  })
  await page.route('**/api/CaseWorkflowDisplay/**', (route) =>
    route.fulfill({ json: [{ id: 3, name: 'STR summary' }] }),
  )
  await page.route('**/api/CaseWorkflowDisplayExecution', (route) =>
    route.fulfill({ json: '<h1>Summary for the branch</h1><script>window.shown = true</script>' }),
  )
  await page.route('**/api/CaseWorkflowForm/**', (route) =>
    route.fulfill({ json: [{ id: 7, name: 'Suspicious activity report' }] }),
  )
  await page.route('**/api/CaseWorkflowDisplayExecution/Form', (route) => {
    const values = (route.request().postDataJSON().values ?? {}) as Record<string, string>
    const other = values.reason === 'other'

    return route.fulfill({
      json: {
        html:
          '<form><fieldset><legend>Report</legend><label for="reason">Reason</label><select name="reason"><option value="fraud">Fraud</option><option value="other">Other</option></select>' +
          (other ? '<label for="detail">Detail</label><input name="detail">' : '') +
          '<label for="amount">Amount</label><input type="number" name="amount"></fieldset></form>',
        visibleFields: other ? ['reason', 'detail', 'amount'] : ['reason', 'amount'],
        fields: [],
      },
    })
  })
  await page.route('**/api/CaseHold/ByCaseId/*', (route) =>
    route.fulfill({
      json: options.holds
        ? [
            {
              entityAnalysisModelInstanceEntryGuid: '33333333-3333-3333-3333-333333333333',
              entryKeyValue: 'PAY-77',
              referenceDate: '2026-10-21T09:00:00Z',
              stateId: heldState,
              rangeName: 'Review hold',
              rangeMinimum: 10,
              rangeMaximum: 19,
              elevation: 12,
              stampedDate: '2026-10-21T09:00:05Z',
              deadlineDate: heldState === 1 ? '2099-10-21T17:00:00Z' : null,
              decision:
                heldState === 1
                  ? null
                  : {
                      actor: 'alex',
                      date: '2026-10-21T10:00:00Z',
                      reason: decisionReason,
                      releaseHookId: 4,
                      releaseHookName: 'Faster payments',
                      httpStatus: 200,
                    },
              legs: [
                {
                  kindId: 3,
                  outcomeId: 2,
                  date: '2026-10-21T09:00:07Z',
                  destination: 'https://hooks.example.com/hold',
                  httpStatus: 200,
                  detail: null,
                },
              ],
              releaseHookName: 'Faster payments',
              refuseCallsHook: false,
            },
          ]
        : [],
    }),
  )
  await page.route('**/api/CaseHold/Release', (route) => {
    const body = route.request().postDataJSON() as Record<string, unknown>

    holdDecisions.push({ path: 'Release', body })

    if (options.holdStatus === 502) {
      return route.fulfill({
        status: 502,
        json: {
          code: 'HoldHookFailed',
          message: 'The release hook did not release the payment.',
          httpStatus: 500,
        },
      })
    }

    heldState = 3
    decisionReason = String(body.reason)

    return route.fulfill({
      json: { stateId: 3, releaseHookName: 'Faster payments', httpStatus: 200, version: 2 },
    })
  })
  await page.route('**/api/CaseHold/Refuse', (route) => {
    const body = route.request().postDataJSON() as Record<string, unknown>

    holdDecisions.push({ path: 'Refuse', body })
    heldState = 4
    decisionReason = String(body.reason)

    return route.fulfill({
      json: { stateId: 4, releaseHookName: null, httpStatus: null, version: 2 },
    })
  })
  await page.route('**/api/CaseWorkflowDisplayExecution/Dispatches', (route) =>
    route.fulfill({
      json: [
        {
          id: 52,
          caseId: 9041,
          sourceKindId: 2,
          sourceName: 'Email the branch',
          channelId: 1,
          modeId: 2,
          destination: 'branch@example.com',
          subject: 'Case AC-9',
          body: '<b>Body</b> of the message',
          outcomeId: 1,
          detail: null,
          responseStatus: null,
          correlationId: '00000000-0000-0000-0000-000000000052',
          rows: '[{"balance":1234.5}]',
          createdUser: 'alex',
          createdDate: '2026-10-20T10:30:00Z',
        },
        {
          id: 51,
          caseId: 9041,
          sourceKindId: 4,
          sourceName: 'Escalated',
          channelId: 3,
          modeId: 2,
          destination: 'https://hooks.example.com/case/9041',
          subject: null,
          body: null,
          outcomeId: 3,
          detail: 'The endpoint was refused: hostChanged.',
          responseStatus: null,
          correlationId: '00000000-0000-0000-0000-000000000051',
          rows: null,
          createdUser: 'sam',
          createdDate: '2026-10-19T09:00:00Z',
        },
      ],
    }),
  )
  await page.route('**/api/CaseWorkflowDisplayExecution/FormEntries', (route) =>
    route.fulfill({
      json: [
        {
          id: 31,
          caseId: 9041,
          formName: 'Suspicious activity report',
          createdUser: 'alex',
          createdDate: '2026-10-20T10:30:00Z',
          html: '<form><label for="reason">Reason</label><select name="reason" disabled><option value="fraud" selected>Fraud</option></select><script>window.entryShown = true</script></form>',
          otherValues: [{ name: 'retired', value: 'old value' }],
          error: null,
        },
        {
          id: 30,
          caseId: 9041,
          formName: 'Old form',
          createdUser: 'sam',
          createdDate: '2026-10-19T09:00:00Z',
          html: '',
          otherValues: [{ name: 'detail', value: 'kept' }],
          error: 'Template line 1, column 1: the tag <script> is not allowed.',
        },
      ],
    }),
  )
  await page.route('**/api/CaseWorkflowFormEntry', (route) => {
    const body = route.request().postDataJSON() as { payload: Record<string, string> }

    formsPosted.push(body)

    return body.payload.amount === '999'
      ? route.fulfill({
          status: 400,
          json: {
            isValid: false,
            errors: [
              {
                propertyName: 'Payload.amount',
                errorMessage: 'That value is not valid for the type of the field.',
              },
            ],
          },
        })
      : route.fulfill({ json: { id: 1 } })
  })
  await page.route('**/api/CaseNote', (route) => {
    if (route.request().method() !== 'POST') return route.fallback()

    notesPosted.push(route.request().postDataJSON())

    return route.fulfill({ json: { ...route.request().postDataJSON(), id: 55 } })
  })
  await page.route(/\/api\/CaseKeyJournal\/Rows$/, (route) => {
    const params = journalParams(route)

    journalCalls.push(params)

    const merged = params.has('merge')
    const only = params.get('pinnedOnly') === 'true'
    const body = journalRows(params.get('lens') ?? 'payload')
    const narrowed = params.has('filter')

    return route.fulfill({
      json: {
        ...body,
        meta: {
          ...body.meta,
          total: body.rows.length,
          rowCount: narrowed ? body.rows.length - 1 : body.rows.length,
        },
        rows: body.rows
          .filter((_, index) => !narrowed || index > 0)
          .filter((row) => !only || pinned.has(row.EntityAnalysisModelInstanceEntryGuid))
          .map((row) => ({
            ...row,
            Pinned: pinned.has(row.EntityAnalysisModelInstanceEntryGuid),
            ...(merged ? { Lane: row.Id === 1 ? 'AB' : 'B' } : {}),
          })),
      },
    })
  })
  await page.route(/\/api\/SessionCaseJournal/, (route) => {
    const request = route.request()

    if (request.method() === 'POST') {
      const body = request.postDataJSON() as { caseWorkflowGuid: string; json: string }

      layoutPosts.push(body)
      storedLayout = body.json

      return route.fulfill({ json: { json: storedLayout } })
    }

    return storedLayout === null
      ? route.fulfill({ status: 404 })
      : route.fulfill({ json: { json: storedLayout } })
  })

  await page.route(/\/api\/CaseKeyJournal\/Replays/, (route) =>
    route.fulfill({ json: { replays: [] } }),
  )

  await page.route(/\/api\/CaseKeyJournal\/Pins/, (route) => {
    const request = route.request()

    if (request.method() === 'PUT') {
      const body = request.postDataJSON() as { transactions: string[]; pinned: boolean }

      pinPuts.push(body)

      for (const guid of body.transactions) {
        if (body.pinned) pinned.add(guid)
        else pinned.delete(guid)
      }
    }

    return route.fulfill({ json: { transactions: [...pinned] } })
  })
  await page.route(/\/api\/CaseKeyJournal\/TagJobs/, (route) => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname.replace('/api/CaseKeyJournal/TagJobs', '') || '/'
    const job = (overrides: Record<string, unknown>) => ({
      guid: 'job-1',
      caseWorkflowGuid: workflow,
      kindId: 1,
      stateId: 1,
      key: 'AccountId',
      value: 'ACC-441',
      add: ['review'],
      remove: [],
      undoOf: null,
      total: 2340,
      processed: 0,
      changed: 0,
      skipped: 0,
      locked: 0,
      error: null,
      canUndo: false,
      createdDate: '2026-10-25T10:00:00Z',
      startedDate: null,
      finishedDate: null,
      ...overrides,
    })

    jobCalls.push({
      path,
      method: request.method(),
      body:
        request.method() === 'POST' ? request.postDataJSON() : Object.fromEntries(url.searchParams),
    })

    if (path === '/Preview') {
      return route.fulfill({ json: { matching: 2340, limit: 100000, tooMany: false } })
    }

    if (path.startsWith('/ByCaseWorkflowGuid/') && request.method() === 'GET')
      return route.fulfill({ json: [] })

    if (path === '/' && request.method() === 'POST') return route.fulfill({ json: job({}) })

    if (path === '/job-1/Undo') {
      return route.fulfill({
        json: job({
          guid: 'job-2',
          kindId: 2,
          undoOf: 'job-1',
          stateId: 2,
          processed: 100,
        }),
      })
    }

    if (path === '/job-2') {
      return route.fulfill({
        json: job({ guid: 'job-2', kindId: 2, stateId: 2, processed: 100 }),
      })
    }

    jobPolls += 1

    if (jobHeld === 'Queued') return route.fulfill({ json: job({}) })

    if (jobHeld === 'Running' || (jobHeld === null && jobPolls === 1))
      return route.fulfill({ json: job({ stateId: 2, processed: 1200, changed: 1100 }) })

    return route.fulfill({
      json: job({
        stateId: 3,
        processed: 2340,
        changed: 2300,
        skipped: 3,
        locked: 12,
        canUndo: true,
        finishedDate: '2026-10-25T10:01:00Z',
      }),
    })
  })
  await page.route(/\/api\/CaseKeyJournal\/Around/, (route) =>
    route.fulfill({
      json: {
        from: '2026-10-20T00:00:00Z',
        to: '2026-10-21T00:00:00Z',
        groups: [
          {
            name: 'Device',
            key: 'Device',
            value: 'D-9',
            truncated: true,
            rows: [
              {
                id: 1,
                referenceDate: '2026-10-20T08:00:00Z',
                responseElevation: 2,
                activationCount: 0,
                activations: '',
              },
            ],
          },
        ],
      },
    }),
  )
  await page.route(/\/api\/CaseKeyJournal\/Tags/, (route) => {
    const request = route.request()

    if (request.method() === 'GET') return route.fulfill({ json: { tag: ['mule', 'review'] } })

    const body = request.postDataJSON() as Record<string, unknown>

    tagPuts.push({ path: new URL(request.url()).pathname, body })

    const restore = Array.isArray(body.sets)

    return route.fulfill({
      json: restore
        ? { previous: [], current: body.sets, skipped: 0 }
        : {
            previous: [
              { transaction: 'tx-1', tag: ['mule'] },
              { transaction: 'tx-2', tag: [] },
            ],
            current: [
              { transaction: 'tx-1', tag: ['mule', 'review'] },
              { transaction: 'tx-2', tag: ['review'] },
            ],
            skipped: 1,
            locked: 2,
          },
    })
  })
  await page.route(/\/api\/CaseKeyJournal\/Analytics/, (route) => {
    analyticsCalls.push(journalParams(route))

    return route.fulfill({
      json: options.peersNotComputed
        ? {
            ...journalAnalytics,
            peers: { available: false, reason: 'NotComputed', comparisons: [] },
          }
        : journalAnalytics,
    })
  })
  await page.route(/\/api\/CaseKeyJournal\/Chart\//, (route) =>
    route.fulfill({
      contentType: 'image/svg+xml',
      body: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><title>chart</title></svg>',
    }),
  )
  await page.route(/\/api\/CaseKeyJournal\/Transaction(\?|$)/, (route) =>
    route.fulfill({ json: transactionCard }),
  )
  await page.route(/\/api\/CaseKeyJournal\/Activations/, (route) => {
    activationCalls.push(journalParams(route))

    return route.fulfill({ json: activationsPayload })
  })
  await page.route(/\/api\/CaseKeyJournal\/Transaction\/Activations/, (route) =>
    route.fulfill({
      json: { ...activationsPayload, cards: activationCards.filter((card) => card.anchorId === 2) },
    }),
  )
  await page.route(/\/api\/CaseKeyJournal\/Transaction\/Payload/, (route) => {
    payloadCalls.push(journalParams(route))

    return route.fulfill({ json: { id: 2, fields: { Amount: 45000, Device: 'D-9' } } })
  })
  await page.route(/\/api\/CaseKeyJournal\/Transaction\/Chart\//, (route) => {
    transactionCharts.push({
      pathname: new URL(route.request().url()).pathname,
      body: route.request().postDataJSON() as Record<string, unknown>,
    })

    return route.fulfill({
      contentType: 'image/svg+xml',
      body: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><title>chart</title></svg>',
    })
  })
  await page.route('**/api/CaseSearch/Skim', (route) => {
    skims.push(route.request().postDataJSON())

    return route.fulfill({
      json: options.skim ?? { case: rows[0], nextCaseIds: [], remaining: 1 },
    })
  })
  await page.route('**/api/CaseSearch/Run', (route) => {
    pages.push(
      new URLSearchParams(
        Object.entries(route.request().postDataJSON() as Record<string, unknown>).map(
          ([name, value]) => [name, String(value)],
        ),
      ),
    )

    const request = route.request().postDataJSON() as {
      caseWorkflowFilterGuid?: string
      skip?: number
      sort?: number
    }

    if (options.filterColumns && request.caseWorkflowFilterGuid === filter) {
      const from = request.skip ?? 0

      return route.fulfill({
        json: {
          total: filterRows.length,
          take: 100,
          skip: from,
          sort: request.sort ?? 7,
          generatedAt: '2026-10-23T10:00:00Z',
          rows: filterRows.slice(from, from + 2),
          columns: filterColumns,
          filterSorted: true,
        },
      })
    }

    const served = options.many
      ? Array.from({ length: options.many }, (_, index) =>
          row({ caseId: 9100 + index, caseKeyValue: `ACC-${9100 + index}` }),
        )
      : rows

    return route.fulfill({
      json: {
        total: served.length,
        take: 100,
        skip: 0,
        sort: 0,
        generatedAt: '2026-10-23T10:00:00Z',
        rows: served,
        columns: [],
        filterSorted: false,
      },
    })
  })
  await page.route('**/api/Completions/**', (route) => route.fulfill({ json: builderCompletions }))
  await page.route('**/api/CaseWorkflowStatus/**', (route) =>
    route.fulfill({
      json: [
        {
          guid: caseDetail.caseWorkflowStatusGuid,
          name: 'Awaiting review',
          priority: 3,
          escalationTargetCaseWorkflowStatusGuid: '44444444-4444-4444-4444-444444444444',
        },
        { guid: '44444444-4444-4444-4444-444444444444', name: 'Escalated', priority: 2 },
      ],
    }),
  )
  await page.route('**/api/RoleRegistry', (route) =>
    route.fulfill({ json: [{ guid: role, name: 'Fraud analysts' }] }),
  )
  await page.route('**/api/CaseSearchFilter/ByGuid/**', (route) =>
    route.fulfill({
      json: {
        guid: own,
        caseWorkflowGuid: workflow,
        name: 'High value',
        filterJson: JSON.stringify(emptyGroup),
        selectJson: JSON.stringify(emptyGroup),
        sharedRoleRegistryGuid: null,
        mine: true,
        version: 3,
      },
    }),
  )
  await page.route('**/api/CaseSearchFilter', (route) => {
    saves.push({ method: route.request().method(), body: route.request().postDataJSON() })

    return route.fulfill({ json: { ...(route.request().postDataJSON() as object), guid: own } })
  })
  await page.route('**/api/CaseSearchFilter/*', (route) => {
    if (route.request().method() !== 'DELETE') return route.fallback()

    saves.push({ method: 'DELETE', body: null })

    return route.fulfill({ status: 204 })
  })
  await page.route(/\/api\/CaseAnalytics\/Chart\//, (route) => {
    const chartUrl = new URL(route.request().url())

    charts.push(chartUrl)
    chartBodies.set(chartUrl, route.request().postDataJSON() ?? {})

    return route.fulfill({ contentType: 'image/svg+xml', body: chartSvg })
  })
  await page.route('**/api/CaseSummary/Waterfall', (route) =>
    route.fulfill({ contentType: 'image/svg+xml', body: chartSvg }),
  )
  await page.route(/\/api\/CaseSummary\/\d+$/, (route) => route.fulfill({ json: summary }))
  await page.route(/\/api\/CaseSimilarity\/\d+$/, (route) => route.fulfill({ json: similarity }))
  await page.route(/\/api\/CaseAnalystAssessment\/ByCaseId\/\d+$/, (route) =>
    route.fulfill({ json: { current: null, history: [] } }),
  )
  await page.route('**/api/CaseAnalytics/Summary', (route) => route.fulfill({ json: analytics }))

  return {
    pages,
    skims,
    saves,
    charts,
    chartBodies,
    journalCalls,
    analyticsCalls,
    activationCalls,
    payloadCalls,
    tagPuts,
    pinPuts,
    layoutPosts,
    jobCalls,
    holdTagJob: (state: 'Queued' | 'Running' | 'Done') => {
      jobHeld = state
    },
    transactionCharts,
    changes,
    notesPosted,
    researchPosted,
    findingsPosted,
    narrativeFixes,
    narrativeRefreshes,
    uploadsPosted,
    macrosRun,
    formsPosted,
    holdDecisions,
    tagMerges,
  }
}
