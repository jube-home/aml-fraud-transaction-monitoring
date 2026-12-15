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

import {defineComponent, h} from 'vue'

export const payloads: Record<string, unknown[]> = {}

export function areaStub(testid: string, events: string[]) {
  return {
    default: defineComponent({
      inheritAttrs: false,
      props: {
        area: {type: String, default: undefined},
        root: {type: Object, default: undefined},
        record: {type: Object, default: undefined},
        parentId: {type: [Number, String], default: undefined},
        initialId: {type: Number, default: undefined},
        backLabel: {type: String, default: undefined},
        externalNew: {type: Boolean, default: false},
      },
      emits: events,
      setup:
        (props, {emit, slots}) =>
          () =>
            h(
              'div',
              {
                'data-testid': testid,
                'data-area': props.area ?? props.root?.area ?? '',
                'data-record': props.record ? String((props.record as { id: number }).id) : '',
                'data-parent': String(props.parentId ?? ''),
                'data-initial': String(props.initialId ?? ''),
                'data-back': props.backLabel ?? '',
              },
              [
                ...(slots.toolbar ? slots.toolbar() : []),
                ...events.map((event) =>
                  h('button', {
                    type: 'button',
                    'data-testid': `${testid}-${event}`,
                    onClick: () => emit(event, ...(payloads[`${testid}-${event}`] ?? [])),
                  }),
                ),
              ],
            ),
    }),
  }
}
