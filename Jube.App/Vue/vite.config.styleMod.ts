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

import type { Plugin } from 'vite'

const styleMod = /[\\/]node_modules[\\/]style-mod[\\/]/
const documentFallback = '!root.head && root.adoptedStyleSheets'

export function adoptedStyleModules(): Plugin {
  return {
    name: 'jube-adopted-style-modules',
    enforce: 'pre',
    transform(code, id) {
      if (!styleMod.test(id)) return null

      if (!code.includes(documentFallback)) {
        this.error(
          'style-mod no longer chooses between a style element and an adopted stylesheet the way this plugin expects; CodeMirror would write a <style> element that the content security policy blocks',
        )
      }

      return { code: code.replace(documentFallback, 'root.adoptedStyleSheets'), map: null }
    },
  }
}
