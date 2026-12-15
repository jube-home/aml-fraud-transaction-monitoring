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
import type { InjectionKey } from 'vue'
import type { Beat } from '../story/model'

export interface HubStory {
  lead: () => Beat[]
  reopen: (index: number) => void
  inner: () => string | undefined
  write: (text: string) => void
}

export const hubStoryKey: InjectionKey<HubStory> = Symbol('hubStory')

const joint = '~'

export interface HubPath {
  section: string | undefined
  inner: string | undefined
}

export function splitHubPath(text: string | undefined): HubPath {
  if (text === undefined || !text.startsWith('section:'))
    return { section: undefined, inner: undefined }

  const body = text.slice('section:'.length)
  const at = body.indexOf(joint)
  const section = at < 0 ? body : body.slice(0, at)
  const inner = at < 0 ? '' : body.slice(at + 1)

  return { section: section === '' ? undefined : section, inner: inner === '' ? undefined : inner }
}

export function joinHubPath(section: string, inner: string | undefined): string {
  return inner === undefined || inner === ''
    ? `section:${section}`
    : `section:${section}${joint}${inner}`
}
