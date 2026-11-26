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

import { durationText, relativeText, type Translate } from '../cases/duration'
import { waitingOnPerson, waitingOnRole, type DecisionWaiting } from '../cases/detail/decisionApi'
import type { GridColumn } from '../components/dataGridTypes'

export interface DecisionWaitingItem {
  rowId: string
  id: number
  caseId: number
  key: string
  href: string | null
  kindLabel: string
  process: string
  stepName: string | null
  who: string
  requester: string
  createdIso: string
  expiresIso: string | null
  attention: boolean
  onlyRequester: boolean
  nobody: boolean
  expiresSoon: boolean
  stuck: boolean
  mayWithdraw: boolean
}

export interface DecisionWaitingContext {
  t: Translate
  number: (value: number) => string
  nowMs: number
}

export const expiresSoonHours = 24

export function expiresSoon(expiresIso: string | null, nowMs: number): boolean {
  return (
    expiresIso !== null && new Date(expiresIso).getTime() - nowMs <= expiresSoonHours * 3_600_000
  )
}

export function decisionWaitingItem(
  row: DecisionWaiting,
  context: {
    t: Translate
    nowMs: number
    href: string | null
    userName: string
    administrator: boolean
  },
): DecisionWaitingItem {
  const { t } = context
  const onlyRequester = row.approversKnown && row.requesterIsOnlyApprover
  const nobody = row.approversKnown && !row.requesterIsOnlyApprover && row.approverCount === 0
  const soon = expiresSoon(row.expiresDate, context.nowMs)

  let who = ''

  if (row.waitingOnName) {
    who =
      row.waitingOnKind === waitingOnRole
        ? t('decisionWaiting.forRole', { role: row.waitingOnName })
        : row.waitingOnKind === waitingOnPerson
          ? t('decisionWaiting.forPerson', { person: row.waitingOnName })
          : ''
  }

  return {
    rowId: String(row.id),
    id: row.id,
    caseId: row.caseId,
    key: row.caseKeyValue ?? String(row.caseId),
    href: context.href,
    kindLabel: t(`caseDetail.decision.kinds.${row.kind}`),
    process: row.definitionName ?? row.definitionKey ?? '',
    stepName: row.stepName,
    who,
    requester: row.requester,
    createdIso: row.createdDate,
    expiresIso: row.expiresDate,
    attention: onlyRequester || nobody || soon || row.hasIncident,
    onlyRequester,
    nobody,
    expiresSoon: soon,
    stuck: row.hasIncident,
    mayWithdraw: row.requester === context.userName || context.administrator,
  }
}

export function byAttention(a: DecisionWaitingItem, b: DecisionWaitingItem): number {
  return Number(b.attention) - Number(a.attention) || a.createdIso.localeCompare(b.createdIso)
}

function element(tag: string, className: string, text?: string): HTMLElement {
  const created = document.createElement(tag)

  created.className = className
  if (text !== undefined) created.textContent = text

  return created
}

export function keyCell(
  item: DecisionWaitingItem,
  open: (item: DecisionWaitingItem) => void,
): HTMLElement {
  const link = document.createElement('a')

  link.className = 'link link-primary font-mono text-sm'
  link.textContent = item.key
  link.dataset.testid = `decision-waiting-key-${item.rowId}`

  if (item.href) link.setAttribute('href', item.href)

  link.addEventListener('click', (event) => {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return

    event.preventDefault()
    open(item)
  })

  return link
}

export function stepCell(item: DecisionWaitingItem, t: Translate): HTMLElement {
  const holder = element('div', 'flex flex-col leading-tight py-0.5')

  holder.dataset.testid = `decision-waiting-step-${item.rowId}`

  if (item.stepName) holder.append(element('strong', 'font-semibold', item.stepName))
  if (item.who) holder.append(element('span', 'text-base-content/70 text-xs', item.who))
  if (!item.stepName && !item.who)
    holder.append(element('span', 'text-base-content/70 text-xs', t('decisionWaiting.noStep')))

  return holder
}

export function expiresCell(
  item: DecisionWaitingItem,
  context: DecisionWaitingContext,
): HTMLElement {
  const holder = element('div', 'flex flex-wrap items-center gap-1.5 py-0.5')

  holder.dataset.testid = `decision-waiting-expires-${item.rowId}`

  if (item.expiresIso === null) {
    holder.append(
      element('span', 'text-base-content/70 text-xs', context.t('decisionWaiting.neverExpires')),
    )

    return holder
  }

  const when = element(
    'span',
    'font-mono text-xs text-base-content/70',
    relativeText(context.t, item.expiresIso, context.nowMs, context.number),
  )

  when.title = new Date(item.expiresIso).toLocaleString()
  holder.append(when)

  return holder
}

export function flagsCell(item: DecisionWaitingItem, t: Translate): HTMLElement {
  const holder = element('div', 'flex flex-wrap items-center gap-1 py-0.5')

  holder.dataset.testid = `decision-waiting-flags-${item.rowId}`

  const add = (key: string, text: string, tone: string): void => {
    const badge = element('span', `badge ${tone} badge-sm`, text)

    badge.dataset.testid = `decision-waiting-flag-${key}-${item.rowId}`
    holder.append(badge)
  }

  if (item.onlyRequester)
    add('onlyRequester', t('decisionWaiting.flag.onlyRequester'), 'badge-error')
  if (item.nobody) add('nobody', t('decisionWaiting.flag.nobody'), 'badge-error')
  if (item.stuck) add('stuck', t('decisionWaiting.flag.stuck'), 'badge-error')
  if (item.expiresSoon) add('expiresSoon', t('decisionWaiting.flag.expiresSoon'), 'badge-warning')

  return holder
}

export function decisionWaitingColumns(
  context: DecisionWaitingContext,
  open: (item: DecisionWaitingItem) => void,
): GridColumn[] {
  const { t } = context

  return [
    {
      field: 'key',
      title: t('decisionWaiting.column.case'),
      width: 160,
      draw: (row) => keyCell(row as DecisionWaitingItem, open),
    },
    { field: 'kindLabel', title: t('decisionWaiting.column.kind'), width: 210 },
    { field: 'process', title: t('decisionWaiting.column.process'), width: 170 },
    {
      field: 'stepName',
      title: t('decisionWaiting.column.step'),
      minWidth: 220,
      draw: (row) => stepCell(row as DecisionWaitingItem, t),
    },
    { field: 'requester', title: t('decisionWaiting.column.requester'), width: 140 },
    {
      field: 'createdIso',
      title: t('decisionWaiting.column.age'),
      width: 120,
      format: (value) =>
        value
          ? t('cases.needsAction.ago', {
              duration: durationText(
                t,
                (context.nowMs - new Date(String(value)).getTime()) / 60_000,
                context.number,
              ),
            })
          : '',
    },
    {
      field: 'expiresIso',
      title: t('decisionWaiting.column.expires'),
      width: 150,
      draw: (row) => expiresCell(row as DecisionWaitingItem, context),
    },
    {
      field: 'attention',
      title: t('decisionWaiting.column.attention'),
      width: 230,
      draw: (row) => flagsCell(row as DecisionWaitingItem, t),
    },
    {
      field: 'actions',
      title: t('decisionWaiting.column.actions'),
      hiddenTitle: t('decisionWaiting.column.actions'),
      width: 190,
      pinned: true,
      actions: (row) => {
        const item = row as DecisionWaitingItem

        return [
          { id: 'open', label: t('decisionWaiting.open') },
          ...(item.mayWithdraw ? [{ id: 'withdraw', label: t('decisionWaiting.withdraw') }] : []),
        ]
      },
    },
  ]
}
