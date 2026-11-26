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

import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { cardState, styleMode, type DatasourceCard } from '../types'
import DatasourceCardView from '../DatasourceCardView.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

function card(stateId: number, message: string | null): DatasourceCard {
  return {
    id: 1,
    guid: 'g',
    name: 'Tile',
    columnSpan: 4,
    rowSpan: 2,
    priority: 1,
    stateId,
    message,
    rowCount: 0,
    truncated: false,
    executionMilliseconds: 3,
    display: null,
    grid: null,
    style: { modeId: styleMode.inline, version: '1', css: null },
  }
}

describe('DatasourceCardView', () => {
  it('states an empty result as a status the person is not interrupted by, once', async () => {
    harness = await mountWith(DatasourceCardView, {
      card: card(cardState.empty, 'The query returned no rows.'),
    })

    const messages = harness.root.querySelectorAll('[data-testid="datasource-card-message"]')

    expect(messages).toHaveLength(1)
    expect(messages[0]!.getAttribute('role')).toBe('status')
    expect(messages[0]!.textContent).toContain('The query returned no rows.')
  })

  it('announces a card that could not be produced as an alert', async () => {
    harness = await mountWith(DatasourceCardView, {
      card: card(cardState.error, 'The card could not be produced.'),
    })

    const message = harness.byTestId('datasource-card-message')!

    expect(message.getAttribute('role')).toBe('alert')
    expect(message.className).toContain('alert-error')
  })
})
