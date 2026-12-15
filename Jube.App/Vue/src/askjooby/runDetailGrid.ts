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
import { buttonCell, wrappedCell } from '../components/gridCells'
import type { Translate } from '../cases/duration'
import {
  alignmentClass,
  duration,
  nodeStateKeys,
  tokens,
  type flattenTree,
} from './askJoobyRunMonitorApi'

export type TreeRow = ReturnType<typeof flattenTree>[number] & { pressed: boolean }

function agentCell(row: TreeRow, t: Translate, select: (runId: number) => void): Element {
  const cell = document.createElement('div')
  const button = buttonCell(
    row.agent ?? '',
    'cursor-pointer text-start font-medium',
    `run-node-${row.runId}`,
    () => select(row.runId),
  )

  cell.className = 'flex items-center gap-2'
  cell.style.paddingInlineStart = `${row.depth}rem`
  button.setAttribute('aria-pressed', String(row.pressed))
  cell.append(button)

  if (row.alignment !== 'None') {
    const badge = document.createElement('span')

    badge.className = `badge badge-xs whitespace-nowrap ${alignmentClass(row.alignment)}`
    badge.textContent = t(`askJoobyRuns.alignment.${row.alignment}`)
    cell.append(badge)
  }

  return cell
}

export function treeColumns(t: Translate, select: (runId: number) => void): GridColumn[] {
  const column = (field: string, title: string, text: (row: TreeRow) => string): GridColumn => ({
    field,
    title,
    draw: (row) => wrappedCell(text(row as TreeRow)),
  })

  return [
    {
      field: 'agent',
      title: t('askJoobyRuns.col.agent'),
      minWidth: 220,
      draw: (row) => agentCell(row as TreeRow, t, select),
    },
    column('stateId', t('askJoobyRuns.col.state'), (row) =>
      t(nodeStateKeys[row.stateId] ?? nodeStateKeys[1]!),
    ),
    column('durationMs', t('askJoobyRuns.col.duration'), (row) => duration(row.durationMs)),
    column(
      'inputTokens',
      t('askJoobyRuns.col.tokens'),
      (row) =>
        `${tokens(row.inputTokens)} / ${tokens(row.outputTokens)} / ${tokens(row.cachedInputTokens)}`,
    ),
  ]
}

export function modelColumns(t: Translate, when: (value: string | null) => string): GridColumn[] {
  const timed = (field: string, title: string): GridColumn => ({
    field,
    title,
    mono: true,
    format: (value) => duration(value as Parameters<typeof duration>[0]),
  })

  return [
    {
      field: 'createdDate',
      title: t('askJoobyRuns.col.started'),
      type: 'date',
      minWidth: 180,
      format: (value) => when((value as string | null) ?? null),
    },
    { field: 'inputTokens', title: t('askJoobyRuns.detail.input'), mono: true },
    { field: 'outputTokens', title: t('askJoobyRuns.detail.output'), mono: true },
    { field: 'cachedInputTokens', title: t('askJoobyRuns.detail.cached'), mono: true },
    { field: 'finishReason', title: t('askJoobyRuns.detail.finish') },
    timed('durationMs', t('askJoobyRuns.col.duration')),
    timed('firstChunkMs', t('askJoobyRuns.detail.firstChunk')),
  ]
}
