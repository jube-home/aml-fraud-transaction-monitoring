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
import DecideOverridesDialog from '../../suppression/DecideOverridesDialog.vue'
import ChecklistOverrideDialog from '../checklist/ChecklistOverrideDialog.vue'
import { caseSubtitle } from './caseSubtitle'
import DecideAssessmentDialog from './DecideAssessmentDialog.vue'
import DecideChecklistDialog from './DecideChecklistDialog.vue'
import DecideCloseDialog from './DecideCloseDialog.vue'
import DecideDiaryDialog from './DecideDiaryDialog.vue'
import DecideEntityRatingDialog from './DecideEntityRatingDialog.vue'
import DecideFormsDialog from './DecideFormsDialog.vue'
import DecideHoldDialog from './DecideHoldDialog.vue'
import DecideLegalHoldDialog from './DecideLegalHoldDialog.vue'
import DecideLinksDialog from './DecideLinksDialog.vue'
import DecideMacroDialog from './DecideMacroDialog.vue'
import DecideNoteDialog from './DecideNoteDialog.vue'
import DecideProcessStartDialog from './DecideProcessStartDialog.vue'
import DecideProcessTaskDialog from './DecideProcessTaskDialog.vue'
import DecideResearchDialog from './DecideResearchDialog.vue'
import DecideStatusDialog from './DecideStatusDialog.vue'
import DecideQaDialog from './DecideQaDialog.vue'
import DecideReportsDialog from './DecideReportsDialog.vue'
import DecideTagsDialog from './DecideTagsDialog.vue'
import DecideTakeOverDialog from './DecideTakeOverDialog.vue'
import DecideTriageDialog from './DecideTriageDialog.vue'
import { injectCaseActions } from './useCaseActions'

const state = injectCaseActions()
const { detail, row, panel, gate, permissions, startable } = state

function closeDiscarded(): void {
  panel.value = null
  state.discardClose()
}
</script>

<template>
  <template v-if="detail">
    <DecideNoteDialog
      :open="panel === 'note'"
      :detail="detail"
      :actions="state.actions.data.value ?? []"
      :priorities="state.priorities.data.value ?? []"
      :tab="state.noteTab.value"
      :user-name="state.userName.value"
      @tab="state.noteTab.value = $event"
      @close="panel = null"
    />
    <DecideTakeOverDialog
      :open="panel === 'takeOver'"
      :detail="detail"
      @close="panel = null"
      @done="state.takenOver()"
    />
    <DecideResearchDialog :open="panel === 'research'" :detail="detail" @close="panel = null" />
    <DecideOverridesDialog
      :open="state.overridesOpen.value"
      :detail="detail"
      :can-request="permissions.canSuppress"
      :can-force="permissions.canForce"
      :start="panel === 'suppress' ? 'new' : 'requests'"
      :initial-id="state.approvalId.value"
      :held="state.lockedOut.value"
      :blocked="state.materialDisabled.value"
      :blocked-reason="state.lockedOut.value ? state.materialTip('') : ''"
      @close="state.closeOverrides()"
      @take-over="panel = 'takeOver'"
    />
    <DecideStatusDialog
      :open="panel === 'status'"
      :detail="detail"
      :statuses="state.statuses.data.value ?? []"
      :editable="state.open.value"
      :user-name="state.userName.value"
      :can-override-checklist="permissions.canOverrideChecklist"
      :can-open-step="state.gateStep.value !== null"
      @close="panel = null"
      @open-checklist="state.openChecklist()"
      @open-step="state.openGateStep()"
      @override-checklist="state.openOverride()"
    />
    <DecideChecklistDialog
      :open="panel === 'checklist'"
      :detail="detail"
      :user-name="state.userName.value"
      @close="panel = null"
      @take="state.take()"
    />
    <ChecklistOverrideDialog
      :open="panel === 'override'"
      :case-id="detail.id"
      :subtitle="caseSubtitle(detail.id, detail.caseKey, detail.caseKeyValue)"
      @close="panel = null"
    />
    <DecideDiaryDialog
      v-if="row"
      key="diaryDialog"
      :open="panel === 'diary'"
      :row="row"
      @close="panel = null"
    />
    <DecideProcessTaskDialog
      :open="panel === 'processTask'"
      :task="state.step.value"
      @close="panel = null"
    />
    <DecideProcessStartDialog
      :open="panel === 'processStart'"
      :case-id="detail.id"
      :case-key="detail.caseKey"
      :case-key-value="detail.caseKeyValue"
      :startable="startable"
      :initial-key="state.startKey.value"
      @choose="state.startKey.value = $event"
      @close="panel = null"
    />
    <DecideHoldDialog
      :open="panel === 'hold'"
      :detail="detail"
      :focus="state.holdFocus.value"
      @close="panel = null"
    />
    <DecideAssessmentDialog :open="panel === 'assessment'" :detail="detail" @close="panel = null" />
    <DecideTagsDialog :open="panel === 'tags'" :detail="detail" @close="panel = null" />
    <DecideTriageDialog
      :open="panel === 'triage'"
      :detail="detail"
      @accepted="state.prefillClose($event)"
      @close="panel = null"
    />
    <DecideQaDialog :open="panel === 'qa'" :detail="detail" @close="panel = null" />
    <DecideLegalHoldDialog
      :open="panel === 'legalHold'"
      :detail="detail"
      :allowed="permissions.mayHold"
      @close="panel = null"
    />
    <DecideEntityRatingDialog
      :open="panel === 'rating'"
      :detail="detail"
      :allowed="permissions.mayRate"
      @close="panel = null"
    />
    <DecideFormsDialog
      :open="panel === 'forms'"
      :detail="detail"
      :form-id="state.formId.value"
      :forms="state.forms.data.value ?? []"
      @choose="state.formId.value = $event"
      @close="panel = null"
    />
    <DecideMacroDialog
      :open="panel === 'macro'"
      :detail="detail"
      :macros="state.macros.data.value ?? []"
      :macro-id="state.macroId.value"
      :busy="state.runMacro.isPending.value"
      :problem="state.macroProblem.value"
      @choose="state.macroId.value = $event"
      @run="state.runMacro.mutate($event)"
      @close="panel = null"
    />

    <DecideCloseDialog
      v-model:reason-id="state.closeReasonId.value"
      v-model:note="state.closeNote.value"
      :open="panel === 'close'"
      :detail="detail"
      :gate="gate"
      :can-open-step="state.gateStep.value !== null"
      :problem="state.closeProblem.value"
      :blocked-reason="state.materialDisabled.value ? state.materialTip('') : ''"
      :busy="state.change.isPending.value"
      :reason-ids="state.closeReasonIds"
      @close="closeDiscarded()"
      @confirm="state.close()"
      @open-checklist="state.openChecklist()"
      @open-step="state.openGateStep()"
      @override="state.openOverride()"
    />
    <DecideLinksDialog :open="panel === 'links'" :detail="detail" @close="panel = null" />
    <DecideReportsDialog
      :open="panel === 'reports'"
      :detail="detail"
      :can-file="permissions.canFileReports"
      :can-approve="permissions.canApproveReports"
      :focus="state.reportFocus.value"
      @close="panel = null"
    />
  </template>
</template>
