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

import type { PlanStep, PlanStepStatus, PlanView } from './types'

export interface PlanTiming {
  current: number | null
  since: number
  spent: Record<number, number>
}

export const emptyTiming = (): PlanTiming => ({ current: null, since: 0, spent: {} })

export function advanceTiming(timing: PlanTiming, current: number | null, at: number): PlanTiming {
  if (current === timing.current || Number.isNaN(at)) return timing

  const spent = { ...timing.spent }

  if (timing.current !== null)
    spent[timing.current] = (spent[timing.current] ?? 0) + Math.max(0, at - timing.since)

  return { current, since: at, spent }
}

export function timingOf(events: { current: number | null; at: number }[]): PlanTiming {
  return events.reduce(
    (timing, event) => advanceTiming(timing, event.current, event.at),
    emptyTiming(),
  )
}

export function secondsOn(timing: PlanTiming, step: number, at: number | null): number | null {
  const running = timing.current === step && at !== null ? Math.max(0, at - timing.since) : null
  const spent = timing.spent[step]

  if (running === null && spent === undefined) return null

  return Math.round(((spent ?? 0) + (running ?? 0)) / 1000)
}

export function doneCount(plan: PlanView): number {
  return plan.steps.filter((step) => step.status === 'done' || step.status === 'skipped').length
}

export function currentStep(plan: PlanView): PlanStep | undefined {
  return plan.steps.find((step) => step.number === plan.current)
}

const stepClasses: Record<PlanStepStatus, string> = {
  pending: 'step',
  in_progress: 'step step-primary',
  done: 'step step-primary',
  blocked: 'step step-error',
  skipped: 'step',
  returned: 'step step-warning',
}

export function stepClass(status: PlanStepStatus): string {
  return stepClasses[status]
}
