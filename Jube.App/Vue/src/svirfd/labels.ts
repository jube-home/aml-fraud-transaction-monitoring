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

export const svirfdMode = { auto: 1, remote: 2, local: 3, directory: 4 } as const

export const svirfdState = {
  starting: 1,
  remote: 2,
  localReady: 3,
  fellBackToRemote: 4,
  stale: 5,
  failed: 6,
  keyRefused: 7,
} as const

export const modeKeys: Record<number, string> = {
  1: 'svirfd.mode.auto',
  2: 'svirfd.mode.remote',
  3: 'svirfd.mode.local',
  4: 'svirfd.mode.directory',
}
