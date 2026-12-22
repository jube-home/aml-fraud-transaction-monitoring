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
import { describe, expect, it } from 'vitest'
import { fieldState } from '../conditions'
import type { FormCondition, FormField } from '../types'

const whenOn: FormCondition[] = [
  { property: 'EnableProcess', op: 'equals', values: [true], matchMode: 'all' },
]

const select: FormField = {
  name: 'ProcessDefinitionKey',
  label: 'Process',
  description: '',
  type: 'string',
  nullable: true,
  required: false,
  minLength: null,
  maxLength: null,
  min: null,
  max: null,
  exclusiveMin: false,
  exclusiveMax: false,
  patterns: [],
  options: [],
  group: 'Process',
  order: 20,
  widget: 'select',
  span: 1,
  readOnly: false,
  placeholder: null,
  help: null,
  editor: null,
  lookup: {
    source: '/api/EntityAnalysisModelActivationRule/Processes',
    textField: 'name',
    valueField: 'definitionKey',
    parentField: null,
    allowEmpty: false,
  },
  newDefault: null,
  visibleWhen: whenOn,
  requiredWhen: whenOn,
  enabledWhen: [],
  otherOptions: [],
}

describe('activation rule Process group', () => {
  it('hides the process select, and does not require it, while the switch is off', () => {
    expect(fieldState(select, { EnableProcess: false })).toEqual({
      visible: false,
      required: false,
      enabled: true,
    })
  })

  it('shows and requires the process select once the switch is on', () => {
    expect(fieldState(select, { EnableProcess: true })).toEqual({
      visible: true,
      required: true,
      enabled: true,
    })
  })
})
