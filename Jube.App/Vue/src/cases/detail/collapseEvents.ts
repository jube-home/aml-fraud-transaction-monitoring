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

import type { CaseEventEntry } from './types'

const viewEventTypes = [4, 16]

export interface CollapsedEvent {
  event: CaseEventEntry
  repeats: number
}

export function collapseEvents(events: CaseEventEntry[], showViews: boolean): CollapsedEvent[] {
  const rows: CollapsedEvent[] = []

  for (const event of events) {
    if (!showViews && viewEventTypes.includes(event.caseEventTypeId)) continue

    const last = rows[rows.length - 1]

    if (
      last &&
      !event.before &&
      !event.after &&
      !last.event.before &&
      !last.event.after &&
      last.event.caseId === event.caseId &&
      last.event.caseEventTypeId === event.caseEventTypeId &&
      last.event.createdUser === event.createdUser
    ) {
      last.repeats += 1
    } else {
      rows.push({ event, repeats: 1 })
    }
  }

  return rows
}
