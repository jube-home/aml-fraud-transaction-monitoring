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
import {
  areaLabelKey,
  dialectLabelKey,
  formatViability,
  kindLabelKey,
  outcomeLabelKey,
  outcomeTone,
  statusLabelKey,
  statusTone,
  tierLabelKey,
  type Viability,
} from './modelBenchmarkApi'

export interface BenchmarkGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  dateTime: (value: string) => string
  number: (value: number) => string
  percent: (value: number) => string
}

function host(value: unknown): string {
  try {
    return new URL(String(value)).host
  } catch {
    return String(value ?? '')
  }
}

export function profileColumns(context: BenchmarkGridContext): GridColumn[] {
  const { t } = context

  return [
    { field: 'name', title: t('askJoobyBenchmark.columns.name'), minWidth: 180 },
    { field: 'model', title: t('askJoobyBenchmark.columns.model'), minWidth: 160, mono: true },
    {
      field: 'endpoint',
      title: t('askJoobyBenchmark.columns.host'),
      minWidth: 160,
      mono: true,
      format: host,
    },
    {
      field: 'memoryTierId',
      title: t('askJoobyBenchmark.columns.tier'),
      width: 130,
      badge: (value) => ({ label: t(tierLabelKey(Number(value))), tone: 'neutral' }),
    },
    {
      field: 'thinkingDialectId',
      title: t('askJoobyBenchmark.columns.dialect'),
      width: 190,
      format: (value) => t(dialectLabelKey(Number(value))),
    },
    {
      field: 'apiKeySet',
      title: t('askJoobyBenchmark.columns.keySet'),
      width: 120,
      badge: (value) =>
        value === true
          ? { label: t('askJoobyBenchmark.key.set'), tone: 'success' }
          : { label: t('askJoobyBenchmark.key.notSet'), tone: 'warning' },
    },
    {
      field: 'baseline',
      title: t('askJoobyBenchmark.columns.baseline'),
      width: 110,
      badge: (value) =>
        value === true
          ? { label: t('askJoobyBenchmark.baseline'), tone: 'info' }
          : { label: t('askJoobyBenchmark.no'), tone: 'neutral' },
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

export function runColumns(
  context: BenchmarkGridContext,
  active: (row: object) => boolean,
): GridColumn[] {
  const { t, dateTime, number, percent } = context
  const when = (value: unknown): string => (value ? dateTime(String(value)) : '–')

  return [
    {
      field: 'kindId',
      title: t('askJoobyBenchmark.columns.kind'),
      width: 150,
      format: (value) => t(kindLabelKey(Number(value))),
    },
    {
      field: 'statusId',
      title: t('askJoobyBenchmark.columns.status'),
      width: 130,
      badge: (value) => ({
        label: t(statusLabelKey(Number(value))),
        tone: statusTone(Number(value)),
      }),
    },
    {
      field: 'progress',
      title: t('askJoobyBenchmark.columns.progress'),
      type: 'number',
      mono: true,
      width: 110,
      format: (value) => percent(Number(value ?? 0)),
    },
    {
      field: 'probesSummary',
      title: t('askJoobyBenchmark.columns.probesPassed'),
      mono: true,
      width: 130,
      format: (value) => (value ? String(value) : '–'),
    },
    {
      field: 'outputTokens',
      title: t('askJoobyBenchmark.columns.tokensOut'),
      type: 'number',
      mono: true,
      width: 130,
      format: (value) => number(Number(value ?? 0)),
    },
    {
      field: 'createdDate',
      title: t('askJoobyBenchmark.columns.created'),
      minWidth: 170,
      format: when,
    },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 160,
      pinned: true,
      actions: (row) => [
        { id: 'open', label: t('crud.open') },
        ...(active(row) ? [{ id: 'stop', label: t('askJoobyBenchmark.stop') }] : []),
      ],
    },
  ]
}

export function probeColumns(context: BenchmarkGridContext): GridColumn[] {
  const { t, number } = context

  return [
    {
      field: 'outcomeBadge',
      title: t('askJoobyBenchmark.columns.outcome'),
      width: 130,
      badge: (value) => ({
        label: t(outcomeLabelKey(Number(value) % 100)),
        tone: outcomeTone(Number(value) % 100, Number(value) >= 100),
      }),
    },
    { field: 'title', title: t('askJoobyBenchmark.columns.probe'), minWidth: 220 },
    { field: 'observed', title: t('askJoobyBenchmark.columns.observed'), minWidth: 180 },
    {
      field: 'blocking',
      title: t('askJoobyBenchmark.columns.blocking'),
      width: 110,
      format: (value) => (value === true ? t('askJoobyBenchmark.yes') : t('askJoobyBenchmark.no')),
    },
    {
      field: 'durationMs',
      title: t('askJoobyBenchmark.columns.durationMs'),
      type: 'number',
      mono: true,
      width: 120,
      format: (value) => number(Number(value ?? 0)),
    },
  ]
}

export function loadColumns(context: BenchmarkGridContext): GridColumn[] {
  const { t, number } = context
  const figure = (field: string, title: string): GridColumn => ({
    field,
    title,
    type: 'number',
    mono: true,
    minWidth: 130,
    format: (value) => number(Math.round(Number(value ?? 0))),
  })

  return [
    figure('concurrency', t('askJoobyBenchmark.columns.inFlight')),
    figure('requests', t('askJoobyBenchmark.columns.requests')),
    figure('errored', t('askJoobyBenchmark.columns.errored')),
    figure('firstTokenP50Ms', t('askJoobyBenchmark.columns.firstTokenP50')),
    figure('firstTokenP95Ms', t('askJoobyBenchmark.columns.firstTokenP95')),
    figure('durationP50Ms', t('askJoobyBenchmark.columns.p50')),
    figure('durationP95Ms', t('askJoobyBenchmark.columns.p95')),
    figure('outputTokensPerSecond', t('askJoobyBenchmark.columns.outputPerSecond')),
  ]
}

export function askColumns(context: BenchmarkGridContext): GridColumn[] {
  const { t, number } = context

  return [
    { field: 'askId', title: t('askJoobyBenchmark.columns.askId'), width: 110, mono: true },
    { field: 'ask', title: t('askJoobyBenchmark.columns.ask'), minWidth: 260 },
    {
      field: 'areaId',
      title: t('askJoobyBenchmark.columns.area'),
      width: 170,
      format: (value) => t(areaLabelKey(Number(value))),
    },
    {
      field: 'toolRecallText',
      title: t('askJoobyBenchmark.columns.toolRecall'),
      mono: true,
      width: 130,
      format: (value) => (value ? String(value) : '–'),
    },
    {
      field: 'errorText',
      title: t('askJoobyBenchmark.columns.errorKind'),
      minWidth: 320,
      format: (value) => (value && value !== '' ? String(value) : '–'),
    },
    {
      field: 'toolCalls',
      title: t('askJoobyBenchmark.columns.toolCalls'),
      type: 'number',
      mono: true,
      width: 110,
      format: (value) => number(Number(value ?? 0)),
    },
    {
      field: 'durationMs',
      title: t('askJoobyBenchmark.columns.durationMs'),
      type: 'number',
      mono: true,
      width: 120,
      format: (value) => number(Number(value ?? 0)),
    },
  ]
}

export function summaryColumns(context: BenchmarkGridContext): GridColumn[] {
  const { t, number, percent } = context
  const ratio = (value: unknown): string =>
    value === null || value === undefined ? '–' : percent(Number(value))
  const count = (value: unknown): string =>
    value === null || value === undefined ? '–' : number(Number(value))

  return [
    {
      field: 'areaId',
      title: t('askJoobyBenchmark.columns.area'),
      minWidth: 170,
      format: (value) =>
        value === null || value === undefined
          ? t('askJoobyBenchmark.overall')
          : t(areaLabelKey(Number(value))),
    },
    {
      field: 'asks',
      title: t('askJoobyBenchmark.columns.asks'),
      type: 'number',
      mono: true,
      width: 90,
      format: count,
    },
    {
      field: 'toolRecall',
      title: t('askJoobyBenchmark.columns.toolRecall'),
      type: 'number',
      mono: true,
      width: 120,
      format: ratio,
    },
    {
      field: 'wastedCallsPerAsk',
      title: t('askJoobyBenchmark.columns.wasted'),
      type: 'number',
      mono: true,
      width: 120,
      format: (value) => number(Number(value ?? 0)),
    },
    {
      field: 'unexpectedWriteCalls',
      title: t('askJoobyBenchmark.columns.unexpectedWrites'),
      type: 'number',
      mono: true,
      width: 130,
      format: count,
    },
    {
      field: 'meanTokensPerAsk',
      title: t('askJoobyBenchmark.columns.tokensPerAsk'),
      type: 'number',
      mono: true,
      width: 130,
      format: count,
    },
    {
      field: 'durationP50Ms',
      title: t('askJoobyBenchmark.columns.p50'),
      type: 'number',
      mono: true,
      width: 110,
      format: count,
    },
    {
      field: 'durationP90Ms',
      title: t('askJoobyBenchmark.columns.p90'),
      type: 'number',
      mono: true,
      width: 110,
      format: count,
    },
    {
      field: 'flakeRate',
      title: t('askJoobyBenchmark.columns.flake'),
      type: 'number',
      mono: true,
      width: 100,
      format: ratio,
    },
  ]
}

export function comparisonColumns(context: BenchmarkGridContext): GridColumn[] {
  const { t, number, percent } = context
  const ratio = (value: unknown): string =>
    value === null || value === undefined ? '–' : percent(Number(value))
  const count = (value: unknown): string =>
    value === null || value === undefined ? '–' : number(Number(value))

  return [
    { field: 'profileName', title: t('askJoobyBenchmark.columns.name'), minWidth: 170 },
    {
      field: 'memoryTierId',
      title: t('askJoobyBenchmark.columns.tier'),
      width: 130,
      badge: (value) => ({ label: t(tierLabelKey(Number(value))), tone: 'neutral' }),
    },
    {
      field: 'viability',
      title: t('askJoobyBenchmark.columns.viability'),
      mono: true,
      width: 130,
      format: (value) => formatViability(value as Viability | null, number),
    },
    {
      field: 'toolRecall',
      title: t('askJoobyBenchmark.columns.toolRecall'),
      type: 'number',
      mono: true,
      width: 120,
      format: ratio,
    },
    {
      field: 'wastedCallsPerAsk',
      title: t('askJoobyBenchmark.columns.wasted'),
      type: 'number',
      mono: true,
      width: 120,
      format: count,
    },
    {
      field: 'unexpectedWriteCalls',
      title: t('askJoobyBenchmark.columns.unexpectedWrites'),
      type: 'number',
      mono: true,
      width: 130,
      format: count,
    },
    {
      field: 'meanTokensPerAsk',
      title: t('askJoobyBenchmark.columns.tokensPerAsk'),
      type: 'number',
      mono: true,
      width: 130,
      format: count,
    },
    {
      field: 'durationP50Ms',
      title: t('askJoobyBenchmark.columns.p50'),
      type: 'number',
      mono: true,
      width: 110,
      format: count,
    },
    {
      field: 'erroredAsks',
      title: t('askJoobyBenchmark.columns.errored'),
      type: 'number',
      mono: true,
      width: 110,
      format: count,
    },
    {
      field: 'blockingFailures',
      title: t('askJoobyBenchmark.columns.blockingFailures'),
      type: 'number',
      mono: true,
      width: 130,
      format: count,
    },
    {
      field: 'differsFromBaseline',
      title: t('askJoobyBenchmark.columns.differs'),
      width: 150,
      badge: (value) =>
        value === true
          ? { label: t('askJoobyBenchmark.differs'), tone: 'warning' }
          : { label: t('askJoobyBenchmark.same'), tone: 'neutral' },
    },
  ]
}
