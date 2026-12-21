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
  change,
  comparisonLabelKey,
  comparisonSymbol,
  departureLabelKey,
  departureTone,
  familyLabelKey,
  severityLabelKey,
  severityTone,
  signed,
  type FirstResponderResult,
  unitText,
} from './firstResponderApi'

export interface FirstResponderGridContext {
  t: (key: string, named?: Record<string, unknown>) => string
  number: (value: number) => string
  measure: (value: number) => string
}

export function comparisonCell(
  row: FirstResponderResult,
  context: FirstResponderGridContext,
): HTMLElement {
  const cell = document.createElement('span')

  cell.className = 'font-mono'
  cell.textContent = comparisonSymbol(row.comparisonId)
  cell.title = context.t(comparisonLabelKey(row.comparisonId))
  cell.setAttribute('aria-label', context.t(comparisonLabelKey(row.comparisonId)))
  cell.dataset.testid = `first-responder-result-comparison-${row.id}`

  return cell
}

export function changeCell(
  row: FirstResponderResult,
  context: FirstResponderGridContext,
): HTMLElement {
  const cell = document.createElement('span')
  const difference = change(row)

  cell.className = 'font-mono tabular-nums'
  cell.textContent = difference === null ? '' : signed(difference, context.measure)
  cell.dataset.testid = `first-responder-result-change-${row.id}`

  return cell
}

export function resultColumns(context: FirstResponderGridContext): GridColumn[] {
  const { t, number, measure } = context

  return [
    {
      field: 'severityId',
      title: t('firstResponder.record.severity'),
      width: 110,
      badge: (value) => ({
        label: t(severityLabelKey(Number(value))),
        tone: severityTone(Number(value)),
      }),
    },
    {
      field: 'contrastMatched',
      title: t('firstResponder.record.departure'),
      width: 120,
      badge: (value) => {
        const kind = value === true ? 'ongoing' : 'new'

        return { label: t(departureLabelKey(kind)), tone: departureTone(kind) }
      },
    },
    {
      field: 'familyId',
      title: t('firstResponder.record.family'),
      minWidth: 160,
      format: (value) => t(familyLabelKey(Number(value))),
    },
    {
      field: 'title',
      title: t('firstResponder.record.check'),
      minWidth: 260,
    },
    {
      field: 'subject',
      title: t('firstResponder.record.subject'),
      minWidth: 140,
      format: (value) => (value ? String(value) : '–'),
    },
    {
      field: 'value',
      title: t('firstResponder.record.value'),
      type: 'number',
      mono: true,
      width: 120,
      format: (value) => measure(Number(value)),
    },
    {
      field: 'contrastValue',
      title: t('firstResponder.record.before'),
      type: 'number',
      mono: true,
      width: 120,
      format: (value) => (value === null || value === undefined ? '' : measure(Number(value))),
    },
    {
      field: 'change',
      title: t('firstResponder.record.change'),
      align: 'end',
      width: 120,
      draw: (row) => changeCell(row as FirstResponderResult, context),
    },
    {
      field: 'comparisonId',
      title: t('firstResponder.record.comparison'),
      width: 120,
      align: 'center',
      draw: (row) => comparisonCell(row as FirstResponderResult, context),
    },
    {
      field: 'threshold',
      title: t('firstResponder.record.threshold'),
      type: 'number',
      mono: true,
      width: 120,
      format: (value) => measure(Number(value)),
    },
    {
      field: 'unit',
      title: t('firstResponder.record.unit'),
      width: 110,
      format: (value) => unitText(value ? String(value) : null, t),
    },
    {
      field: 'sampleCount',
      title: t('firstResponder.record.samples'),
      type: 'number',
      mono: true,
      width: 110,
      format: (value) => number(Number(value ?? 0)),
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
