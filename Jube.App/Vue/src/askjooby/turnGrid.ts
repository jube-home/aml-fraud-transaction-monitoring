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
import { effortClass, levelClass, type EffortGrade, type HealthLevel } from './turnHealth'
import {
  duration,
  healthClass,
  planProgress,
  runStateIds,
  runStateNames,
  stateClass,
  tokens,
  type HealthFlag,
  type RunRow,
  type RunVerdict,
} from './askJoobyRunMonitorApi'

export interface TurnGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  when: (value: string | null) => string
  turnHref: (rootRunId: number) => string
  processHref: (processInstanceId: number) => string
  open: (rootRunId: number) => void
  openProcess: (processInstanceId: number) => void
}

type Translate = TurnGridContext['t']

export function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

export function link(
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

export function continuityMarks(row: RunRow, t: Translate): string[] {
  return [
    ...(row.resumeFromRunId !== null
      ? [t('askJoobyConversations.runs.continued', { id: row.resumeFromRunId })]
      : []),
    ...(row.compacted ? [t('askJoobyConversations.runs.summarised')] : []),
    ...(row.settingsChanged ? [t('askJoobyConversations.runs.settingsChanged')] : []),
  ]
}

export function askCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element(
    'div',
    'flex flex-col items-start gap-0.5 py-0.5 leading-tight whitespace-normal',
  )

  holder.append(
    link('link', row.ask, context.turnHref(row.rootRunId), `turns-open-${row.rootRunId}`, () =>
      context.open(row.rootRunId),
    ),
  )

  const marks = continuityMarks(row, context.t)

  if (marks.length > 0) {
    const line = element('div', 'flex flex-wrap gap-1')

    line.dataset.testid = `turns-continuity-${row.rootRunId}`

    for (const mark of marks)
      line.append(element('span', 'badge badge-xs badge-ghost whitespace-nowrap', mark))

    holder.append(line)
  }

  const processInstanceId = row.processInstanceId

  if (processInstanceId !== null) {
    holder.append(
      link(
        'link text-xs text-base-content/70',
        context.t('askJoobyRuns.detail.fromProcess', { id: processInstanceId }),
        context.processHref(processInstanceId),
        `turns-process-${row.rootRunId}`,
        () => context.openProcess(processInstanceId),
      ),
    )
  }

  return holder
}

export function agentCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight')

  holder.append(element('span', '', row.agent ?? ''))

  if (row.routingStage) {
    holder.append(
      element(
        'span',
        'text-xs text-base-content/70',
        context.t(`askJoobyRuns.stages.${row.routingStage}`),
      ),
    )
  }

  return holder
}

export function stateCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col items-start gap-0.5 py-0.5 leading-tight')
  const badge = element(
    'span',
    `badge badge-sm whitespace-nowrap ${stateClass(row.stateId)}`,
    context.t(`askJoobyRuns.states.${runStateNames[row.stateId]}`),
  )

  badge.dataset.testid = `turns-state-${row.rootRunId}`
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

export function timeSplit(row: RunRow, t: Translate): string {
  return row.modelMs + row.toolMs === 0
    ? ''
    : t('askJoobyConversations.runs.timeSplit', {
        model: duration(row.modelMs),
        tools: duration(row.toolMs),
      })
}

export function durationCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight whitespace-nowrap')
  const split = timeSplit(row, context.t)

  holder.append(element('span', 'font-mono tabular-nums', duration(row.durationMs)))

  if (split !== '') holder.append(element('span', 'text-xs text-base-content/70', split))

  return holder
}

export function tokensText(row: {
  inputTokens: number
  outputTokens: number
  cachedInputTokens: number
}): string {
  return `${tokens(row.inputTokens)} / ${tokens(row.outputTokens)} / ${tokens(row.cachedInputTokens)}`
}

export function costText(value: unknown): string {
  return typeof value === 'number' ? value.toFixed(4) : ''
}

export function reliabilityText(row: RunRow, t: Translate): string {
  return [
    ...(row.failedToolCalls > 0
      ? [t('askJoobyConversations.runs.failedCalls', { count: row.failedToolCalls })]
      : []),
    ...(row.repeatedToolCalls > 0
      ? [t('askJoobyConversations.runs.repeatedCalls', { count: row.repeatedToolCalls })]
      : []),
    ...(row.guardRejections > 0
      ? [t('askJoobyConversations.runs.guardRejections', { count: row.guardRejections })]
      : []),
  ].join(' · ')
}

export function workCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight whitespace-nowrap')
  const reliability = reliabilityText(row, context.t)

  holder.append(element('span', 'font-mono tabular-nums', `${row.agents} / ${row.toolCalls}`))

  if (reliability !== '') {
    const line = element('span', 'text-xs text-error', reliability)

    line.dataset.testid = `turns-reliability-${row.rootRunId}`
    holder.append(line)
  }

  return holder
}

export function planCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col py-0.5 leading-tight whitespace-nowrap')

  holder.append(element('span', 'font-mono tabular-nums', planProgress(row)))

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

export function gradeChips(
  level: HealthLevel,
  effort: EffortGrade,
  t: Translate,
  testid: string,
): HTMLElement {
  const chips = element('div', 'flex flex-wrap gap-1')

  chips.dataset.testid = testid
  chips.append(
    element(
      'span',
      `badge badge-sm whitespace-nowrap ${levelClass(level)}`,
      t(`turnHealth.levels.${level}`),
    ),
  )

  if (effort !== 'Proportionate') {
    chips.append(
      element(
        'span',
        `badge badge-sm whitespace-nowrap ${effortClass(effort)}`,
        t(`turnHealth.efforts.${effort}`),
      ),
    )
  }

  return chips
}

export function turnHealthCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col gap-0.5 py-0.5 leading-tight')

  holder.append(
    gradeChips(row.healthLevel, row.healthEffort, context.t, `turns-health-${row.rootRunId}`),
  )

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

export function badgeChips(flags: HealthFlag[], t: Translate, testid: string): HTMLElement {
  const holder = element('div', 'flex flex-wrap gap-1 py-0.5')

  for (const flag of flags) {
    const badge = element(
      'span',
      `badge badge-sm whitespace-nowrap ${healthClass(flag)}`,
      t(`askJoobyRuns.health.${flag}`),
    )

    badge.dataset.testid = `${testid}-${flag}`
    holder.append(badge)
  }

  return holder
}

export function verdictClass(verdict: RunVerdict): string {
  if (verdict === 'No') return 'badge-error'

  return verdict === 'Partial' ? 'badge-warning' : 'badge-success'
}

export function answerCell(row: RunRow, context: TurnGridContext): HTMLElement {
  const holder = element('div', 'flex flex-col items-start gap-0.5 py-0.5 leading-tight')

  holder.dataset.testid = `turns-answer-${row.rootRunId}`

  if (row.verdict !== null) {
    holder.append(
      element(
        'span',
        `badge badge-sm whitespace-nowrap ${verdictClass(row.verdict)}`,
        context.t(`askJoobyConversations.runs.verdicts.${row.verdict}`),
      ),
    )
  }

  if (row.flagged) {
    holder.append(
      element('span', 'text-xs text-error', context.t('askJoobyConversations.marks.flagged')),
    )
  }

  return holder
}

export function turnColumns(context: TurnGridContext): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'createdDate',
      title: t('askJoobyRuns.col.started'),
      width: 150,
      format: (value) => context.when(typeof value === 'string' ? value : null),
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
      width: 170,
      draw: (row) => agentCell(row as RunRow, context),
    },
    {
      field: 'stateId',
      title: t('askJoobyRuns.col.state'),
      width: 150,
      draw: (row) => stateCell(row as RunRow, context),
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
      width: 210,
      draw: (row) =>
        badgeChips((row as RunRow).health, t, `turns-badge-${(row as RunRow).rootRunId}`),
    },
    {
      field: 'verdict',
      title: t('askJoobyConversations.runs.answer'),
      width: 170,
      draw: (row) => answerCell(row as RunRow, context),
    },
    {
      field: 'durationMs',
      title: t('askJoobyRuns.col.duration'),
      width: 190,
      draw: (row) => durationCell(row as RunRow, context),
    },
    {
      field: 'inputTokens',
      title: t('askJoobyRuns.col.tokens'),
      width: 200,
      draw: (row) =>
        element('span', 'font-mono text-xs whitespace-nowrap', tokensText(row as RunRow)),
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
      width: 210,
      draw: (row) => workCell(row as RunRow, context),
    },
    {
      field: 'planSteps',
      title: t('askJoobyRuns.col.plan'),
      width: 120,
      draw: (row) => planCell(row as RunRow, context),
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

export function turnStats(row: RunRow, context: TurnGridContext): GridSummaryStat[] {
  const { t } = context
  const wasted = row.failedToolCalls + row.repeatedToolCalls + row.guardRejections

  return [
    { label: t('askJoobyRuns.col.duration'), value: duration(row.durationMs) || '—' },
    { label: t('askJoobyConversations.runs.modelTime'), value: duration(row.modelMs) },
    {
      label: t('askJoobyConversations.runs.toolTime'),
      value: duration(row.toolMs),
      ...(row.slowestTool
        ? {
            hint: t('askJoobyConversations.runs.slowest', {
              tool: row.slowestTool,
              time: duration(row.slowestToolMs),
            }),
          }
        : {}),
    },
    { label: t('askJoobyRuns.detail.firstChunk'), value: duration(row.firstChunkMs) || '—' },
    { label: t('askJoobyRuns.col.tokens'), value: tokensText(row) },
    { label: t('askJoobyRuns.col.cost'), value: costText(row.cost) || '—' },
    {
      label: t('askJoobyRuns.col.work'),
      value: `${row.agents} / ${row.toolCalls}`,
      ...(wasted > 0 ? { hint: reliabilityText(row, t), tone: 'error' as const } : {}),
    },
  ]
}

export function turnFacts(row: RunRow, context: TurnGridContext): GridSummaryFact[] {
  const { t } = context
  const marks = continuityMarks(row, t)

  return [
    { label: t('askJoobyRuns.col.ask'), value: row.ask },
    { label: t('askJoobyRuns.col.started'), value: context.when(row.createdDate) },
    ...(marks.length > 0
      ? [{ label: t('askJoobyConversations.runs.continuity'), value: marks.join(' · ') }]
      : []),
    ...(row.settingsStamp
      ? [{ label: t('askJoobyRuns.detail.stamp'), value: row.settingsStamp, mono: true }]
      : []),
    ...(row.promptAdditionsHash
      ? [
          {
            label: t('askJoobyRuns.detail.promptAdditions'),
            value: row.promptAdditionsHash,
            mono: true,
          },
        ]
      : []),
  ]
}
