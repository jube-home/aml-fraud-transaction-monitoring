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

const identifier = /^[1-9]\d{0,9}$/

export interface ConversationAddress {
  conversationId: number
  rootRunId?: number
}

function numbered(segment: string | undefined, head: string): number | undefined {
  if (segment === undefined) return undefined

  const [name, id] = segment.split(':')

  return name === head && id !== undefined && identifier.test(id) ? Number(id) : undefined
}

export function encodeConversationAddress(
  conversationId: number | undefined,
  rootRunId?: number,
): string {
  if (conversationId === undefined) return ''

  return rootRunId === undefined
    ? `conversation:${conversationId}`
    : `conversation:${conversationId}/run:${rootRunId}`
}

export function decodeConversationAddress(
  text: string | undefined,
): ConversationAddress | undefined {
  if (!text) return undefined

  const [first, second] = text.split('/')
  const conversationId = numbered(first, 'conversation')

  if (conversationId === undefined) return undefined

  const rootRunId = numbered(second, 'run')

  return rootRunId === undefined ? { conversationId } : { conversationId, rootRunId }
}
