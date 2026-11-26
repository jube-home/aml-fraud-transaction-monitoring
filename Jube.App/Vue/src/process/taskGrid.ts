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

import type { Translate } from '../cases/duration'
import type { GridColumn } from '../components/dataGridTypes'
import { definitionLabel } from './definitionName'
import { gridText } from './gridLink'
import { formatWhen } from './instanceApi'
import type { ProcessTask } from './taskApi'

export interface TaskGridContext {
  t: Translate
  locale: string
}

export interface TaskGridRow extends ProcessTask {
  process: string
  about: string
  heldBy: string
  createdText: string
  dueText: string
}

export interface TaskGridCells {
  task: (row: TaskGridRow) => Element
  about: (row: TaskGridRow) => Element
}

export function taskRow(task: ProcessTask, context: TaskGridContext): TaskGridRow {
  const { t, locale } = context

  return {
    ...task,
    process: definitionLabel(task.definitionName, task.definitionKey),
    about:
      task.caseId !== null
        ? t('processTasks.caseNumber', { id: task.caseId })
        : (task.subject ?? task.businessKey),
    heldBy: task.assignee ?? t('processTasks.unclaimed'),
    createdText: formatWhen(task.created, locale),
    dueText:
      task.dueDate === null
        ? ''
        : task.overdue
          ? t('processTasks.overdue')
          : formatWhen(task.dueDate, locale),
  }
}

export function dueCell(row: TaskGridRow): HTMLElement {
  const holder = document.createElement('span')

  if (row.dueDate === null) return holder

  if (row.overdue) holder.className = 'badge badge-error badge-sm'

  holder.textContent = row.dueText
  holder.dataset.testid = `task-due-${row.taskId}`

  return holder
}

export function taskColumns(context: TaskGridContext, cells: TaskGridCells): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'name',
      title: t('processTasks.task'),
      minWidth: 260,
      draw: (row) => cells.task(row as TaskGridRow),
    },
    {
      field: 'process',
      title: t('processTasks.process'),
      minWidth: 200,
      draw: (row) => gridText((row as TaskGridRow).process, (row as TaskGridRow).definitionKey),
    },
    {
      field: 'about',
      title: t('processTasks.about'),
      minWidth: 200,
      draw: (row) => cells.about(row as TaskGridRow),
    },
    { field: 'heldBy', title: t('processTasks.heldBy'), width: 160 },
    { field: 'createdText', title: t('processTasks.created'), width: 190, mono: true },
    {
      field: 'dueText',
      title: t('processTasks.due'),
      width: 190,
      draw: (row) => dueCell(row as TaskGridRow),
    },
    {
      field: '',
      title: t('process.actions'),
      hiddenTitle: t('process.actions'),
      width: 110,
      pinned: true,
      actions: () => [{ id: 'open', label: t('processTasks.open') }],
    },
  ]
}
