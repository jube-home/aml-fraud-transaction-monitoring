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

import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { remoteScriptTags, withoutRemoteScriptNotice } from '../../vite.config.deepChat.ts'

const root = join(import.meta.dirname, '..', '..')
const deepChatSource = join(root, 'node_modules', 'deep-chat', 'dist', 'deepChat.js')

describe('no script tag naming another origin in the bundle', () => {
  it('recognises a script tag naming another origin however it is quoted or escaped', () => {
    expect(
      remoteScriptTags(
        [
          '<script src="https://cdn.example/a.js">',
          "<script type='module' src='http://cdn.example/b.js'>",
          '<script src=\\"https://aka.ms/x\\">',
          '<SCRIPT SRC=//cdn.example/c.js>',
        ].join('\n'),
      ),
    ).toHaveLength(4)

    expect(
      remoteScriptTags('<script src="/assets/index.js"></script> https://example.org'),
    ).toEqual([])
  })

  it('deep-chat carries one such tag, in its speech module notice, and the transform removes it', () => {
    const source = readFileSync(deepChatSource, 'utf8')

    expect(remoteScriptTags(source)).toHaveLength(1)

    const transformed = withoutRemoteScriptNotice(source)

    expect(transformed).not.toBeNull()
    expect(remoteScriptTags(transformed!)).toEqual([])
    expect(transformed).toContain(
      "please install the 'microsoft-cognitiveservices-speech-sdk' npm package\"",
    )
  })

  it('the transform refuses a deep-chat that no longer carries the notice', () => {
    expect(withoutRemoteScriptNotice('console.error("nothing to remove")')).toBeNull()
  })
})
