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

export interface DefaultArea {
  id: number
  permission: number
  families: readonly (readonly string[])[]
  provisionLabel: string
  resetLabel: string
  resetBody: string
}

export const defaultAreas: readonly DefaultArea[] = [
  {
    id: 1,
    permission: 93,
    families: [['visualisation'], ['visualisationTile']],
    provisionLabel: 'defaults.provision.visualisation',
    resetLabel: 'defaults.reset.visualisation',
    resetBody: 'defaults.resetConfirm.body.visualisation',
  },
  {
    id: 2,
    permission: 94,
    families: [['service', 'ProcessDefinition']],
    provisionLabel: 'defaults.provision.process',
    resetLabel: 'defaults.reset.process',
    resetBody: 'defaults.resetConfirm.body.process',
  },
  {
    id: 3,
    permission: 95,
    families: [['service', 'RoleRegistry']],
    provisionLabel: 'defaults.provision.role',
    resetLabel: 'defaults.reset.role',
    resetBody: 'defaults.resetConfirm.body.role',
  },
  {
    id: 4,
    permission: 96,
    families: [['service', 'WorkingCalendar']],
    provisionLabel: 'defaults.provision.workingCalendar',
    resetLabel: 'defaults.reset.workingCalendar',
    resetBody: 'defaults.resetConfirm.body.workingCalendar',
  },
]

export function defaultAreaOf(id: number): DefaultArea | undefined {
  return defaultAreas.find((area) => area.id === id)
}
