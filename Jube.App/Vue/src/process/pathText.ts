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

import type { ElementDetail } from './diagramExplain'
import type { Translate } from './diagramText'
import { untilDuration, waitingDuration } from './waiting'

export function plainState(
  t: Translate,
  detail: ElementDetail | undefined,
  locale: string,
): string {
  if (detail === undefined) return ''

  if (detail.state === 'done') {
    const ago = waitingDuration(detail.endedAt ?? null, locale)

    return ago === ''
      ? t('processDiagram.states.doneNow')
      : t('processDiagram.states.done', { duration: ago })
  }

  if (detail.state === 'failed') {
    return detail.failure
      ? t('processDiagram.states.failed', { message: detail.failure })
      : t('processDiagram.states.failedPlain')
  }

  if (detail.state !== 'waiting') return ''

  const name = detail.waitingName ?? ''

  const who =
    detail.waitingKind === 'role' && name !== ''
      ? t('processDiagram.states.waitingRole', { name })
      : detail.waitingKind === 'person' && name !== ''
        ? t('processDiagram.states.waitingPerson', { name })
        : detail.waitingKind === 'timer'
          ? t('processDiagram.states.waitingTimer')
          : detail.waitingKind === 'message'
            ? t('processDiagram.states.waitingMessage')
            : t('processDiagram.states.waiting')

  const parts = [who]
  const since = waitingDuration(detail.since ?? null, locale)

  if (since !== '') parts.push(t('processInstances.waitingFor', { duration: since }))

  if (detail.overdue) {
    parts.push(t('processDiagram.states.overdue'))
  } else if (detail.due) {
    const left = untilDuration(detail.due, locale)

    if (left !== '') parts.push(t('caseProcess.dueIn', { duration: left }))
  }

  return parts.join(', ')
}
