<!-- Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 -->

<script setup vapor lang="ts">
import { Lock, LockOpen, UserRoundCheck } from 'lucide-vue-next'
import { useI18n } from 'vue-i18n'
import FieldHelp from '../../components/FieldHelp.vue'
import PanelCard from '../../components/PanelCard.vue'
import RefreshButton from '../../components/RefreshButton.vue'
import HotkeyHint from '../../hotkeys/HotkeyHint.vue'
import { useCollapsedCards } from '../../preferences/useCollapsedCards'
import { useProcessRefresh } from '../../process/liveRefresh'
import CaseActionLauncher from './CaseActionLauncher.vue'
import CaseDecisionBanner from './CaseDecisionBanner.vue'
import DecideNextSteps from './DecideNextSteps.vue'
import { injectCaseActions } from './useCaseActions'

const cards = useCollapsedCards()
const { t } = useI18n()

const actions = injectCaseActions()
const {
  detail,
  userName,
  open,
  mine,
  heldByOther,
  holder,
  permissions,
  change,
  nextSteps,
  startGroupShown,
} = actions

const { refresh: refreshProcess, refreshing: refreshingProcess } = useProcessRefresh(
  () => actions.caseId.value,
)

function moveFocus(event: KeyboardEvent): void {
  const from = event.target

  if (
    !(from instanceof HTMLButtonElement) &&
    !(from instanceof HTMLElement && from.tagName === 'SUMMARY')
  )
    return
  if (
    !['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key) ||
    event.ctrlKey ||
    event.metaKey ||
    event.altKey
  )
    return

  const root = event.currentTarget as HTMLElement
  const stops = [...root.querySelectorAll<HTMLElement>('button:not([disabled]), summary')].filter(
    (stop) =>
      stop.checkVisibility?.({ visibilityProperty: true }) ?? stop.getClientRects().length > 0,
  )
  const at = stops.indexOf(from)

  if (at < 0) return

  const to =
    event.key === 'Home'
      ? 0
      : event.key === 'End'
        ? stops.length - 1
        : at + (event.key === 'ArrowDown' ? 1 : -1)

  if (to < 0 || to >= stops.length) return

  event.preventDefault()
  stops[to]!.focus()
}
</script>

<template>
  <aside
    v-if="detail"
    class="@container flex min-w-0 flex-col gap-4 rounded-box border border-base-300 bg-base-100 p-4"
    :aria-label="t('caseDetail.decide.title')"
    data-testid="case-decide"
    @keydown="moveFocus"
  >
    <div class="flex items-center gap-1">
      <h3 class="text-sm heading-title">{{ t('caseDetail.decide.title') }}</h3>
      <HotkeyHint id="case.decide" />
      <FieldHelp :label="t('caseDetail.decide.title')" :text="t('caseDetail.help.decide.title')" />
      <div class="ms-auto">
        <RefreshButton
          :busy="refreshingProcess"
          testid="case-decide-refresh"
          @refresh="refreshProcess"
        />
      </div>
    </div>

    <section
      class="flex items-center gap-3 rounded-box bg-base-200 p-3"
      data-testid="case-decide-owner"
    >
      <span class="grid size-9 shrink-0 place-items-center rounded-field bg-base-100">
        <Lock v-if="detail.locked" class="size-5" aria-hidden="true" />
        <LockOpen v-else class="size-5" aria-hidden="true" />
      </span>
      <div class="flex min-w-0 flex-1 flex-col">
        <span v-if="mine" key="mine" class="text-sm font-medium">
          {{ t('caseDetail.decide.heldByYou') }}
        </span>
        <span v-else-if="heldByOther" key="other" class="truncate text-sm font-medium">
          {{ t('caseDetail.header.heldBy', { user: detail.lockedUser ?? '' }) }}
        </span>
        <span v-else key="free" class="text-sm font-medium">{{ t('caseDetail.header.free') }}</span>
        <span
          v-if="heldByOther && open && !permissions.mayTakeOver"
          key="needs"
          class="text-xs text-base-content/70"
          data-testid="case-takeover-needs"
        >
          {{ t('caseDetail.decide.takeOver.needsPermission') }}
        </span>
      </div>
      <div
        v-if="!detail.locked"
        key="take"
        class="tooltip tooltip-left"
        :data-tip="t('caseDetail.decide.tile.take.tip')"
      >
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!open || change.isPending.value"
          data-testid="case-take"
          @click="actions.take()"
        >
          {{ t('caseDetail.decide.tile.take.label') }}
          <HotkeyHint id="decide.key.t" />
        </button>
      </div>
      <div
        v-else-if="heldByOther && open"
        key="takeover"
        class="tooltip tooltip-left"
        :data-tip="
          permissions.mayTakeOver
            ? t('caseDetail.decide.takeOver.tip', { user: holder })
            : t('caseDetail.decide.takeOver.needsPermission')
        "
      >
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!permissions.mayTakeOver"
          data-testid="case-takeover"
          @click="actions.launch('takeOver')"
        >
          <UserRoundCheck class="size-4" aria-hidden="true" />
          {{ t('caseDetail.decide.takeOver.label') }}
        </button>
      </div>
      <div
        v-else-if="mine"
        key="release"
        class="tooltip tooltip-left"
        :data-tip="t('caseDetail.decide.tile.release.tip')"
      >
        <button
          type="button"
          class="btn btn-sm"
          :disabled="change.isPending.value"
          data-testid="case-release"
          @click="actions.release()"
        >
          {{ t('caseDetail.decide.tile.release.label') }}
          <HotkeyHint id="decide.key.t" />
        </button>
      </div>
    </section>

    <CaseDecisionBanner :case-id="detail.id" :user-name="userName" />

    <PanelCard
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.cards.nextSteps')"
      :hint="t('caseDetail.cardHints.nextSteps')"
      data-testid="case-decide-next-steps"
    >
      <DecideNextSteps
        :tasks="nextSteps"
        :first-hotkey="
          nextSteps[0] ? actions.keyOf('step', { taskId: nextSteps[0].taskId }) : undefined
        "
        @select="(task) => actions.launch('step', { taskId: task.taskId })"
      />
    </PanelCard>

    <PanelCard
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.cards.record')"
      :hint="t('caseDetail.cardHints.record')"
      data-testid="case-decide-record-card"
    >
      <div
        class="grid min-w-0 grid-cols-1 gap-2 *:min-w-0 @xl:grid-cols-2 @xl:[&>*:last-child:nth-child(odd)]:col-span-2"
      >
        <CaseActionLauncher action="note" />
        <CaseActionLauncher action="research" />
        <CaseActionLauncher action="diary" />
      </div>
    </PanelCard>

    <PanelCard
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.cards.decide')"
      :hint="t('caseDetail.cardHints.decide')"
      data-testid="case-decide-decide-card"
    >
      <div
        class="grid min-w-0 grid-cols-1 gap-2 *:min-w-0 @xl:grid-cols-2 @xl:[&>*:last-child:nth-child(odd)]:col-span-2"
        data-testid="case-decide-actions"
      >
        <CaseActionLauncher action="status" />
        <CaseActionLauncher action="checklist" />
        <CaseActionLauncher action="overrides" />
        <CaseActionLauncher action="hold" />
      </div>
      <div class="border-t border-base-300 pt-3">
        <CaseActionLauncher action="close" />
        <CaseActionLauncher action="reopen" />
      </div>
    </PanelCard>

    <PanelCard
      v-if="startGroupShown"
      key="startCard"
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.group.start')"
      :hint="t('caseDetail.cardHints.start')"
      data-testid="case-decide-start-card"
    >
      <div
        class="grid min-w-0 grid-cols-1 gap-2 *:min-w-0 @xl:grid-cols-2 @xl:[&>*:last-child:nth-child(odd)]:col-span-2 items-start"
        data-testid="case-decide-start-tiles"
      >
        <CaseActionLauncher action="form" />
        <CaseActionLauncher action="process" />
        <CaseActionLauncher action="macro" />
      </div>
    </PanelCard>

    <PanelCard
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.cards.yourView')"
      :hint="t('caseDetail.cardHints.yourView')"
      data-testid="case-decide-view-card"
    >
      <div
        class="grid min-w-0 grid-cols-1 gap-2 *:min-w-0 @xl:grid-cols-2 @xl:[&>*:last-child:nth-child(odd)]:col-span-2 items-start"
        data-testid="case-decide-cards"
      >
        <CaseActionLauncher action="triage" />
        <CaseActionLauncher action="assessment" />
        <CaseActionLauncher action="findings" />
        <CaseActionLauncher action="rating" />
        <CaseActionLauncher action="tags" />
        <CaseActionLauncher action="qa" />
        <CaseActionLauncher action="legalHold" />
      </div>
    </PanelCard>

    <div class="relative min-w-0">
      <details
        class="collapse collapse-arrow rounded-box border border-base-300 bg-base-100"
        data-testid="case-decide-more"
        :open="cards.isOpen('caseDecide:more')"
        @toggle="cards.toggled('caseDecide:more', $event)"
      >
        <summary
          class="collapse-title min-h-0 rounded-t-box border-t-2 border-t-accent bg-base-200 py-2 pe-20 text-sm heading-title"
        >
          {{ t('caseDetail.decide.group.more') }}
        </summary>
        <div
          class="collapse-content grid min-w-0 grid-cols-1 gap-2 *:min-w-0 @xl:grid-cols-2 @xl:[&>*:last-child:nth-child(odd)]:col-span-2 items-start px-2 pb-2"
        >
          <CaseActionLauncher action="links" />
          <CaseActionLauncher action="reports" />
        </div>
      </details>
      <div class="absolute end-12 top-1.5">
        <FieldHelp
          :label="t('caseDetail.decide.group.more')"
          :text="t('caseDetail.cardHints.more')"
        />
      </div>
    </div>
  </aside>
</template>
