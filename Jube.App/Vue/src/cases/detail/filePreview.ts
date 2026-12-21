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

export type PreviewKind = 'image' | 'text' | 'pdf' | 'none'

export const previewByteLimit = 10 * 1024 * 1024

export const previewTextLimit = 200_000

const kinds: ReadonlyMap<string, PreviewKind> = new Map([
  ['image/png', 'image'],
  ['image/jpeg', 'image'],
  ['image/gif', 'image'],
  ['image/webp', 'image'],
  ['text/plain', 'text'],
  ['application/pdf', 'pdf'],
])

function mediaType(contentType: string | null | undefined): string {
  return (contentType ?? '').split(';')[0]!.trim().toLowerCase()
}

export function previewKind(contentType: string | null | undefined): PreviewKind {
  return kinds.get(mediaType(contentType)) ?? 'none'
}

export function fixedType(contentType: string | null | undefined): string {
  return previewKind(contentType) === 'none' ? 'application/octet-stream' : mediaType(contentType)
}

export function previewable(contentType: string | null | undefined, size: number): boolean {
  const kind = previewKind(contentType)

  if (kind === 'none') return false

  return kind === 'text' || size <= previewByteLimit
}
