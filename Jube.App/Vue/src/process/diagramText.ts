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

import type { ElementDetail, Message } from './diagramExplain'
import { formatWhen } from './instanceApi'
import { waitingDuration } from './waiting'

export type Translate = (key: string, params?: Record<string, unknown>) => string

export function renderMessage(t: Translate, message: Message): string {
  const params: Record<string, unknown> = {}

  for (const [name, value] of Object.entries(message.params ?? {})) {
    params[name] = typeof value === 'object' ? renderMessage(t, value) : value
  }

  return t(message.key, params)
}

export function stateLine(
  t: Translate,
  detail: ElementDetail,
  locale: string,
  withOverdue = false,
): string {
  if (detail.state === 'pending') return t('processDiagram.states.pending')

  if (detail.state === 'skipped') return t('processDiagram.states.skipped')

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

  const name = detail.waitingName ?? ''

  const base =
    detail.waitingKind === 'role' && name !== ''
      ? t('processDiagram.states.waitingRole', { name })
      : detail.waitingKind === 'person' && name !== ''
        ? t('processDiagram.states.waitingPerson', { name })
        : detail.waitingKind === 'timer'
          ? t('processDiagram.states.waitingTimer')
          : detail.waitingKind === 'message'
            ? t('processDiagram.states.waitingMessage')
            : t('processDiagram.states.waiting')

  const parts = [base]

  if (detail.since)
    parts.push(t('processDiagram.states.since', { when: formatWhen(detail.since, locale) }))

  if (detail.due)
    parts.push(t('processDiagram.states.due', { when: formatWhen(detail.due, locale) }))

  if (withOverdue && detail.overdue) parts.push(t('processDiagram.states.overdue'))

  return parts.join(', ')
}

export const stateBadge: Record<ElementDetail['state'], string> = {
  pending: 'badge-ghost',
  waiting: 'badge-info',
  done: 'badge-success',
  failed: 'badge-error',
  skipped: 'badge-neutral',
}
