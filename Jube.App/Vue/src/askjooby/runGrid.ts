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

import type { GridColumn } from '../components/dataGridTypes'
import type { GridSummaryFact, GridSummaryStat } from '../components/gridRowSummaryTypes'
import { effortClass, levelClass } from './turnHealth'
import {
  duration,
  healthClass,
  planProgress,
  runStateIds,
  runStateNames,
  stateClass,
  tokens,
  type RunFilter,
  type RunRow,
} from './askJoobyRunMonitorApi'

export interface RunsView {
  applied: RunFilter
  cursors: (number | null)[]
}

export interface RunGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  landlord: boolean
  when: (value: string | null) => string
  runHref: (rootRunId: number) => string
  processHref: (processInstanceId: number) => string
  open: (rootRunId: number) => void
  openProcess: (processInstanceId: number) => void
}

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

function link(
  className: string,
  text: string,
  href: string,
  testid: string,
  run: () => void,
): HTMLElement {
  const anchor = element('a', className, text)

  anchor.setAttribute('href', href)
  anchor.dataset.testid = testid
  anchor.addEventListener('click', (event) => {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return

    event.preventDefault()
    run()
  })

  return anchor
}

export function startedCell(row: RunRow, context: RunGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight whitespace-nowrap')

  holder.append(element('span', '', context.when(row.createdDate)))
  holder.append(element('span', 'text-xs text-base-content/70', row.createdUser ?? ''))

  if (context.landlord && row.tenantName) {
    const tenant = element('span', 'text-xs text-base-content/70', row.tenantName)

    tenant.dataset.testid = `runs-tenant-${row.rootRunId}`
    holder.append(tenant)
  }

  return holder
}

export function askCell(row: RunRow, context: RunGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col items-start py-0.5 leading-tight whitespace-normal')

  holder.append(
    link('link', row.ask, context.runHref(row.rootRunId), `runs-open-${row.rootRunId}`, () =>
      context.open(row.rootRunId),
    ),
  )

  const processInstanceId = row.processInstanceId

  if (processInstanceId !== null) {
    holder.append(
      link(
        'link text-xs text-base-content/70',
        context.t('askJoobyRuns.detail.fromProcess', { id: processInstanceId }),
        context.processHref(processInstanceId),
        `runs-process-${row.rootRunId}`,
        () => context.openProcess(processInstanceId),
      ),
    )
  }

  return holder
}

export function agentCell(row: RunRow, context: RunGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight')

  holder.append(element('span', '', row.agent ?? ''))

  if (row.routingStage) {
    holder.append(
      element(
        'span',
        'text-xs text-base-content/60',
        context.t(`askJoobyRuns.stages.${row.routingStage}`),
      ),
    )
  }

  return holder
}

export function stateCell(row: RunRow, context: RunGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col items-start gap-0.5 py-0.5 leading-tight')
  const badge = element(
    'span',
    `badge badge-sm whitespace-nowrap ${stateClass(row.stateId)}`,
    context.t(`askJoobyRuns.states.${runStateNames[row.stateId]}`),
  )

  badge.dataset.testid = `runs-state-${row.rootRunId}`
  holder.append(badge)

  if (row.stopReason && row.stateId !== runStateIds.Completed) {
    holder.append(
      element(
        'span',
        'text-xs text-base-content/70',
        context.t(`askJoobyRuns.stopReasons.${row.stopReason}`),
      ),
    )
  }

  return holder
}

export function tokensText(row: RunRow): string {
  return `${tokens(row.inputTokens)} / ${tokens(row.outputTokens)} / ${tokens(row.cachedInputTokens)}`
}

export function costText(value: unknown): string {
  return typeof value === 'number' ? value.toFixed(4) : ''
}

export function planCell(row: RunRow, context: RunGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight whitespace-nowrap')

  holder.append(element('span', '', planProgress(row)))

  if (row.offPlan > 0) {
    holder.append(
      element(
        'span',
        'text-xs text-error',
        context.t('askJoobyRuns.offPlan', { count: row.offPlan }),
      ),
    )
  }

  return holder
}

export function turnHealthCell(row: RunRow, context: RunGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col gap-0.5 py-0.5 leading-tight')
  const chips = element('div', 'flex flex-wrap gap-1')

  chips.dataset.testid = `runs-turn-health-${row.rootRunId}`
  chips.append(
    element(
      'span',
      `badge badge-sm whitespace-nowrap ${levelClass(row.healthLevel)}`,
      context.t(`turnHealth.levels.${row.healthLevel}`),
    ),
  )

  if (row.healthEffort !== 'Proportionate') {
    chips.append(
      element(
        'span',
        `badge badge-sm whitespace-nowrap ${effortClass(row.healthEffort)}`,
        context.t(`turnHealth.efforts.${row.healthEffort}`),
      ),
    )
  }

  holder.append(chips)

  if (row.peakHealthLevel !== row.healthLevel) {
    holder.append(
      element(
        'span',
        'text-xs text-base-content/70',
        context.t('turnHealth.peakLevel', {
          level: context.t(`turnHealth.levels.${row.peakHealthLevel}`),
        }),
      ),
    )
  }

  return holder
}

export function healthCell(row: RunRow, context: RunGridContext): HTMLElement {
  const holder = element('div', 'flex flex-wrap gap-1 py-0.5')

  for (const flag of row.health) {
    const badge = element(
      'span',
      `badge badge-sm whitespace-nowrap ${healthClass(flag)}`,
      context.t(`askJoobyRuns.health.${flag}`),
    )

    badge.dataset.testid = `runs-health-${row.rootRunId}-${flag}`
    holder.append(badge)
  }

  return holder
}

export function runColumns(context: RunGridContext): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'createdDate',
      title: t('askJoobyRuns.col.started'),
      width: 170,
      draw: (row) => startedCell(row as RunRow, context),
    },
    {
      field: 'ask',
      title: t('askJoobyRuns.col.ask'),
      minWidth: 280,
      draw: (row) => askCell(row as RunRow, context),
    },
    {
      field: 'agent',
      title: t('askJoobyRuns.col.agent'),
      width: 180,
      draw: (row) => agentCell(row as RunRow, context),
    },
    {
      field: 'state',
      title: t('askJoobyRuns.col.state'),
      width: 150,
      draw: (row) => stateCell(row as RunRow, context),
    },
    {
      field: 'durationMs',
      title: t('askJoobyRuns.col.duration'),
      width: 120,
      type: 'number',
      format: (value) => duration(typeof value === 'number' ? value : null),
    },
    {
      field: 'inputTokens',
      title: t('askJoobyRuns.col.tokens'),
      width: 200,
      draw: (row) => element('span', 'text-xs whitespace-nowrap', tokensText(row as RunRow)),
    },
    {
      field: 'cost',
      title: t('askJoobyRuns.col.cost'),
      width: 100,
      type: 'number',
      format: costText,
    },
    {
      field: 'agents',
      title: t('askJoobyRuns.col.work'),
      width: 170,
      draw: (row) =>
        element(
          'span',
          'whitespace-nowrap',
          `${(row as RunRow).agents} / ${(row as RunRow).toolCalls}`,
        ),
    },
    {
      field: 'planSteps',
      title: t('askJoobyRuns.col.plan'),
      width: 120,
      draw: (row) => planCell(row as RunRow, context),
    },
    {
      field: 'healthLevel',
      title: t('askJoobyRuns.col.turnHealth'),
      width: 190,
      draw: (row) => turnHealthCell(row as RunRow, context),
    },
    {
      field: 'health',
      title: t('askJoobyRuns.col.health'),
      width: 220,
      draw: (row) => healthCell(row as RunRow, context),
    },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 110,
      pinned: true,
      actions: () => [{ id: 'open', label: t('crud.open') }],
    },
  ]
}

export function runStats(row: RunRow, context: RunGridContext): GridSummaryStat[] {
  const { t } = context

  return [
    { label: t('askJoobyRuns.col.duration'), value: duration(row.durationMs) || '—' },
    { label: t('askJoobyRuns.detail.input'), value: tokens(row.inputTokens) },
    { label: t('askJoobyRuns.detail.output'), value: tokens(row.outputTokens) },
    { label: t('askJoobyRuns.detail.cached'), value: tokens(row.cachedInputTokens) },
    { label: t('askJoobyRuns.col.cost'), value: costText(row.cost) || '—' },
    { label: t('askJoobyRuns.col.work'), value: `${row.agents} / ${row.toolCalls}` },
  ]
}

export function runFacts(row: RunRow, context: RunGridContext): GridSummaryFact[] {
  const { t } = context

  return [
    { label: t('askJoobyRuns.col.ask'), value: row.ask },
    { label: t('askJoobyRuns.col.started'), value: context.when(row.createdDate) },
    { label: t('askJoobyRuns.filters.user'), value: row.createdUser ?? '—' },
    ...(row.settingsStamp
      ? [{ label: t('askJoobyRuns.detail.stamp'), value: row.settingsStamp, mono: true }]
      : []),
  ]
}
