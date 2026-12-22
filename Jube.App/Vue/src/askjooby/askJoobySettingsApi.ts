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
import type { GridTone } from '../components/dataGridTypes'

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
  RoutingAndContext: 9,
  StayingOnTrail: 10,
}

export const settingType = { int: 1, decimal: 2, bool: 3, string: 4 } as const

export const settingActionKeys: Record<number, string> = {
  1: 'askJoobySettings.actions.Set',
  2: 'askJoobySettings.actions.Reset',
  3: 'askJoobySettings.actions.Revert',
}

export type SettingSource = 'Default' | 'Environment' | 'Tenant'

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
  tenantRegistryId: number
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

export const settingsKey = () => ['service', 'AskJoobySetting'] as const

export const versionsKey = (key: string) => ['service', 'AskJoobySetting', key, 'versions'] as const

export const askJoobySettingsApi = {
  list: () => useApi<AskJoobySettingList>(`${base}`),
  versions: (key: string) => useApi<AskJoobySettingVersion[]>(`${base}/${key}/Versions`),
  set: (key: string, value: string, changeNote: string, expectedVersion: number) =>
    useApi<AskJoobySetting>(`${base}/${key}`, {
      method: 'PUT',
      body: { value, changeNote, expectedVersion },
    }),
  reset: (key: string, changeNote: string, expectedVersion: number) =>
    useApi<AskJoobySetting>(`${base}/${key}/Reset`, {
      method: 'POST',
      body: { changeNote, expectedVersion },
    }),
  revert: (key: string, version: number, changeNote: string, expectedVersion: number) =>
    useApi<AskJoobySetting>(`${base}/${key}/Revert`, {
      method: 'POST',
      body: { version, changeNote, expectedVersion },
    }),
}

export function isOverridden(setting: AskJoobySetting): boolean {
  return setting.source === 'Tenant'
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

export function matchesFilter(setting: AskJoobySetting, filter: string, category = ''): boolean {
  const text = filter.trim().toLowerCase()

  return (
    text === '' ||
    `${setting.key} ${setting.label} ${setting.description} ${category}`
      .toLowerCase()
      .includes(text)
  )
}

export function categoryOf(setting: AskJoobySetting): SettingCategory | undefined {
  return settingCategories.find((category) => settingCategoryIds[category] === setting.categoryId)
}

export type AskJoobySettingAddress = { kind: 'list' } | { kind: 'setting'; key: string }

export function encodeSettingAddress(address: AskJoobySettingAddress): string {
  return address.kind === 'setting' ? `setting:${encodeURIComponent(address.key)}` : ''
}

export function decodeSettingAddress(text: string | undefined): AskJoobySettingAddress {
  const [kind, key] = (text ?? '').split(':')

  if (kind !== 'setting' || !key) return { kind: 'list' }

  try {
    return { kind: 'setting', key: decodeURIComponent(key) }
  } catch {
    return { kind: 'list' }
  }
}

export function sourceTone(source: SettingSource): GridTone {
  return source === 'Tenant' ? 'warning' : source === 'Environment' ? 'info' : 'neutral'
}

export function storedOf(setting: AskJoobySetting): string {
  if (setting.typeId === settingType.bool)
    return setting.effectiveValue === 'True' ? 'True' : 'False'

  return setting.effectiveValue ?? ''
}

export function rangeText(setting: AskJoobySetting): string {
  if (setting.min === null || setting.max === null) return ''

  return `${setting.min} - ${setting.max}${setting.unit ? ` ${setting.unit}` : ''}`
}

export interface VersionRow {
  version: number
  versionText: string
  actionText: string
  valueText: string
  scopeText?: string
  createdUser: string
  whenText: string
  changeNote: string
  revertable: boolean
  detail?: string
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

export function formatWhen(value: string | null, format: (date: Date) => string): string {
  if (value === null) return ''

  const date = new Date(value)

  return Number.isNaN(date.getTime()) ? value : format(date)
}
