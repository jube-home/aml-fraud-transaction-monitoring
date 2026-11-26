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
import { describe, expect, it, vi } from 'vitest'
import { createApp, defineComponent, h, inject } from 'vue'
import {
  editorSettleKey,
  editorValidityKey,
  type EditorSettle,
  type EditorValidityReport,
} from '../editorValidityKey'

describe('editor validity keys', () => {
  it('carries each editor report and settle callback from a host to a descendant without mixing them up', () => {
    const report = vi.fn<EditorValidityReport>()
    const settle = vi.fn<EditorSettle>()

    const child = defineComponent({
      setup() {
        inject(editorValidityKey)!('sql', false)
        inject(editorSettleKey)!([['sql', 'select 1']])

        return () => h('span')
      },
    })

    createApp(defineComponent({ render: () => h(child) }))
      .provide(editorValidityKey, report)
      .provide(editorSettleKey, settle)
      .mount(document.createElement('div'))

    expect(report).toHaveBeenCalledExactlyOnceWith('sql', false)
    expect(settle).toHaveBeenCalledExactlyOnceWith([['sql', 'select 1']])
  })

  it('uses two distinct keys', () => {
    expect(editorValidityKey).not.toBe(editorSettleKey)
  })
})
