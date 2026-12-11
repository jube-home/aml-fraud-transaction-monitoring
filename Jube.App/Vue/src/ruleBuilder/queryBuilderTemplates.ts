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

export type TemplateTranslate = (category: unknown, key?: unknown) => string

export interface TemplateIcons {
  add_group: string
  add_rule: string
  remove_group: string
  remove_rule: string
  error: string
}

export interface TemplateSettings {
  allow_groups: number | boolean
  display_errors: boolean
  display_empty_filter: boolean
  select_placeholder: string
  optgroups: Record<string, unknown>
}

export interface TemplateOption {
  optgroup?: unknown
  icon?: string
}

export interface TemplateFilter extends TemplateOption {
  id: string
  label?: unknown
}

export interface TemplateOperator extends TemplateOption {
  type: string
}

export interface TemplateValue {
  value: unknown
  label: unknown
  optgroup?: unknown
}

export interface TemplateRule {
  id: string
  filter: {
    multiple?: boolean
    placeholder?: string
    placeholder_value?: unknown
    values?: TemplateValue[]
  }
}

interface TemplateScope {
  icons: TemplateIcons
  settings: TemplateSettings
  translate: TemplateTranslate
}

export interface GroupScope extends TemplateScope {
  group_id: string
  level: number
  conditions?: string[]
}

export interface RuleScope extends TemplateScope {
  rule_id: string
}

export interface FilterSelectScope extends TemplateScope {
  rule: { id: string }
  filters?: TemplateFilter[]
}

export interface OperatorSelectScope extends TemplateScope {
  rule: { id: string }
  operators: TemplateOperator[]
}

export interface RuleValueSelectScope extends TemplateScope {
  name: string
  rule: TemplateRule
}

export interface QueryBuilderTemplates {
  group: (it: GroupScope) => string
  rule: (it: RuleScope) => string
  filterSelect: (it: FilterSelectScope) => string
  operatorSelect: (it: OperatorSelectScope) => string
  ruleValueSelect: (it: RuleValueSelectScope) => string
}

function errorContainer(it: TemplateScope, indent: string, after: string): string {
  return it.settings.display_errors
    ? `${indent}<div class="error-container"><i class="${it.icons.error}"></i></div>${after}`
    : ''
}

function grouped<T extends { optgroup?: unknown }>(
  it: TemplateScope,
  items: T[] | undefined,
  option: (item: T) => string,
): string {
  let optgroup: unknown = null
  let html = ''

  for (const item of items ?? []) {
    html += '     '

    if (optgroup !== item.optgroup) {
      html += '       '

      if (optgroup !== null) html += '</optgroup>'

      html += '       '

      if ((optgroup = item.optgroup) !== null) {
        html += `         <optgroup label="${it.translate(it.settings.optgroups[optgroup as string])}">       `
      }

      html += '     '
    }

    html += `     ${option(item)}   `
  }

  return `${html}   ${optgroup !== null ? '</optgroup>' : ''} </select>`
}

function iconAttribute(item: TemplateOption): string {
  return item.icon ? `data-icon="${item.icon}"` : ''
}

function group(it: GroupScope): string {
  const addGroup =
    it.settings.allow_groups === -1 || (it.settings.allow_groups as number) >= it.level
      ? `         <button type="button" class="btn btn-xs btn-success" data-add="group">           <i class="${it.icons.add_group}"></i> ${it.translate('add_group')}         </button>       `
      : ''

  const deleteGroup =
    it.level > 1
      ? `         <button type="button" class="btn btn-xs btn-danger" data-delete="group">           <i class="${it.icons.remove_group}"></i> ${it.translate('delete_group')}         </button>       `
      : ''

  const conditions = (it.conditions ?? [])
    .map(
      (condition) =>
        `         <label class="btn btn-xs btn-primary">           <input type="radio" name="${it.group_id}_cond" value="${condition}"> ${it.translate('conditions', condition)}         </label>       `,
    )
    .join('')

  return (
    `<div id="${it.group_id}" class="rules-group-container">   <div class="rules-group-header">     <div class="btn-group pull-right group-actions">       <button type="button" class="btn btn-xs btn-success" data-add="rule">         <i class="${it.icons.add_rule}"></i> ${it.translate('add_rule')}       </button>       ` +
    `${addGroup}       ${deleteGroup}     </div>     <div class="btn-group group-conditions">       ${conditions}     </div>     ` +
    `${errorContainer(it, '       ', '     ')}   </div>   <div class=rules-group-body>     <div class=rules-list></div>   </div> </div>`
  )
}

function rule(it: RuleScope): string {
  return (
    `<div id="${it.rule_id}" class="rule-container">   <div class="rule-header">     <div class="btn-group pull-right rule-actions">       <button type="button" class="btn btn-xs btn-danger" data-delete="rule">         <i class="${it.icons.remove_rule}"></i> ${it.translate('delete_rule')}       </button>     </div>   </div>   ` +
    `${errorContainer(it, '     ', '   ')}   <div class="rule-filter-container"></div>   <div class="rule-operator-container"></div>   <div class="rule-value-container"></div> </div>`
  )
}

function filterSelect(it: FilterSelectScope): string {
  const empty = it.settings.display_empty_filter
    ? `     <option value="-1">${it.settings.select_placeholder}</option>   `
    : ''

  return (
    ` <select class="form-control" name="${it.rule.id}_filter">   ${empty}   ` +
    grouped(
      it,
      it.filters,
      (filter) =>
        `<option value="${filter.id}" ${iconAttribute(filter)}>${it.translate(filter.label)}</option>`,
    )
  )
}

function operatorSelect(it: OperatorSelectScope): string {
  const single = it.operators.length === 1

  return (
    `${single ? ` <span> ${it.translate('operators', it.operators[0]!.type)} </span> ` : ''}  <select class="form-control ${single ? 'hide' : ''}" name="${it.rule.id}_operator">   ` +
    grouped(
      it,
      it.operators,
      (operator) =>
        `<option value="${operator.type}" ${iconAttribute(operator)}>${it.translate('operators', operator.type)}</option>`,
    )
  )
}

function ruleValueSelect(it: RuleValueSelectScope): string {
  const filter = it.rule.filter
  const placeholder = filter.placeholder
    ? `     <option value="${filter.placeholder_value}" disabled selected>${filter.placeholder}</option>   `
    : ''

  return (
    ` <select class="form-control" name="${it.name}" ${filter.multiple ? 'multiple' : ''}>   ${placeholder}   ` +
    grouped(it, filter.values, (entry) => `<option value="${entry.value}">${entry.label}</option>`)
  )
}

export const queryBuilderTemplates: QueryBuilderTemplates = {
  group,
  rule,
  filterSelect,
  operatorSelect,
  ruleValueSelect,
}
