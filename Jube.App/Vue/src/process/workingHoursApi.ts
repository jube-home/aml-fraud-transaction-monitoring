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

export const workingHoursPermission = 85
export const maximumPeriods = 28
export const maximumHolidays = 500
export const weekdayOrder = [1, 2, 3, 4, 5, 6, 0] as const

export interface WorkingPeriod {
  dayOfWeek: number
  start: string
  end: string
}

export interface Holiday {
  date: string
  name: string
}

export interface WorkingCalendar {
  timeZoneId: string
  days: WorkingPeriod[]
  holidays: Holiday[]
  isDefault: boolean
}

export type WorkingHoursIssue =
  'zone' | 'none' | 'time' | 'overlap' | 'holidayDate' | 'holidayName' | 'holidayRepeat'

const base = '/api/WorkingCalendar'

export const workingHoursKey = ['service', 'WorkingCalendar'] as const

export const workingHoursApi = {
  get: () => useApi<WorkingCalendar>(base),
  save: (calendar: WorkingCalendar) =>
    useApi<WorkingCalendar>(base, {
      method: 'PUT',
      body: { timeZoneId: calendar.timeZoneId, days: calendar.days, holidays: calendar.holidays },
    }),
}

const timePattern = /^([01]\d|2[0-3]):[0-5]\d$/

export function minutesOf(text: string, allowMidnightEnd = false): number | null {
  if (allowMidnightEnd && text === '24:00') return 1440

  if (!timePattern.test(text)) return null

  return Number(text.slice(0, 2)) * 60 + Number(text.slice(3))
}

export function newPeriod(dayOfWeek: number): WorkingPeriod {
  return { dayOfWeek, start: '09:00', end: '17:00' }
}

export function workingHoursIssues(calendar: WorkingCalendar): WorkingHoursIssue[] {
  const issues = new Set<WorkingHoursIssue>()

  if (calendar.timeZoneId.trim() === '') issues.add('zone')

  if (calendar.days.length === 0) issues.add('none')

  for (const day of weekdayOrder) {
    const spans: [number, number][] = []

    for (const period of calendar.days.filter((d) => d.dayOfWeek === day)) {
      const start = minutesOf(period.start)
      const end = minutesOf(period.end, true)

      if (start === null || end === null || end <= start) {
        issues.add('time')

        continue
      }

      spans.push([start, end])
    }

    spans.sort((a, b) => a[0] - b[0])

    for (let index = 1; index < spans.length; index++) {
      if (spans[index]![0] < spans[index - 1]![1]) issues.add('overlap')
    }
  }

  const seen = new Set<string>()

  for (const holiday of calendar.holidays) {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(holiday.date) || Number.isNaN(Date.parse(holiday.date)))
      issues.add('holidayDate')

    if (holiday.name.trim() === '') issues.add('holidayName')

    if (seen.has(holiday.date)) issues.add('holidayRepeat')

    seen.add(holiday.date)
  }

  return [...issues]
}

export function knownTimeZones(): string[] {
  const supported = (Intl as unknown as { supportedValuesOf?: (key: string) => string[] })
    .supportedValuesOf

  const zones = typeof supported === 'function' ? supported('timeZone') : []

  return zones.includes('UTC') ? zones : ['UTC', ...zones]
}
