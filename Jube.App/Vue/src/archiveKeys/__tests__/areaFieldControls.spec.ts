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
import { areaFieldControls } from '../../formModel/areaFieldControls'
import { archiveKeyAreaKinds } from '../archiveKeysApi'
import ArchiveKeyFieldControl from '../ArchiveKeyFieldControl.vue'

describe('the Archive Key switch controls', () => {
  it('swaps the status line under the Archive Key switch of the seven areas that write keys', () => {
    expect(Object.keys(archiveKeyAreaKinds).sort()).toEqual([
      'EntityAnalysisModelAbstractionCalculation',
      'EntityAnalysisModelAbstractionRule',
      'EntityAnalysisModelActivationRule',
      'EntityAnalysisModelHttpAdaptation',
      'EntityAnalysisModelInlineFunction',
      'EntityAnalysisModelRequestXPath',
      'EntityAnalysisModelTtlCounter',
    ])

    for (const area of Object.keys(archiveKeyAreaKinds))
      expect(areaFieldControls(area)).toEqual({ reportTable: ArchiveKeyFieldControl })
  })

  it('leaves the areas that carry the switch but write no keys alone', () => {
    for (const area of [
      'EntityAnalysisModelSanction',
      'EntityAnalysisModelGraphRecall',
      'EntityAnalysisModelSvirfd',
      'ExhaustiveSearchInstance',
    ])
      expect(areaFieldControls(area)).toBeUndefined()
  })
})
