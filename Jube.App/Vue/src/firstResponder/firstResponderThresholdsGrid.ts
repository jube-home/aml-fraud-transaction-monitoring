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
import { comparisonLabelKey, thresholdSourceLabelKey } from './firstResponderApi'
import { activeTone, sourceTone, type FirstResponderThreshold } from './firstResponderThresholdsApi'

type Translate = (key: string, named?: Record<string, unknown>) => string

export interface ThresholdColumnsContext {
  t: Translate
}

export function thresholdColumns(context: ThresholdColumnsContext): GridColumn[] {
  const { t } = context

  return [
    { field: 'title', title: t('firstResponder.thresholds.columns.check'), minWidth: 260 },
    { field: 'key', title: t('firstResponder.result.checkKey'), minWidth: 220, mono: true },
    {
      field: 'comparisonId',
      title: t('firstResponder.thresholds.columns.comparison'),
      width: 130,
      format: (value) => t(comparisonLabelKey(Number(value))),
    },
    {
      field: 'defaultText',
      title: t('firstResponder.thresholds.columns.default'),
      minWidth: 120,
      mono: true,
    },
    {
      field: 'effectiveText',
      title: t('firstResponder.thresholds.columns.effective'),
      minWidth: 120,
      mono: true,
    },
    {
      field: 'sourceId',
      title: t('firstResponder.result.source'),
      width: 130,
      badge: (value) => ({
        label: t(thresholdSourceLabelKey(Number(value))),
        tone: sourceTone({ sourceId: Number(value) }),
      }),
    },
    {
      field: 'active',
      title: t('firstResponder.thresholds.columns.evaluated'),
      width: 140,
      badge: (value) => ({
        label: t(value === true ? 'firstResponder.thresholds.on' : 'firstResponder.thresholds.off'),
        tone: activeTone(value === true),
      }),
    },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 110,
      pinned: true,
      actions: (row) => [
        {
          id: 'edit',
          label: (row as FirstResponderThreshold).orphaned
            ? t('crud.open')
            : t('environmentSettings.edit'),
        },
      ],
    },
  ]
}

export function thresholdVersionColumns(context: ThresholdColumnsContext): GridColumn[] {
  const { t } = context

  return [
    { field: 'versionText', title: t('approval.col.version'), width: 100, mono: true },
    {
      field: 'actionText',
      title: t('caseDetail.checklist.history.columns.action'),
      minWidth: 160,
    },
    { field: 'valueText', title: t('firstResponder.thresholds.value'), minWidth: 140, mono: true },
    { field: 'createdUser', title: t('models.col.by'), minWidth: 140 },
    { field: 'whenText', title: t('approval.col.when'), minWidth: 180 },
    { field: 'changeNote', title: t('firstResponder.thresholds.note'), minWidth: 200 },
    {
      field: '',
      title: t('crud.actions'),
      hiddenTitle: t('crud.actions'),
      width: 150,
      pinned: true,
      actions: (row) =>
        (row as { revertable: boolean }).revertable
          ? [{ id: 'revert', label: t('firstResponder.thresholds.revert') }]
          : [],
    },
  ]
}
