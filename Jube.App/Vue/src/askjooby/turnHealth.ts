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

export type HealthLevel = 'OnTrack' | 'Watching' | 'OffTrack'

export type EffortGrade = 'Proportionate' | 'Heavy' | 'Extreme'

export type HealthAdvice = 'Continue' | 'AnswerNow' | 'Narrow' | 'StopDelegating'

export interface TurnHealthReason {
  code: string
  severity: HealthLevel
  value: number
  limit: number
  text: string
  subject: string
}

export interface TurnHealthMeter {
  key: string
  used: number
  limit: number
  percent: number
}

export interface TurnHealthMeasure {
  code: string
  value: number
  heavy: number
  grade: EffortGrade
}

export interface TurnHealth {
  level: HealthLevel
  effort: EffortGrade
  advice: HealthAdvice
  summary: string
  reasons: TurnHealthReason[]
  meters: TurnHealthMeter[]
  peakLevel: HealthLevel
  peakEffort: EffortGrade
  measures?: TurnHealthMeasure[]
}

type Translate = (key: string, params?: Record<string, unknown>) => string

export function isQuiet(health: Pick<TurnHealth, 'level' | 'effort'>): boolean {
  return health.level === 'OnTrack' && health.effort === 'Proportionate'
}

export function levelClass(level: HealthLevel): string {
  if (level === 'OffTrack') return 'badge-error'

  return level === 'Watching' ? 'badge-warning' : 'badge-success'
}

export function effortClass(effort: EffortGrade): string {
  if (effort === 'Extreme') return 'badge-error badge-outline border-error text-base-content'

  return effort === 'Heavy'
    ? 'badge-warning badge-outline border-warning text-base-content'
    : 'badge-ghost'
}

export function meterClass(percent: number, offTrackPercent = 90, watchPercent = 60): string {
  if (percent >= offTrackPercent) return 'progress-error'

  return percent >= watchPercent ? 'progress-warning' : 'progress-success'
}

export const healthLevels: HealthLevel[] = ['OnTrack', 'Watching', 'OffTrack']

export const effortGrades: EffortGrade[] = ['Proportionate', 'Heavy', 'Extreme']

export function levelRank(level: HealthLevel): number {
  return healthLevels.indexOf(level) + 1
}

export function effortRank(effort: EffortGrade): number {
  return effortGrades.indexOf(effort) + 1
}

export function measurePercent(measure: TurnHealthMeasure): number {
  return measure.heavy > 0 ? Math.min(100, Math.round((measure.value * 100) / measure.heavy)) : 0
}

export function measureClass(grade: EffortGrade): string {
  if (grade === 'Extreme') return 'progress-error'

  return grade === 'Heavy' ? 'progress-warning' : 'progress-success'
}

export function visibleMeters(health: Pick<TurnHealth, 'meters'>): TurnHealthMeter[] {
  return health.meters.filter((meter) => meter.limit > 0 && meter.used > 0)
}

export function meterValue(meter: TurnHealthMeter): string {
  const unit = meter.key === 'Elapsed' ? 's' : ''

  return `${meter.used.toLocaleString('en-US')}${unit} / ${meter.limit.toLocaleString('en-US')}${unit}`
}

export function reasonText(t: Translate, reason: TurnHealthReason): string {
  const meter = reason.subject === '' ? '' : t(`turnHealth.meters.${reason.subject}`)
  const percent = reason.limit > 0 ? Math.round((reason.value * 100) / reason.limit) : 0

  return t(`turnHealth.reasons.${reason.code}`, {
    value: reason.value.toLocaleString('en-US'),
    limit: reason.limit.toLocaleString('en-US'),
    meter,
    percent,
  })
}
