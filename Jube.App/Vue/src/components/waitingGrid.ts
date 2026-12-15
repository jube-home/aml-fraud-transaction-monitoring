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

import { durationText, relativeText, type Translate } from '../cases/duration'
import { byUrgency, heldByOther, type ProcessTask } from '../process/taskApi'
import type { GridColumn } from './dataGridTypes'

export interface WaitingItem {
  rowId: string
  kind: 'task' | 'approval'
  key: string
  href: string | null
  what: string
  title: string | null
  kindLabel: string
  process: string
  dueIso: string | null
  overdue: boolean
  sinceIso: string | null
  who: string | null
  taskId: string | null
  modelId: number | null
}

export interface WaitingContext {
  t: Translate
  number: (value: number) => string
  nowMs: number
}

export type WaitingMode = 'cases' | 'models'

export function instruction(task: ProcessTask): string {
  return task.description && task.description.trim() !== ''
    ? task.description
    : (task.subject ?? task.name)
}

export function instructionTitle(task: ProcessTask): string | null {
  return task.description && task.description.trim() !== '' ? (task.subject ?? task.name) : null
}

export function ordered(tasks: ProcessTask[]): ProcessTask[] {
  return [...tasks].sort(byUrgency)
}

export function processName(task: ProcessTask): string {
  return task.definitionName && task.definitionName.trim() !== ''
    ? task.definitionName
    : task.definitionKey
}

export function taskHolder(task: ProcessTask, t: Translate): string | null {
  return heldByOther(task) && task.assignee
    ? t('cases.needsAction.heldBy', { name: task.assignee })
    : null
}

export function dueText(item: WaitingItem, context: WaitingContext): string {
  return item.dueIso === null
    ? ''
    : relativeText(context.t, item.dueIso, context.nowMs, context.number)
}

export function sinceText(sinceIso: string | null, context: WaitingContext): string {
  if (sinceIso === null) return ''

  const minutes = (context.nowMs - new Date(sinceIso).getTime()) / 60_000

  return minutes < 1
    ? context.t('cases.needsAction.justNow')
    : context.t('cases.needsAction.ago', {
        duration: durationText(context.t, minutes, context.number),
      })
}

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

export function keyCell(
  item: WaitingItem,
  mode: WaitingMode,
  open: (item: WaitingItem) => void,
): HTMLElement {
  const link = document.createElement('a')

  link.className = 'link link-primary font-mono text-sm'
  link.textContent = item.key
  link.dataset.testid = `${mode === 'cases' ? 'needs-action-case' : 'waiting-key'}-${item.rowId}`

  if (item.href) link.setAttribute('href', item.href)

  link.addEventListener('click', (event) => {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return

    event.preventDefault()
    open(item)
  })

  return link
}

export function whatCell(item: WaitingItem): HTMLElement {
  const holder = element('div', 'flex flex-col leading-tight py-0.5')

  if (item.title) holder.append(element('strong', 'font-semibold', item.title))

  holder.append(element('span', '', item.what))
  holder.dataset.testid = `waiting-what-${item.rowId}`

  return holder
}

export function dueCell(item: WaitingItem, context: WaitingContext): HTMLElement {
  const holder = element('div', 'flex flex-wrap items-center gap-1.5 py-0.5')

  if (item.overdue) {
    const badge = element(
      'span',
      'badge badge-error badge-sm',
      context.t('cases.needsAction.overdue'),
    )

    badge.dataset.testid = `waiting-overdue-${item.rowId}`
    holder.append(badge)
  }

  if (item.dueIso !== null) {
    const when = element('span', 'font-mono text-xs text-base-content/70', dueText(item, context))

    when.dataset.testid = `waiting-due-${item.rowId}`
    when.title = new Date(item.dueIso).toLocaleString()
    holder.append(when)
  }

  return holder
}

export function waitingColumns(
  mode: WaitingMode,
  context: WaitingContext,
  open: (item: WaitingItem) => void,
): GridColumn[] {
  const { t } = context
  const models = mode === 'models'

  return [
    {
      field: 'key',
      title: models ? t('models.waiting.column.model') : t('cases.needsAction.column.case'),
      width: 170,
      draw: (row) => keyCell(row as WaitingItem, mode, open),
    },
    ...(models ? [{ field: 'kindLabel', title: t('models.waiting.column.kind'), width: 160 }] : []),
    {
      field: 'what',
      title: t('cases.needsAction.column.what'),
      minWidth: 260,
      draw: (row) => whatCell(row as WaitingItem),
    },
    { field: 'process', title: t('cases.needsAction.column.process'), width: 170 },
    {
      field: 'dueIso',
      title: t('cases.needsAction.column.due'),
      width: 200,
      draw: (row) => dueCell(row as WaitingItem, context),
    },
    {
      field: 'sinceIso',
      title: t('cases.needsAction.column.since'),
      width: 130,
      format: (value) => (value ? sinceText(String(value), context) : ''),
    },
    {
      field: 'who',
      title: models ? t('models.waiting.column.who') : t('cases.needsAction.column.holder'),
      width: 170,
      format: (value) => (value ? String(value) : ''),
    },
    ...(models
      ? []
      : [
          {
            field: 'actions',
            title: t('cases.needsAction.column.actions'),
            hiddenTitle: t('cases.needsAction.column.actions'),
            width: 110,
            pinned: true,
            actions: () => [{ id: 'open', label: t('cases.needsAction.open') }],
          },
        ]),
  ]
}
