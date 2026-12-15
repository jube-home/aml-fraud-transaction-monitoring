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

export type DurationUnit = 'minutes' | 'hours' | 'days'

export interface SimpleDuration {
  amount: number
  unit: DurationUnit
}

export const durationUnits: DurationUnit[] = ['minutes', 'hours', 'days']

const secondsPer: Record<DurationUnit, number> = { minutes: 60, hours: 3600, days: 86400 }

export const maximumAmount = 9999

export function toIsoDuration(amount: number, unit: DurationUnit): string | null {
  if (!Number.isInteger(amount) || amount < 1 || amount > maximumAmount) return null

  switch (unit) {
    case 'minutes':
      return `PT${amount}M`
    case 'hours':
      return `PT${amount}H`
    default:
      return `P${amount}D`
  }
}

const pattern = /^P(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$/

export function fromIsoDuration(iso: string | null | undefined): SimpleDuration | null {
  const match = pattern.exec((iso ?? '').trim())

  if (match === null) return null

  const [days, hours, minutes, seconds] = [1, 2, 3, 4].map((index) => Number(match[index] ?? 0))
  const total = days! * 86400 + hours! * 3600 + minutes! * 60 + seconds!

  if (total === 0) return null

  for (const unit of ['days', 'hours', 'minutes'] as const) {
    if (total % secondsPer[unit] === 0) return { amount: total / secondsPer[unit], unit }
  }

  return null
}
