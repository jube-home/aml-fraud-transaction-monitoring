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

export const sent: { value: unknown; only?: string } = {value: undefined}

export function editorStub(testid: string, events: string[]) {
  return {
    default: defineComponent({
      inheritAttrs: false,
      props: {
        modelValue: {type: null, default: undefined},
        set: {type: null, default: undefined},
        source: {type: null, default: undefined},
        registryId: {type: Number, default: undefined},
        initialValue: {type: null, default: undefined},
        locked: {type: Boolean, default: false},
        disabled: {type: Boolean, default: false},
        frozen: {type: Boolean, default: false},
        readonly: {type: Boolean, default: false},
        parseType: {type: Number, default: undefined},
        entityAnalysisModelId: {type: Number, default: undefined},
        caseWorkflow: {type: null, default: undefined},
        placeholder: {type: String, default: undefined},
      },
      emits: events,
      setup:
        (props, {emit}) =>
          () =>
            h('button', {
              type: 'button',
              'data-testid': testid,
              'data-locked': String(props.locked || props.disabled || props.frozen),
              'data-readonly': String(props.readonly),
              'data-registry': String(props.registryId),
              'data-model-value': JSON.stringify(props.modelValue ?? null),
              'data-initial': JSON.stringify(props.initialValue ?? null),
              'data-source': JSON.stringify(props.source ?? null),
              'data-parse-type': String(props.parseType),
              'data-model-id': String(props.entityAnalysisModelId),
              'data-workflow': JSON.stringify(props.caseWorkflow ?? null),
              'data-placeholder': String(props.placeholder),
              'data-set': JSON.stringify(props.set ?? null),
              onClick: () => {
                for (const event of events) {
                  if (!sent.only || sent.only === event) emit(event, sent.value)
                }
              },
            }),
    }),
  }
}
