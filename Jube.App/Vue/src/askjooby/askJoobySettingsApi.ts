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

import { useApi } from '../api/useApi'

export const readSettingsPermission = 87
export const writeSettingsPermission = 88
export const settingsPermissions = [readSettingsPermission, writeSettingsPermission]

export const settingCategories = [
  'TurnLimits',
  'Retrieval',
  'RoutingAndContext',
  'StayingOnTrail',
  'Validation',
  'ModelBehaviour',
  'RateLimits',
  'Tools',
  'ChatAudit',
  'Infrastructure',
] as const

export type SettingCategory = (typeof settingCategories)[number]

export const settingCategoryIds: Record<SettingCategory, number> = {
  TurnLimits: 1,
  Retrieval: 2,
  Validation: 3,
  ModelBehaviour: 4,
  RateLimits: 5,
  Tools: 6,
  ChatAudit: 7,
  Infrastructure: 8,
  RoutingAndContext: 9,
  StayingOnTrail: 10,
}

export const settingType = { int: 1, decimal: 2, bool: 3, string: 4 } as const

export const settingActionKeys: Record<number, string> = {
  1: 'askJoobySettings.actions.Set',
  2: 'askJoobySettings.actions.Reset',
  3: 'askJoobySettings.actions.Revert',
}

export type SettingSource = 'Default' | 'Environment' | 'Global' | 'Tenant'

export interface AskJoobySetting {
  key: string
  categoryId: number
  label: string
  description: string
  typeId: number
  unit: string
  min: string | null
  max: string | null
  default: string | null
  effectiveValue: string | null
  source: SettingSource
  tenantValue: string | null
  globalValue: string | null
  environmentValue: string | null
  overrideModeId: number
  restartRequired: boolean
  secret: boolean
  isSet: boolean
  version: number
  latestVersion: number
  note: 'None' | 'InvalidIgnored' | 'AboveCeilingIgnored'
  editable: boolean
  ceiling: string | null
}

export interface AskJoobySettingList {
  scope: 'Global' | 'Tenant'
  tenantRegistryId: number | null
  canWrite: boolean
  landlord: boolean
  cacheSeconds: number
  settings: AskJoobySetting[]
}

export interface AskJoobySettingVersion {
  version: number
  actionId: number
  value: string | null
  revertedFromVersion: number | null
  changeNote: string | null
  createdUser: string | null
  createdDate: string | null
}

const base = '/api/AskJoobySetting'

export const settingsKey = (tenant: number | null) =>
  ['service', 'AskJoobySetting', tenant] as const

export const versionsKey = (tenant: number | null, key: string) =>
  ['service', 'AskJoobySetting', tenant, key, 'versions'] as const

function scopePath(tenant: number | null): string {
  return tenant === null ? '' : `/ByTenantRegistryId/${tenant}`
}

function scopeBody(tenant: number | null): { tenantRegistryId?: number } {
  return tenant === null ? {} : { tenantRegistryId: tenant }
}

export const askJoobySettingsApi = {
  list: (tenant: number | null) => useApi<AskJoobySettingList>(`${base}${scopePath(tenant)}`),
  versions: (tenant: number | null, key: string) =>
    useApi<AskJoobySettingVersion[]>(`${base}/${key}/Versions${scopePath(tenant)}`),
  set: (
    tenant: number | null,
    key: string,
    value: string,
    changeNote: string,
    expectedVersion: number,
  ) =>
    useApi<AskJoobySetting>(`${base}/${key}`, {
      method: 'PUT',
      body: { value, changeNote, expectedVersion, ...scopeBody(tenant) },
    }),
  reset: (tenant: number | null, key: string, changeNote: string, expectedVersion: number) =>
    useApi<AskJoobySetting>(`${base}/${key}/Reset`, {
      method: 'POST',
      body: { changeNote, expectedVersion, ...scopeBody(tenant) },
    }),
  revert: (
    tenant: number | null,
    key: string,
    version: number,
    changeNote: string,
    expectedVersion: number,
  ) =>
    useApi<AskJoobySetting>(`${base}/${key}/Revert`, {
      method: 'POST',
      body: { version, changeNote, expectedVersion, ...scopeBody(tenant) },
    }),
}

export function isOverridden(setting: AskJoobySetting): boolean {
  return setting.source === 'Tenant' || setting.source === 'Global'
}

export function groupByCategory(
  settings: AskJoobySetting[],
): { category: SettingCategory; items: AskJoobySetting[] }[] {
  return settingCategories
    .map((category) => ({
      category,
      items: settings.filter((setting) => setting.categoryId === settingCategoryIds[category]),
    }))
    .filter((group) => group.items.length > 0)
}

export function matchesFilter(setting: AskJoobySetting, filter: string): boolean {
  const text = filter.trim().toLowerCase()

  return (
    text === '' ||
    `${setting.key} ${setting.label} ${setting.description}`.toLowerCase().includes(text)
  )
}

export function draftIssue(
  setting: AskJoobySetting,
  draft: string,
): 'empty' | 'notNumber' | 'low' | 'high' | 'ceiling' | null {
  const text = draft.trim()

  if (setting.typeId === settingType.bool)
    return text === 'True' || text === 'False' ? null : 'empty'

  if (text === '') return 'empty'

  if (setting.typeId === settingType.string) return null

  const number = Number(text)

  if (!Number.isFinite(number) || (setting.typeId === settingType.int && !Number.isInteger(number)))
    return 'notNumber'

  if (setting.min !== null && number < Number(setting.min)) return 'low'

  if (setting.max !== null && number > Number(setting.max)) return 'high'

  if (setting.ceiling !== null && number > Number(setting.ceiling)) return 'ceiling'

  return null
}
