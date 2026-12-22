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
import type { Me } from '../../../auth/me'
import { caseActions, casePermissions } from '../caseActions'
import type {
  CaseAction,
  CaseActionContext,
  CaseActionId,
  CasePermissions,
} from '../caseActionTypes'

const none: CasePermissions = {
  canSuppress: false,
  canForce: false,
  canOverrideChecklist: false,
  mayTakeOver: false,
  mayComplete: false,
  mayStart: false,
  mayHold: false,
  mayRate: false,
  canViewReports: false,
  canFileReports: false,
  canApproveReports: false,
}

const t = (key: string): string => key

function context(patch: Partial<CaseActionContext> = {}): CaseActionContext {
  return {
    permissions: none,
    open: true,
    locked: false,
    mine: false,
    holder: '',
    busy: false,
    hasRow: true,
    statusName: 'Open',
    checklist: { required: 0, done: 0, breached: 0 },
    heldCount: 0,
    actionableCount: 0,
    tasks: [],
    startable: [],
    forms: [],
    macros: [],
    journal: { live: false, selected: 0, views: 0, taggable: false },
    view: {
      assessment: { loaded: true, likelihoodId: 0 },
      tags: { loaded: true, count: 0 },
      legalHold: { loaded: true, held: false },
      rating: { keyed: true, loaded: true, tierId: 0, pending: false },
      triage: { present: false, outcomeId: 0, stateId: 0 },
      qa: { loaded: true, eligible: false, reviews: 0 },
      findings: { loaded: true, count: 0 },
      links: { loaded: true, count: 0 },
      reports: { loaded: true, count: 0, awaiting: 0 },
    },
    ...patch,
  }
}

function find(
  list: CaseAction[],
  id: CaseActionId,
  args?: CaseAction['args'],
): CaseAction | undefined {
  return list.find(
    (action) =>
      action.id === id && (args === undefined || action.args?.key === args.key) && action.visible,
  )
}

function ids(patch: Partial<CaseActionContext>): string[] {
  return caseActions(context(patch), t)
    .filter((action) => action.visible)
    .map((action) => action.id)
}

const heldByOther = { locked: true, mine: false, holder: 'sam' }

describe('casePermissions', () => {
  const me = (permissions: number[]): Me => ({ permissions }) as Me

  it('maps the permission numbers to the flags', () => {
    expect(casePermissions(me([2, 62, 71, 18, 83, 82]))).toEqual({
      canSuppress: true,
      canForce: true,
      canOverrideChecklist: true,
      mayTakeOver: true,
      mayComplete: true,
      mayStart: true,
      mayHold: true,
      mayRate: true,
      canViewReports: false,
      canFileReports: false,
      canApproveReports: false,
    })
  })

  it('maps the report permissions 75, 76 and 77', () => {
    expect(casePermissions(me([75]))).toMatchObject({
      canViewReports: true,
      canFileReports: true,
      canApproveReports: false,
    })
    expect(casePermissions(me([76]))).toMatchObject({
      canViewReports: true,
      canFileReports: false,
      canApproveReports: true,
    })
    expect(casePermissions(me([77]))).toMatchObject({
      canViewReports: true,
      canFileReports: false,
      canApproveReports: false,
    })
  })

  it('grants nothing before the user is known or when the answer has no permissions', () => {
    expect(casePermissions(undefined)).toEqual(none)
    expect(casePermissions({} as Me)).toEqual(none)
  })
})

describe('caseActions visibility', () => {
  it('always offers the record actions', () => {
    expect(ids({})).toEqual(expect.arrayContaining(['note', 'research', 'status', 'close']))
  })

  it.each([
    ['override', { permissions: { ...none, canSuppress: true } }, true],
    ['override', {}, false],
    ['overrides', { permissions: { ...none, canSuppress: true } }, true],
    ['overrides', { actionableCount: 2 }, true],
    ['overrides', {}, false],
    ['checklist', { checklist: { required: 3, done: 1, breached: 0 } }, true],
    ['checklist', {}, true],
    ['diary', { hasRow: true }, true],
    ['diary', { hasRow: false }, false],
    ['hold', { heldCount: 1 }, true],
    ['hold', {}, false],
    [
      'process',
      { permissions: { ...none, mayStart: true }, startable: [{ definitionKey: 'a' }] },
      true,
    ],
    ['process', { startable: [{ definitionKey: 'a' }] }, false],
    ['process', { permissions: { ...none, mayStart: true } }, true],
    ['take', {}, true],
    ['take', { locked: true, mine: true, holder: 'alex' }, false],
    ['release', { locked: true, mine: true, holder: 'alex' }, true],
    ['release', {}, false],
    ['close', {}, true],
    ['close', { open: false }, false],
    ['reopen', { open: false }, true],
    ['reopen', {}, false],
    ['journalTags', {}, false],
    ['journalTags', { journal: { live: true, selected: 0, views: 0, taggable: true } }, false],
    ['journalTags', { journal: { live: true, selected: 2, views: 0, taggable: true } }, true],
    ['journalTagAll', {}, false],
    ['journalTagAll', { journal: { live: true, selected: 0, views: 0, taggable: false } }, true],
    ['journalViews', {}, false],
    ['journalViews', { journal: { live: true, selected: 0, views: 0, taggable: false } }, true],
  ] as [CaseActionId, Partial<CaseActionContext>, boolean][])(
    '%s is %s when offered by %j',
    (id, patch, shown) => {
      expect(ids(patch).includes(id)).toBe(shown)
    },
  )

  it('adds one step, form and macro entry per item', () => {
    const list = caseActions(
      context({
        tasks: [
          { taskId: 'a', name: 'First' },
          { taskId: 'b', name: 'Second' },
        ],
        forms: [{ id: 4, name: 'Form' }],
        macros: [{ id: 7, name: 'Macro' }],
      }),
      t,
    )

    expect(list.filter((action) => action.id === 'step').map((action) => action.hotkey)).toEqual([
      '.',
      undefined,
    ])
    expect(list.map((action) => action.commandId)).toEqual(
      expect.arrayContaining(['decide.form.4', 'decide.macro.7']),
    )
  })
})

describe('caseActions for the journal', () => {
  const live = { live: true, selected: 1, views: 3, taggable: true }

  it('disables Tag all matching with the reason when nothing can be tagged', () => {
    const action = caseActions(context({ journal: { ...live, taggable: false } }), t).find(
      (item) => item.id === 'journalTagAll',
    )

    expect(action?.disabled).toBe(true)
    expect(action?.disabledReason).not.toBe('')
  })

  it('enables Tag all matching without a reason when it can run', () => {
    const action = caseActions(context({ journal: live }), t).find(
      (item) => item.id === 'journalTagAll',
    )

    expect(action?.disabled).toBe(false)
    expect(action?.disabledReason).toBe('')
  })

  it('carries the saved view count as the badge of Saved views and never blocks on a held case', () => {
    const action = caseActions(context({ ...heldByOther, journal: live }), t).find(
      (item) => item.id === 'journalViews',
    )

    expect(action?.badge).toBe(3)
    expect(action?.disabled).toBe(false)
    expect(action?.material).toBe(false)
  })
})

describe('caseActions when the case is held by someone else', () => {
  it('disables the material actions with the held sentence when take over is not permitted', () => {
    const list = caseActions(context({ ...heldByOther, heldCount: 1 }), t)

    for (const id of ['status', 'close', 'hold'] as CaseActionId[]) {
      const action = find(list, id)!

      expect(action.disabled).toBe(true)
      expect(action.blocked).toBe(true)
      expect(action.disabledReason).toBe('caseDetail.decide.takeOver.heldTip')
    }
  })

  it('keeps the annotations available', () => {
    const list = caseActions(context(heldByOther), t)

    expect(find(list, 'note')!.disabled).toBe(false)
    expect(find(list, 'research')!.disabled).toBe(false)
  })

  it('leaves the material actions enabled for someone who may take over', () => {
    const list = caseActions(
      context({ ...heldByOther, permissions: { ...none, mayTakeOver: true } }),
      t,
    )

    expect(find(list, 'status')!.disabled).toBe(false)
    expect(find(list, 'status')!.tip).toBe('caseDetail.decide.takeOver.heldTip')
  })

  it('does not block anything on a closed case', () => {
    const list = caseActions(context({ ...heldByOther, open: false }), t)

    expect(find(list, 'status')!.disabled).toBe(false)
    expect(find(list, 'reopen')!.disabled).toBe(false)
  })

  it('offers no per process entries while blocked', () => {
    const list = caseActions(
      context({
        ...heldByOther,
        permissions: { ...none, mayStart: true },
        startable: [{ definitionKey: 'a' }],
      }),
      t,
    )

    expect(list.some((action) => action.commandId === 'decide.process.a')).toBe(false)
    expect(find(list, 'process')!.blocked).toBe(true)
  })

  it('disables close and reopen while a change is being sent', () => {
    expect(find(caseActions(context({ busy: true }), t), 'close')!.disabled).toBe(true)
    expect(find(caseActions(context({ busy: true, open: false }), t), 'reopen')!.disabled).toBe(
      true,
    )
  })
})

describe('caseActions keys', () => {
  it('gives each key to one visible action', () => {
    const list = caseActions(
      context({
        permissions: { ...none, canSuppress: true, mayStart: true },
        checklist: { required: 1, done: 0, breached: 0 },
        heldCount: 1,
        actionableCount: 1,
        startable: [{ definitionKey: 'a' }],
        tasks: [{ taskId: 'a', name: 'First' }],
      }),
      t,
    ).filter((action) => action.visible && action.hotkey !== undefined)

    const keys = list.map((action) => action.hotkey)

    expect(new Set(keys).size).toBe(keys.length)
    expect([...keys].sort()).toEqual(['.', 'a', 'c', 'd', 'h', 'n', 'o', 'p', 'r', 's', 't', 'x'])
  })
})

describe('caseActions Your view', () => {
  const rated = { ...none, mayHold: true, mayRate: true }

  it.each([
    ['assessment', {}, true],
    [
      'assessment',
      { view: { ...context().view, assessment: { loaded: false, likelihoodId: 0 } } },
      false,
    ],
    ['tags', {}, true],
    ['legalHold', { permissions: rated }, true],
    ['legalHold', {}, false],
    ['rating', { permissions: rated }, true],
    ['rating', {}, false],
    [
      'rating',
      {
        permissions: rated,
        view: { ...context().view, rating: { ...context().view.rating, keyed: false } },
      },
      false,
    ],
  ] as [CaseActionId, Partial<CaseActionContext>, boolean][])(
    'shows %s only when its permission and data allow',
    (id, patch, shown) => {
      expect(ids(patch).includes(id)).toBe(shown)
    },
  )

  it('states the own view, the tag count, the hold and the tier', () => {
    const list = caseActions(
      context({
        permissions: rated,
        view: {
          assessment: { loaded: true, likelihoodId: 3 },
          tags: { loaded: true, count: 2 },
          legalHold: { loaded: true, held: true },
          rating: { keyed: true, loaded: true, tierId: 1, pending: false },
          triage: { present: true, outcomeId: 1, stateId: 1 },
          qa: { loaded: true, eligible: true, reviews: 0 },
          findings: { loaded: true, count: 2 },
          links: { loaded: true, count: 0 },
          reports: { loaded: true, count: 0, awaiting: 0 },
        },
      }),
      t,
    )

    expect(find(list, 'assessment')!.state).toBe('caseDetail.assessment.high')
    expect(find(list, 'tags')!.state).toBe('caseDetail.decide.tile.tags.count')
    expect(find(list, 'legalHold')!.state).toBe('caseDetail.legalHold.held')
    expect(find(list, 'rating')!.state).toBe('entityRisk.tiers.1')
    expect(find(list, 'triage')!.state).toBe('caseDetail.decide.tile.triage.pending')
    expect(find(list, 'qa')!.state).toBe('caseDetail.decide.tile.qa.awaiting')
    expect(find(list, 'findings')!.state).toBe('caseDetail.decide.tile.findings.count')
  })

  it('shows triage only with a run and quality review only when eligible or already reviewed', () => {
    const base = context().view

    expect(ids({}).includes('triage')).toBe(false)
    expect(ids({}).includes('qa')).toBe(false)
    expect(ids({}).includes('findings')).toBe(true)
    expect(
      ids({ view: { ...base, triage: { present: true, outcomeId: 2, stateId: 2 } } }).includes(
        'triage',
      ),
    ).toBe(true)
    expect(
      ids({ view: { ...base, qa: { loaded: true, eligible: true, reviews: 0 } } }).includes('qa'),
    ).toBe(true)
    expect(
      ids({ view: { ...base, qa: { loaded: true, eligible: false, reviews: 1 } } }).includes('qa'),
    ).toBe(true)
  })

  it('disables entity rating with the reason on a closed case or while a change waits', () => {
    const closed = find(caseActions(context({ permissions: rated, open: false }), t), 'rating')!
    const pending = find(
      caseActions(
        context({
          permissions: rated,
          view: { ...context().view, rating: { ...context().view.rating, pending: true } },
        }),
        t,
      ),
      'rating',
    )!

    expect(closed.disabled).toBe(true)
    expect(closed.disabledReason).toBe('entityRisk.caseClosed')
    expect(pending.disabled).toBe(true)
    expect(pending.disabledReason).toBe('entityRisk.waiting')
  })

  it('does not make these actions wait for the case holder', () => {
    const list = caseActions(context({ permissions: rated, ...heldByOther }), t)

    for (const id of ['assessment', 'tags', 'legalHold', 'rating', 'findings'] as const)
      expect(find(list, id)!.disabled).toBe(false)
  })

  it('registers a palette command and no key for each', () => {
    const list = caseActions(context({ permissions: rated }), t)

    for (const id of ['assessment', 'tags', 'legalHold', 'rating'] as const) {
      expect(find(list, id)!.commandId).toBe(`decide.${id}`)
      expect(find(list, id)!.hotkey).toBeUndefined()
    }
  })
})

describe('caseActions more on the record', () => {
  const reporter = { ...none, canViewReports: true }

  it('always offers linked cases and offers regulatory reports only to a holder of 75, 76 or 77', () => {
    expect(ids({})).toContain('links')
    expect(ids({})).not.toContain('reports')
    expect(ids({ permissions: reporter })).toContain('reports')
  })

  it('states the number of linked cases and of reports, and which await approval', () => {
    const list = caseActions(
      context({
        permissions: reporter,
        view: {
          ...context().view,
          links: { loaded: true, count: 2 },
          reports: { loaded: true, count: 3, awaiting: 1 },
        },
      }),
      t,
    )

    expect(find(list, 'links')!.state).toBe('caseDetail.decide.tile.links.count')
    expect(find(list, 'reports')!.state).toBe('caseDetail.decide.tile.reports.awaiting')
    expect(find(list, 'reports')!.badge).toBe(1)
  })

  it('states nothing until the lists have loaded', () => {
    const list = caseActions(
      context({
        permissions: reporter,
        view: {
          ...context().view,
          links: { loaded: false, count: 0 },
          reports: { loaded: false, count: 0, awaiting: 0 },
        },
      }),
      t,
    )

    expect(find(list, 'links')!.state).toBe('')
    expect(find(list, 'reports')!.state).toBe('')
  })

  it('does not make links, reports or the held payment wait beyond the existing rules', () => {
    const list = caseActions(context({ ...heldByOther, permissions: reporter, heldCount: 1 }), t)

    expect(find(list, 'links')!.disabled).toBe(false)
    expect(find(list, 'reports')!.disabled).toBe(false)
    expect(find(list, 'hold')!.material).toBe(true)
  })

  it('registers a palette command and no key for each', () => {
    const list = caseActions(context({ permissions: reporter }), t)

    expect(find(list, 'links')!.commandId).toBe('decide.links')
    expect(find(list, 'reports')!.commandId).toBe('decide.reports')
    expect(find(list, 'links')!.hotkey).toBeUndefined()
    expect(find(list, 'reports')!.hotkey).toBeUndefined()
  })

  it.each([
    ['form', 'caseDetail.decide.tile.noneAvailableTip.form'],
    ['macro', 'caseDetail.decide.tile.noneAvailableTip.macro'],
    ['checklist', 'caseDetail.decide.tile.noneAvailableTip.checklist'],
    ['process', 'caseDetail.decide.tile.noneAvailableTip.process'],
  ] as [CaseActionId, string][])(
    'shows the %s tile greyed with 0 available and no key when nothing is offered',
    (id, reason) => {
      const action = find(
        caseActions(context({ permissions: { ...none, mayStart: true } }), t),
        id,
      )!

      expect(action.visible).toBe(true)
      expect(action.disabled).toBe(true)
      expect(action.blocked).toBe(false)
      expect(action.state).toBe('caseDetail.decide.tile.noneAvailable')
      expect(action.hotkey).toBeUndefined()
      expect(action.tileHotkey).toBeUndefined()
      expect(action.disabledReason).toBe(reason)
      expect(action.tip).toBe(reason)
    },
  )

  it('keeps a held case with nothing offered unavailable rather than offering a take over', () => {
    const action = find(caseActions(context(heldByOther), t), 'form')!

    expect(action.disabled).toBe(true)
    expect(action.blocked).toBe(false)
    expect(action.disabledReason).toBe('caseDetail.decide.tile.noneAvailableTip.form')
  })

  it.each([
    [
      'form',
      { forms: [{ id: 4, name: 'Contact' }] },
      'caseDetail.decide.tile.openForm.offered',
      undefined,
    ],
    [
      'macro',
      { macros: [{ id: 7, name: 'Escalate' }] },
      'caseDetail.decide.tile.macro.offered',
      undefined,
    ],
    [
      'checklist',
      { checklist: { required: 2, done: 1, breached: 0 } },
      'caseDetail.checklist.progress',
      'c',
    ],
    [
      'process',
      { permissions: { ...none, mayStart: true }, startable: [{ definitionKey: 'a' }] },
      'caseDetail.decide.tile.startProcess.offered',
      'p',
    ],
  ] as [CaseActionId, Partial<CaseActionContext>, string, string | undefined][])(
    'keeps the %s tile live and reading as before when one is offered',
    (id, patch, state, hotkey) => {
      const action = find(caseActions(context(patch), t), id)!

      expect(action.disabled).toBe(false)
      expect(action.disabledReason).toBe('')
      expect(action.state).toBe(state)
      expect(action.hotkey).toBe(hotkey)
    },
  )

  it('draws the Start tiles with a state line', () => {
    const list = caseActions(
      context({
        permissions: { ...none, mayStart: true },
        startable: [{ definitionKey: 'a' }, { definitionKey: 'b' }],
        forms: [{ id: 4, name: 'Contact' }],
        macros: [{ id: 7, name: 'Escalate' }],
      }),
      t,
    )

    expect(find(list, 'form')!.testid).toBe('case-decide-tab-form')
    expect(find(list, 'form')!.state).toBe('caseDetail.decide.tile.openForm.offered')
    expect(find(list, 'process')!.testid).toBe('case-decide-tab-process')
    expect(find(list, 'process')!.hotkey).toBe('p')
    expect(find(list, 'macro')!.testid).toBe('case-decide-tab-macro')
    expect(find(list, 'macro')!.commandId).toBe('decide.macro')
  })

  it('keeps the tile first so a launch without arguments finds it before the per item entries', () => {
    const list = caseActions(
      context({
        forms: [{ id: 4, name: 'Contact' }],
        macros: [{ id: 7, name: 'Escalate' }],
      }),
      t,
    )

    expect(list.find((action) => action.id === 'form')!.args).toBeUndefined()
    expect(list.find((action) => action.id === 'macro')!.args).toBeUndefined()
    expect(list.filter((action) => action.id === 'form')).toHaveLength(2)
  })

  it('disables the Start tiles for a held case without permission 18 and keeps them live with it', () => {
    const context_ = {
      ...heldByOther,
      forms: [{ id: 4, name: 'Contact' }],
      macros: [{ id: 7, name: 'Escalate' }],
    }
    const blocked = caseActions(context(context_), t)
    const allowed = caseActions(
      context({ ...context_, permissions: { ...none, mayTakeOver: true } }),
      t,
    )

    for (const id of ['form', 'macro'] as const) {
      expect(find(blocked, id)!.disabled).toBe(true)
      expect(find(allowed, id)!.disabled).toBe(false)
    }
  })
})
