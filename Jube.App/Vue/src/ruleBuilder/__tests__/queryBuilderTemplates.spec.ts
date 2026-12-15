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
import { readFileSync } from 'node:fs'
import { createRequire } from 'node:module'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import {
  queryBuilderTemplates,
  type FilterSelectScope,
  type GroupScope,
  type OperatorSelectScope,
  type QueryBuilderTemplates,
  type RuleScope,
  type RuleValueSelectScope,
  type TemplateSettings,
} from '../queryBuilderTemplates'

type Compiled = (it: unknown) => string

const doT = createRequire(import.meta.url)('./doT.vendored.cjs') as {
  template: (text: string) => Compiled
}

const bundle = readFileSync(
  join(
    import.meta.dirname,
    '..',
    '..',
    '..',
    'public',
    'vendor',
    'query-builder',
    'query-builder.standalone.min.js',
  ),
  'utf8',
)

function stock(name: keyof QueryBuilderTemplates): Compiled {
  const match = new RegExp(`c\\.templates\\.${name}='([^']*)'`).exec(bundle)

  expect(match, `the vendored bundle declares the ${name} template`).not.toBeNull()

  return doT.template(match![1]!)
}

const icons = {
  add_group: 'icon-add-group',
  add_rule: 'icon-add-rule',
  remove_group: 'icon-remove-group',
  remove_rule: 'icon-remove-rule',
  error: 'icon-error',
}

function translate(category: unknown, key?: unknown): string {
  return key === undefined ? `[${String(category)}]` : `[${String(category)}.${String(key)}]`
}

function settings(overrides: Partial<TemplateSettings> = {}): TemplateSettings {
  return {
    allow_groups: -1,
    display_errors: true,
    display_empty_filter: true,
    select_placeholder: '------',
    optgroups: { first: 'First group', second: 'Second group' },
    ...overrides,
  }
}

function same<T>(name: keyof QueryBuilderTemplates, scope: T): void {
  const ours = (queryBuilderTemplates[name] as (it: T) => string)(scope)

  expect(ours).toBe(stock(name)(scope))
}

describe('queryBuilderTemplates', () => {
  it('supplies every template the query builder would otherwise compile from a string', () => {
    const declared = [...bundle.matchAll(/c\.templates\.(\w+)='/g)].map((match) => match[1])

    expect(Object.keys(queryBuilderTemplates).sort()).toEqual([...declared].sort())
    expect(declared).toHaveLength(5)
  })

  it.each([
    { level: 1, allow_groups: -1, display_errors: true },
    { level: 2, allow_groups: -1, display_errors: true },
    { level: 2, allow_groups: 1, display_errors: false },
    { level: 1, allow_groups: 0, display_errors: false },
  ])('renders a group as the stock template does at level $level', (variant) => {
    const scope: GroupScope = {
      group_id: 'builder_group_0',
      level: variant.level,
      conditions: ['AND', 'OR'],
      icons,
      settings: settings({
        allow_groups: variant.allow_groups,
        display_errors: variant.display_errors,
      }),
      translate,
    }

    same('group', scope)
  })

  it.each([true, false])('renders a rule as the stock template does (errors %s)', (errors) => {
    const scope: RuleScope = {
      rule_id: 'builder_rule_3',
      icons,
      settings: settings({ display_errors: errors }),
      translate,
    }

    same('rule', scope)
  })

  it.each([
    {
      name: 'without optgroups',
      filters: [
        { id: 'Amount', label: 'Amount', optgroup: null },
        { id: 'Currency', label: 'Currency', optgroup: null, icon: 'icon-currency' },
      ],
      empty: true,
    },
    {
      name: 'with optgroups',
      filters: [
        { id: 'Amount', label: 'Amount', optgroup: 'first' },
        { id: 'Currency', label: 'Currency', optgroup: 'first' },
        { id: 'Country', label: 'Country', optgroup: 'second' },
        { id: 'Channel', label: 'Channel', optgroup: null },
      ],
      empty: false,
    },
    { name: 'with no filters', filters: [], empty: true },
  ])('renders the filter select $name as the stock template does', (variant) => {
    const scope: FilterSelectScope = {
      rule: { id: 'builder_rule_1' },
      filters: variant.filters,
      icons,
      settings: settings({ display_empty_filter: variant.empty }),
      translate,
    }

    same('filterSelect', scope)
  })

  it.each([
    { name: 'with a single operator', operators: [{ type: 'equal', optgroup: null }] },
    {
      name: 'without optgroups',
      operators: [
        { type: 'equal', optgroup: null },
        { type: 'not_equal', optgroup: null, icon: 'icon-not-equal' },
      ],
    },
    {
      name: 'with optgroups',
      operators: [
        { type: 'equal', optgroup: 'first' },
        { type: 'less', optgroup: 'second' },
        { type: 'greater', optgroup: 'second' },
      ],
    },
  ])('renders the operator select $name as the stock template does', (variant) => {
    const scope: OperatorSelectScope = {
      rule: { id: 'builder_rule_2' },
      operators: variant.operators,
      icons,
      settings: settings(),
      translate,
    }

    same('operatorSelect', scope)
  })

  it.each([
    {
      name: 'single with a placeholder',
      filter: {
        multiple: false,
        placeholder: 'Choose',
        placeholder_value: '-1',
        values: [
          { value: 'GBP', label: 'Pound', optgroup: null },
          { value: 'EUR', label: 'Euro', optgroup: null },
        ],
      },
    },
    {
      name: 'multiple with optgroups',
      filter: {
        multiple: true,
        values: [
          { value: 'GB', label: 'Britain', optgroup: 'first' },
          { value: 'FR', label: 'France', optgroup: 'second' },
          { value: 'XX', label: 'Other', optgroup: null },
        ],
      },
    },
  ])('renders the value select $name as the stock template does', (variant) => {
    const scope: RuleValueSelectScope = {
      name: 'builder_rule_4_value_0',
      rule: { id: 'builder_rule_4', filter: variant.filter },
      icons,
      settings: settings(),
      translate,
    }

    same('ruleValueSelect', scope)
  })
})
