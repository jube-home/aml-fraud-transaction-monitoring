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

export interface EnvironmentSettingInstance {
  instance: string
  reportedDate: string
  settingCount: number
  overrideCount: number
}

export interface EnvironmentSetting {
  guid: string
  instance: string
  key: string
  value: string | null
  sourceId: number
  overrideValue: string | null
  reportedDate: string
  version: number
  updatedDate: string | null
  updatedUser: string | null
}

export interface EnvironmentSettingOverrideRequest {
  instance: string
  key: string
  overrideValue: string | null
  allInstances: boolean
  version: number | null
}

export const environmentSettingKey = ['service', 'EnvironmentSetting'] as const
export const environmentInstancesKey = [...environmentSettingKey, 'Instances'] as const
export const environmentSettingsKey = (instance: string) =>
  [...environmentSettingKey, 'List', instance] as const
export const overrideLimit = 4000
export const settingsRefreshInterval = 15_000

const base = '/api/EnvironmentSetting'

export const environmentSettingApi = {
  instances: () => useApi<EnvironmentSettingInstance[]>(`${base}/Instances`),
  list: (instance: string) => useApi<EnvironmentSetting[]>(base, { query: { instance } }),
  set: (request: EnvironmentSettingOverrideRequest) =>
    useApi<EnvironmentSetting>(base, { method: 'PUT', body: request }),
}

export const sourceDefault = 1
export const sourceEnvironment = 2
export const sourceOverride = 3

export function sourceLabelKey(sourceId: number): string {
  return `environmentSettings.sources.${sourceId}`
}

export function sourceTone(sourceId: number): GridTone {
  return sourceId === sourceOverride
    ? 'warning'
    : sourceId === sourceEnvironment
      ? 'info'
      : 'neutral'
}

export function overrideReady(text: string): boolean {
  return text.length > 0 && text.length <= overrideLimit
}

export function overrideRequest(
  setting: Pick<EnvironmentSetting, 'instance' | 'key' | 'version'>,
  text: string | null,
  allInstances: boolean,
): EnvironmentSettingOverrideRequest {
  return {
    instance: setting.instance,
    key: setting.key,
    overrideValue: text,
    allInstances,
    version: setting.version,
  }
}

export function instanceLabel(
  instance: EnvironmentSettingInstance,
  t: (key: string, named?: Record<string, unknown>) => string,
): string {
  return t('environmentSettings.instanceOption', {
    instance: instance.instance,
    settings: instance.settingCount,
    overrides: instance.overrideCount,
  })
}

export type EnvironmentSettingAddress =
  { kind: 'list' } | { kind: 'setting'; instance: string; key: string }

export function encodeEnvironmentSettingAddress(address: EnvironmentSettingAddress): string {
  return address.kind === 'setting'
    ? `setting:${encodeURIComponent(address.instance)}:${encodeURIComponent(address.key)}`
    : ''
}

export function decodeEnvironmentSettingAddress(
  text: string | undefined,
): EnvironmentSettingAddress {
  const [kind, instance, key] = (text ?? '').split(':')

  if (kind !== 'setting' || !instance || !key) return { kind: 'list' }

  try {
    return { kind: 'setting', instance: decodeURIComponent(instance), key: decodeURIComponent(key) }
  } catch {
    return { kind: 'list' }
  }
}
