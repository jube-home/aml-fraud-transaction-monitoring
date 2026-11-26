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
import type { Page } from '@playwright/test'

export type ModelField = { name: string; type: string } & Record<string, unknown>

export interface ModelOverrides {
  area: string
  endpoint?: string
  operations?: string[]
  groups?: Record<string, unknown>[]
  editors?: unknown[]
  listColumns?: Record<string, unknown>[]
  approval?: { kind: number; historyRoute: string } | null
  roles?: { endpoint: string; parentKey: string } | null
  children?: {
    area: string
    label: string
    hub: string
    order: number
    parentKey: string
    parentField: 'id' | 'guid'
    listRoute: string
  }[]
  keys?: { id: string; parent: string | null; naturalKey: string | null }
  fields?: ModelField[]
  lockFields?: string[]
  values?: {
    area: string
    endpoint: string
    parentField: string
    parentKind: number
    fields: { field: string; title: string; type: 'string' | 'number' }[]
  } | null
}

export function formField(overrides: Record<string, unknown>) {
  return {
    name: 'name',
    label: 'Name',
    description: '',
    type: 'string',
    nullable: true,
    required: false,
    minLength: null,
    maxLength: null,
    min: null,
    max: null,
    exclusiveMin: false,
    exclusiveMax: false,
    patterns: [],
    options: [],
    group: 'Identity',
    order: 10,
    widget: 'default',
    span: 1,
    readOnly: false,
    placeholder: null,
    help: null,
    editor: null,
    lookup: null,
    newDefault: null,
    visibleWhen: [],
    requiredWhen: [],
    enabledWhen: [],
    ...overrides,
  }
}

function fieldOf(field: ModelField, index: number) {
  return formField({ label: field.name, group: '', order: (index + 1) * 10, ...field })
}

export const identityGroup = {
  path: 'Identity',
  label: 'Identity',
  order: 10,
  collapsed: false,
  widget: 'default',
}

export const nameListColumn = {
  field: 'name',
  title: 'Name',
  order: 10,
  sortable: true,
  filterable: true,
  hidden: false,
}

export function modelOf(overrides: ModelOverrides) {
  return {
    area: overrides.area,
    endpoint: overrides.endpoint ?? `/api/${overrides.area}`,
    operations: overrides.operations ?? ['list', 'read', 'create', 'update', 'delete'],
    approval: overrides.approval ?? null,
    roles: overrides.roles ?? null,
    values: overrides.values ?? null,
    keys: overrides.keys ?? { id: 'id', parent: null, naturalKey: null },
    children: overrides.children ?? [],
    editors: overrides.editors ?? [],
    lockFields: overrides.lockFields ?? [],
    groups: overrides.groups ?? [],
    fields: (overrides.fields ?? []).map((field, index) => fieldOf(field, index)),
    listColumns: overrides.listColumns ?? [],
  }
}

export async function stubFormModels(page: Page, models: ReturnType<typeof modelOf>[]) {
  await page.route('**/api/FormModel', (route) => route.fulfill({ json: models }))
}

export function identityModelOf(overrides: ModelOverrides) {
  return modelOf({
    groups: [identityGroup],
    listColumns: [nameListColumn],
    ...overrides,
    fields: (overrides.fields ?? []).map((field) => ({ group: 'Identity', ...field })),
  })
}
