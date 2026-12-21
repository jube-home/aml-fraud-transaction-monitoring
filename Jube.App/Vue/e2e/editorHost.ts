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
import { expect, type Page } from '@playwright/test'
import {
  formField,
  identityGroup,
  modelOf,
  nameListColumn,
  stubFormModels,
  type ModelField,
} from './formModels'

export type HostEditor = 'rule' | 'case' | 'exhaustive' | 'datasource' | 'caseSql' | 'caseTemplate'

export interface HostOptions {
  editor: HostEditor
  parseType?: number
  values?: Record<string, unknown>
}

export interface Sent {
  method: string
  path: string
  body: Record<string, unknown>
}

const claimed = (name: string, editor: string, type = 'string', order = 50) =>
  formField({ name, label: name, type, order, editor })

const editorFields: Record<HostEditor, ModelField[]> = {
  rule: [
    claimed('functionScript', 'ruleBuilder'),
    claimed('builderText', 'ruleBuilder', 'string', 51),
    claimed('builderJson', 'ruleBuilder', 'string', 52),
    claimed('scriptType', 'ruleBuilder', 'integer', 53),
  ],
  case: [claimed('selectJson', 'caseFilter'), claimed('filterJson', 'caseFilter', 'string', 51)],
  exhaustive: [
    claimed('filterJson', 'exhaustiveFilter'),
    claimed('dataSourceId', 'exhaustiveFilter', 'integer', 53),
    claimed('csvId', 'exhaustiveFilter', 'integer', 54),
    claimed('jsonId', 'exhaustiveFilter', 'integer', 55),
  ],
  datasource: [
    claimed('command', 'datasource'),
    claimed('includeGrid', 'datasource', 'boolean', 51),
    claimed('displayKindId', 'datasource', 'integer', 52),
    claimed('templateText', 'datasource', 'string', 53),
    claimed('mapping', 'datasource', 'json', 54),
    claimed('gridHidden', 'datasource', 'json', 55),
  ],
  caseSql: [claimed('sql', 'caseSql')],
  caseTemplate: [claimed('html', 'caseTemplate')],
}

function editorsOf(options: HostOptions) {
  if (options.editor === 'rule') {
    return [
      {
        kind: 'ruleBuilder',
        parseType: options.parseType ?? 5,
        roles: {
          coder: 'functionScript',
          builder: 'builderText',
          builderJson: 'builderJson',
          scriptType: 'scriptType',
        },
      },
    ]
  }

  if (options.editor === 'case') {
    return [
      {
        kind: 'caseFilter',
        parseType: null,
        roles: { select: 'selectJson', filter: 'filterJson' },
      },
    ]
  }

  if (options.editor === 'exhaustive') {
    return [
      {
        kind: 'exhaustiveFilter',
        parseType: null,
        roles: { filterJson: 'filterJson' },
        reads: { source: 'dataSourceId', csv: 'csvId', json: 'jsonId' },
      },
    ]
  }

  if (options.editor === 'caseSql') {
    return [{ kind: 'caseSql', parseType: null, roles: { sql: 'sql' }, reads: {} }]
  }

  if (options.editor === 'caseTemplate') {
    return [{ kind: 'caseTemplate', parseType: null, roles: { html: 'html' }, reads: {} }]
  }

  return [
    {
      kind: 'datasource',
      parseType: null,
      roles: {
        command: 'command',
        displayKind: 'displayKindId',
        grid: 'includeGrid',
        template: 'templateText',
        mapping: 'mapping',
        gridHidden: 'gridHidden',
      },
      reads: {},
    },
  ]
}

const record = (options: HostOptions) => ({
  id: 7,
  name: 'alpha',
  active: true,
  locked: false,
  entityAnalysisModelId: 1,
  functionScript: '',
  builderText: '',
  builderJson: '',
  scriptType: 1,
  selectJson: '',
  filterJson: '',
  dataSourceId: 1,
  csvId: null,
  jsonId: null,
  command: '',
  includeGrid: false,
  displayKindId: 0,
  templateText: '',
  mapping: [],
  gridHidden: [],
  sql: '',
  html: '',
  guid: '00000000-0000-0000-0000-000000000007',
  version: 3,
  ...options.values,
})

export async function stubEditorHost(page: Page, options: HostOptions) {
  const sent: Sent[] = []
  const model = modelOf({
    area: 'OpenTelemetryLogCounter',
    keys: { id: 'id', parent: 'entityAnalysisModelId', naturalKey: 'name' },
    editors: editorsOf(options),
    lockFields: ['locked'],
    groups: [identityGroup],
    fields: [
      formField({ name: 'name', label: 'Name', required: true, maxLength: 256 }),
      formField({ name: 'id', label: 'Id', type: 'integer', order: 90, readOnly: true }),
      ...editorFields[options.editor],
    ],
    listColumns: [
      nameListColumn,
      { field: 'id', title: 'Id', order: 0, sortable: true, filterable: true, hidden: true },
    ],
  })

  await page.route('**/api/Me', (route) =>
    route.fulfill({
      json: {
        userName: 'alex',
        landlord: true,
        permissions: [],
        tenantRegistryId: 1,
        canChangePassword: true,
        askJoobyInference: true,
        sessionExpiry: null,
      },
    }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/TenantRegistry/ByFilter*', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Tenant one' }] }),
  )
  await page.route('**/api/TenantRegistry/1', (route) =>
    route.fulfill({ json: { id: 1, name: 'Tenant one' } }),
  )
  await stubFormModels(page, [model])
  await page.route('**/api/OpenTelemetryLogCounter**', (route) => {
    const request = route.request()
    const url = new URL(request.url())

    if (request.method() === 'GET') {
      return route.fulfill({
        json: url.pathname === '/api/OpenTelemetryLogCounter' ? [record(options)] : record(options),
      })
    }

    const body = JSON.parse(request.postData() ?? '{}') as Record<string, unknown>

    sent.push({ method: request.method(), path: url.pathname, body })

    return route.fulfill({ json: { ...record(options), ...body } })
  })
  await page.route('**/api/EntityApproval/Status**', (route) =>
    route.fulfill({ status: 404, body: '' }),
  )
  await page.route('**/api/Completions/**', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/CaseWorkflowStatus/**', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/RuleVocabulary/**', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/QueryBuilder/Operators', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/Parser', (route) => route.fulfill({ json: { message: 'Compiled' } }))

  return sent
}

export async function openEditorHost(page: Page) {
  await page.goto('/administration/telemetry')
  await expect(page.getByTestId('crud-panel')).toBeVisible()
  await page.locator('.tabulator-row').first().getByTestId('grid-action-open').click()
}
