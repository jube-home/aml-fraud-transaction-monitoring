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

const deepChat = /[\\/]node_modules[\\/]deep-chat[\\/]dist[\\/]deepChat\.js(?:\?|$)/
const remoteScriptNotice =
  ' or add a script tag: <script src=\\"https://aka.ms/csspeech/jsbrowserpackageraw\\"></script>'
const remoteScriptTag = /<script\b[^>]*\bsrc\s*=\s*\\*["']?\s*(?:https?:)?\/\//gi

export function remoteScriptTags(code: string): string[] {
  return [...code.matchAll(remoteScriptTag)].map((match) => match[0])
}

export function withoutRemoteScriptNotice(code: string): string | null {
  return code.includes(remoteScriptNotice) ? code.replace(remoteScriptNotice, '') : null
}

export function deepChatWithoutRemoteScriptNotice(): Plugin {
  return {
    name: 'jube-deep-chat-without-remote-script-notice',
    enforce: 'pre',
    transform(code, id) {
      if (!deepChat.test(id)) return null

      const transformed = withoutRemoteScriptNotice(code)

      if (transformed === null) {
        this.error(
          'deep-chat no longer carries the speech module notice this plugin removes; check its bundle for a script tag naming another origin before changing the plugin',
        )
      }

      return { code: transformed, map: null }
    },
    generateBundle(_, bundle) {
      for (const output of Object.values(bundle)) {
        if (output.type !== 'chunk') continue

        const found = remoteScriptTags(output.code)

        if (found.length > 0) {
          this.error(
            `${output.fileName} carries a script tag naming another origin (${found.join(', ')}); a scanner reads it as a script loaded without integrity`,
          )
        }
      }
    },
  }
}
