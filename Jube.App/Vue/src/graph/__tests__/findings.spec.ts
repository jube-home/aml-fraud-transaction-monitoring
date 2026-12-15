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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { nextTick } from 'vue'
import { createMemoryHistory, createRouter } from 'vue-router'
import { createPinia } from 'pinia'
import { createI18nInstance, loadLocale } from '../../i18n'
import { mountVapor, type MountedVapor } from '../../test-support/mountVapor'
import GraphAttentionBand from '../GraphAttentionBand.vue'
import GraphContextBand from '../GraphContextBand.vue'
import GraphPatternCard from '../GraphPatternCard.vue'
import GraphPatternDecideDialog from '../GraphPatternDecideDialog.vue'
import GraphPatternQueue from '../GraphPatternQueue.vue'
import { patternStates } from '../state'
import type { GraphNode, GraphPattern } from '../types'
import { allowedDecisions, cappedCount, orderQueue, queuePlace } from '../useGraphFindings'

const anchor = { id: 1, key: 'AccountId', value: 'ACC-300' } as GraphNode

function pattern(id: number, patch: Partial<GraphPattern> = {}): GraphPattern {
  return {
    id,
    kindId: 8,
    kind: 'SmurfTypeTwo',
    anchor,
    score: 7,
    windowFrom: '2026-11-18T07:34:00Z',
    windowTo: '2026-11-18T08:10:00Z',
    parameters: {},
    archiveIds: [],
    memberCount: 7,
    members: [],
    stateId: patternStates.new,
    caseId: null,
    firstDetectedDate: '2026-11-18T08:10:00Z',
    lastDetectedDate: '2026-11-18T08:10:00Z',
    decidedUser: null,
    decidedDate: null,
    sentence: 'Three intermediaries passed funds to one account.',
    ...patch,
  }
}

let mounted: MountedVapor | undefined

async function mount(
  component: object,
  props: Record<string, unknown>,
  events: string[] = [],
): Promise<MountedVapor> {
  const i18n = createI18nInstance()
  await loadLocale(i18n.global, 'en')

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: {} },
      { path: '/cases/:caseId', name: 'caseDetail', component: {} },
    ],
  })

  mounted = mountVapor(component, { props, events, plugins: [createPinia(), i18n, router] })
  await nextTick()

  return mounted
}

function byTestId(id: string): HTMLElement | null {
  return mounted!.root.querySelector(`[data-testid="${id}"]`)
}

beforeEach(() => {
  HTMLDialogElement.prototype.showModal ??= vi.fn<() => void>()
  HTMLDialogElement.prototype.close ??= vi.fn<() => void>()
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
})

describe('graph findings queue', () => {
  it('reads a count at the list limit as capped and one below it as exact', () => {
    expect(cappedCount(Array.from({ length: 50 }, () => 0))).toEqual({ count: 50, capped: true })
    expect(cappedCount(Array.from({ length: 49 }, () => 0))).toEqual({ count: 49, capped: false })
    expect(cappedCount(undefined)).toEqual({ count: 0, capped: false })
  })

  it('orders new patterns first, then by score', () => {
    const queue = orderQueue([
      pattern(1, { stateId: patternStates.seen, score: 9 }),
      pattern(2, { score: 3 }),
      pattern(3, { score: 8 }),
    ])

    expect(queue.map((item) => item.id)).toEqual([3, 2, 1])
  })

  it('places a pattern in the queue with its neighbours and the next undecided one', () => {
    const queue = [
      pattern(1),
      pattern(2, { stateId: patternStates.dismissed }),
      pattern(3, { stateId: patternStates.seen }),
      pattern(4),
    ]

    const place = queuePlace(queue, 2, null)

    expect(place.index).toBe(1)
    expect(place.previous?.id).toBe(1)
    expect(place.next?.id).toBe(3)
    expect(place.nextUndecided?.id).toBe(4)
  })

  it('keeps the place of a pattern that a filter has just removed from the queue', () => {
    const place = queuePlace([pattern(1), pattern(3), pattern(4)], 2, 1)

    expect(place.index).toBeNull()
    expect(place.previous?.id).toBe(1)
    expect(place.next?.id).toBe(3)
    expect(place.nextUndecided?.id).toBe(3)
  })

  it('allows each decision only from the states that can take it', () => {
    expect(allowedDecisions(pattern(1))).toEqual([
      patternStates.cased,
      patternStates.seen,
      patternStates.dismissed,
    ])
    expect(allowedDecisions(pattern(1, { stateId: patternStates.seen }))).toEqual([
      patternStates.cased,
      patternStates.dismissed,
    ])
    expect(allowedDecisions(pattern(1, { stateId: patternStates.dismissed }))).toEqual([
      patternStates.cased,
    ])
    expect(allowedDecisions(pattern(1, { stateId: patternStates.cased }))).toEqual([])
  })
})

describe('GraphPatternCard', () => {
  it('names the kind in words, never by its enum name, and says what the motif means', async () => {
    await mount(GraphPatternCard, { pattern: pattern(3), canResolve: true })

    expect(byTestId('graph-pattern-name')!.textContent).toBe('Smurfing, type two')
    expect(byTestId('graph-pattern-3')!.textContent).not.toContain('SmurfTypeTwo')
    expect(byTestId('graph-pattern-meaning')!.textContent).toContain('several intermediaries')
    expect(byTestId('graph-pattern-3')!.textContent).toContain('ACC-300')
    expect(byTestId('graph-pattern-state')!.textContent).toContain('New')
  })

  it('falls back to the server name for a kind it does not know', async () => {
    await mount(GraphPatternCard, { pattern: pattern(3, { kindId: 99, kind: 'Novel motif' }) })

    expect(byTestId('graph-pattern-name')!.textContent).toBe('Novel motif')
    expect(byTestId('graph-pattern-meaning')).toBeNull()
  })

  it('offers Investigate to everyone and Decide only with the resolve permission', async () => {
    const card = await mount(GraphPatternCard, { pattern: pattern(3), canResolve: false }, [
      'investigate',
      'decide',
    ])

    expect(byTestId('graph-pattern-decide-3')).toBeNull()
    byTestId('graph-pattern-investigate-3')!.click()
    expect(card.emitted.investigate).toHaveLength(1)

    card.setProps({ canResolve: true })
    await nextTick()
    byTestId('graph-pattern-decide-3')!.click()
    expect(card.emitted.decide).toHaveLength(1)
  })

  it('offers no decision on a pattern attached to a case and links to the case', async () => {
    await mount(GraphPatternCard, {
      pattern: pattern(3, { stateId: patternStates.cased, caseId: 9044 }),
      canResolve: true,
    })

    expect(byTestId('graph-pattern-decide-3')).toBeNull()
    expect(byTestId('graph-pattern-case-link-3')!.textContent).toContain('9044')
  })
})

describe('GraphPatternQueue', () => {
  it('filters by state and by kind through its events', async () => {
    const queue = await mount(
      GraphPatternQueue,
      { patterns: [pattern(3)], state: null, kind: null },
      ['update:state', 'update:kind'],
    )

    byTestId('graph-pattern-state-seen')!.click()
    expect(queue.emitted['update:state']).toEqual([[patternStates.seen]])

    const kind = byTestId('graph-pattern-kind') as HTMLSelectElement

    kind.value = '5'
    kind.dispatchEvent(new Event('change', { bubbles: true }))
    expect(queue.emitted['update:kind']).toEqual([[5]])
  })

  it('names the filters when nothing matches and offers to clear them', async () => {
    const queue = await mount(
      GraphPatternQueue,
      { patterns: [], state: patternStates.cased, kind: null },
      ['clear'],
    )

    expect(byTestId('graph-patterns-empty')!.textContent).toContain('state and kind')
    byTestId('graph-patterns-clear')!.click()
    expect(queue.emitted.clear).toHaveLength(1)
  })

  it('offers a period for decided states only, and more when the list is capped', async () => {
    const queue = await mount(
      GraphPatternQueue,
      {
        patterns: [pattern(1)],
        state: patternStates.seen,
        kind: null,
        days: 30,
        canShowMore: true,
      },
      ['update:days', 'more'],
    )
    const days = byTestId('graph-pattern-days') as HTMLSelectElement

    expect(days.value).toBe('30')
    days.value = '0'
    days.dispatchEvent(new Event('change'))
    expect(queue.emitted['update:days']).toEqual([[0]])
    byTestId('graph-patterns-more')!.click()
    expect(queue.emitted.more).toHaveLength(1)
  })

  it('has no period on the new queue', async () => {
    await mount(GraphPatternQueue, { patterns: [pattern(1)], state: patternStates.new, kind: null })

    expect(byTestId('graph-pattern-days')).toBeNull()
    expect(byTestId('graph-patterns-more')).toBeNull()
  })

  it('fails alone with a retry', async () => {
    const queue = await mount(GraphPatternQueue, { failed: true, state: null, kind: null }, [
      'retry',
    ])

    byTestId('graph-patterns-retry')!.click()
    expect(queue.emitted.retry).toHaveLength(1)
  })
})

describe('GraphAttentionBand', () => {
  it('reads a capped count with a plus, shows a zero as zero and selects a tab', async () => {
    const band = await mount(
      GraphAttentionBand,
      {
        toReview: { count: 50, capped: true },
        atRisk: { count: 3, capped: true },
        hubs: { count: 0, capped: false },
        explorations: null,
        current: 'patterns',
      },
      ['choose'],
    )

    expect(byTestId('graph-attention-patterns-count')!.textContent).toContain('50+')
    expect(byTestId('graph-attention-communities-count')!.textContent!.trim()).toBe('3')
    expect(byTestId('graph-attention-communities')!.textContent).toContain('50 most confirmed')
    expect(byTestId('graph-attention-hubs-count')!.textContent!.trim()).toBe('0')
    expect(
      byTestId('graph-attention-explorations-count')!.querySelector('.skeleton'),
    ).not.toBeNull()

    byTestId('graph-attention-hubs-open')!.click()
    expect(band.emitted.choose).toEqual([['hubs']])
  })
})

describe('GraphContextBand', () => {
  it('names the pattern, states what is demanded and where it sits in the queue', async () => {
    const band = await mount(
      GraphContextBand,
      {
        pattern: pattern(3),
        community: null,
        seedKey: 'AccountId',
        seedValue: 'ACC-300',
        index: 1,
        total: { count: 7, capped: false },
        hasPrevious: true,
        hasNext: true,
      },
      ['previous', 'next', 'findings'],
    )

    expect(byTestId('graph-band-name')!.textContent).toBe('Smurfing, type two')
    expect(byTestId('graph-band-anchor')!.textContent).toBe('ACC-300')
    expect(byTestId('graph-band-demand')!.textContent).toContain('waiting for a decision')
    expect(byTestId('graph-band-position')!.textContent).toBe('2 of 7')

    byTestId('graph-band-next')!.click()
    byTestId('graph-band-previous')!.click()
    expect(band.emitted.next).toHaveLength(1)
    expect(band.emitted.previous).toHaveLength(1)
  })

  it('leads to the next finding after a decision, and back to the findings at the end', async () => {
    const band = await mount(
      GraphContextBand,
      {
        pattern: pattern(3, { stateId: patternStates.dismissed }),
        community: null,
        seedKey: 'AccountId',
        seedValue: 'ACC-300',
        hasNext: true,
        decided: true,
      },
      ['findings'],
    )

    expect(byTestId('graph-band-demand')!.textContent).toContain('Another finding is waiting')
    expect(byTestId('graph-band-next')!.className).toContain('btn-primary')
    expect(byTestId('graph-band-findings')).toBeNull()

    band.setProps({ hasNext: false })
    await nextTick()

    expect(byTestId('graph-band-demand')!.textContent).toContain('Nothing else is waiting')
    byTestId('graph-band-findings')!.click()
    expect(band.emitted.findings).toHaveLength(1)
  })

  it('offers no queue controls for a plain entity', async () => {
    await mount(GraphContextBand, {
      pattern: null,
      community: null,
      seedKey: 'DeviceId',
      seedValue: 'DEV-8831A',
    })

    expect(byTestId('graph-band-subject')!.textContent).toBe('Entity')
    expect(byTestId('graph-band-anchor')!.textContent).toBe('DEV-8831A')
    expect(byTestId('graph-band-queue')).toBeNull()
  })
})

describe('GraphPatternDecideDialog', () => {
  async function open(target: GraphPattern, initial: number | null = null): Promise<MountedVapor> {
    const dialog = await mount(
      GraphPatternDecideDialog,
      { open: false, pattern: target, initial },
      ['decide', 'close'],
    )

    dialog.setProps({ open: true })
    await nextTick()
    await nextTick()

    return dialog
  }

  function choose(id: string): void {
    const option = byTestId(id) as HTMLInputElement

    option.checked = true
    option.dispatchEvent(new Event('change', { bubbles: true }))
  }

  it('offers only the decisions the state allows', async () => {
    await open(pattern(3, { stateId: patternStates.seen }))

    expect(byTestId('graph-pattern-decide-option-seen')).toBeNull()
    expect(byTestId('graph-pattern-decide-option-dismissed')).not.toBeNull()
    expect(byTestId('graph-pattern-decide-option-cased')).not.toBeNull()
  })

  it('confirms the decision it was opened on', async () => {
    const dialog = await open(pattern(3), patternStates.dismissed)

    expect((byTestId('graph-pattern-decide-option-dismissed') as HTMLInputElement).checked).toBe(
      true,
    )
    byTestId('graph-pattern-decide-confirm')!.click()
    expect(dialog.emitted.decide).toEqual([[patternStates.dismissed, null]])
  })

  it('asks for the case before attaching and sends its id', async () => {
    const dialog = await open(pattern(3))

    expect((byTestId('graph-pattern-decide-confirm') as HTMLButtonElement).disabled).toBe(true)

    choose('graph-pattern-decide-option-cased')
    await nextTick()
    expect((byTestId('graph-pattern-decide-confirm') as HTMLButtonElement).disabled).toBe(true)

    const field = byTestId('graph-pattern-case-id') as HTMLInputElement

    field.value = '9044'
    field.dispatchEvent(new Event('input', { bubbles: true }))
    await nextTick()

    byTestId('graph-pattern-decide-confirm')!.click()
    expect(dialog.emitted.decide).toEqual([[patternStates.cased, 9044]])
  })

  it('says a pattern attached to a case cannot be decided again', async () => {
    await open(pattern(3, { stateId: patternStates.cased, caseId: 9044 }))

    expect(byTestId('graph-pattern-decide-none')).not.toBeNull()
    expect(byTestId('graph-pattern-decide-confirm')).toBeNull()
  })
})
