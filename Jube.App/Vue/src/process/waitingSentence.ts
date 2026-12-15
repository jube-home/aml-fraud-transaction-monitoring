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

import { waitKinds, type SearchRow } from './searchApi'
import type { Translate } from './diagramText'
import { waitingDuration } from './waiting'

export function waitingSentence(t: Translate, locale: string, row: SearchRow): string {
  const who =
    row.waitingOnKindId === waitKinds.role
      ? t('processInstances.waitingRole', { name: row.waitingOnName ?? '' })
      : row.waitingOnKindId === waitKinds.person
        ? t('processInstances.waitingPerson', { name: row.waitingOnName ?? '' })
        : row.waitingOnKindId === waitKinds.timer
          ? t('processInstances.waitingTimer')
          : row.waitingOnKindId === waitKinds.message
            ? t('processInstances.waitingMessage')
            : t('processInstances.waitingNothing')

  const step = row.stepName ? `: ${row.stepName}` : ''
  const since = waitingDuration(row.waitingSince, locale)

  return `${who}${step}${since === '' ? '' : `, ${t('processInstances.waitingFor', { duration: since })}`}`
}
