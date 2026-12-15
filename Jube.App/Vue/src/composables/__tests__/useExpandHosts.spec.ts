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
import type { GridExpandEvent } from '../../components/dataGridTypes'
import { useExpandHosts } from '../useExpandHosts'

const expand = (id: unknown, host: HTMLElement | null): GridExpandEvent =>
  ({ id, host }) as unknown as GridExpandEvent

describe('useExpandHosts', () => {
  it('starts with no hosts', () => {
    expect(useExpandHosts().hosts.value.size).toBe(0)
  })

  it('records the host of a row that expands', () => {
    const { hosts, onExpand } = useExpandHosts()
    const host = document.createElement('div')

    onExpand(expand(7, host))

    expect(hosts.value.get(7)).toBe(host)
  })

  it('forgets the host of a row that collapses and keeps the others', () => {
    const { hosts, onExpand } = useExpandHosts()
    const first = document.createElement('div')
    const second = document.createElement('div')

    onExpand(expand(1, first))
    onExpand(expand(2, second))
    onExpand(expand(1, null))

    expect(hosts.value.has(1)).toBe(false)
    expect(hosts.value.get(2)).toBe(second)
  })

  it('replaces the map on each change so dependants see it', () => {
    const { hosts, onExpand } = useExpandHosts()
    const before = hosts.value

    onExpand(expand(1, document.createElement('div')))

    expect(hosts.value).not.toBe(before)
    expect(before.size).toBe(0)
  })
})
