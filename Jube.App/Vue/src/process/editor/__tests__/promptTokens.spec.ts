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
import { missing, tokensOf } from '../promptTokens'

describe('promptTokens', () => {
  it('lists each well formed token once', () => {
    expect(tokensOf('A [@one@] b [@two@] c [@one@] [@bad name@] [@also]')).toEqual(['one', 'two'])
    expect(tokensOf('')).toEqual([])
  })

  it('reports tokens that are not inputs, and the step settings used as tokens', () => {
    expect(missing('[@status@] [@priority@] [@prompt@]', ['priority', 'prompt'])).toEqual([
      'status',
      'prompt',
    ])
    expect(missing('[@status@]', ['status'])).toEqual([])
  })
})
