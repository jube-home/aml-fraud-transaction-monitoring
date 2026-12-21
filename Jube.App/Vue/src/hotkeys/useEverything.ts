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

import { useI18n } from 'vue-i18n'
import { activeCommands, type Command } from './commands'
import { activeHotkeys, labelOf } from './registry'

const shellCommands = ['documentation', 'shortcuts']

export function useEverything() {
  const { t } = useI18n()

  return function everything(): Command[] {
    const commands = activeCommands()
    const shortcuts: Command[] = activeHotkeys()
      .filter(
        (hotkey) =>
          hotkey.inPalette !== false &&
          !['hotkeys.help', 'palette.open'].includes(hotkey.id) &&
          !hotkey.id.startsWith('slot.'),
      )
      .map((hotkey) => ({
        id: `hotkey:${hotkey.id}`,
        title: labelOf(hotkey, t),
        group: t(hotkey.groupKey),
        hotkey: hotkey.spec,
        run: hotkey.handler,
      }))
    const pages = commands.filter((command) => command.id.startsWith('go.'))
    const shell = commands.filter((command) => shellCommands.includes(command.id))
    const contextual = commands.filter(
      (command) => !pages.includes(command) && !shell.includes(command),
    )

    return [...contextual, ...shortcuts, ...shell, ...pages]
  }
}
