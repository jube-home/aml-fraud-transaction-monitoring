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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { StickyNote } from 'lucide-vue-next'
import ApiAlert from '../../components/ApiAlert.vue'
import CaseActionLauncher from './CaseActionLauncher.vue'
import TallySection from '../../components/TallySection.vue'
import CaseNoteItem from './CaseNoteItem.vue'
import { narrativeChains, timelineNotes } from './noteGroups'
import type { CaseNoteEntry } from './types'

const props = withDefaults(
  defineProps<{
    notes: CaseNoteEntry[]
    loading: boolean
    failed: boolean
    caseId?: number
    closed?: boolean
    narrativeEnabled?: boolean
  }>(),
  { caseId: undefined, closed: undefined, narrativeEnabled: undefined },
)

const { t } = useI18n()

const chains = computed(() => narrativeChains(props.notes))

const status = computed((): 'off' | 'closed' | null => {
  if (props.caseId === undefined || props.narrativeEnabled === undefined) return null
  if (chains.value.some((chain) => chain.caseId === props.caseId)) return null
  if (!props.narrativeEnabled) return 'off'

  return props.closed === true ? 'closed' : null
})
const timeline = computed(() => timelineNotes(props.notes))
</script>

<template>
  <div class="contents">
    <ApiAlert
      v-if="status === 'off'"
      kind="info"
      class="basis-full"
      data-testid="case-narrative-off"
    >
      {{ t('caseDetail.notes.narrative.status.off') }}
    </ApiAlert>
    <ApiAlert
      v-else-if="status === 'closed'"
      kind="info"
      class="basis-full"
      data-testid="case-narrative-closed"
    >
      {{ t('caseDetail.notes.narrative.status.closed') }}
    </ApiAlert>
    <TallySection
      :label="t('caseDetail.notes.heading')"
      :count="timeline.length"
      :loading="loading"
      :failed="failed"
      :failed-text="t('caseDetail.notes.failed')"
      testid="case-notes"
    >
      <template #icon>
        <StickyNote class="size-4" />
      </template>
      <template #actions>
        <CaseActionLauncher action="note" density="button" place="notes" />
      </template>
      <ul
        v-if="timeline.length > 0"
        key="list"
        class="list rounded-box border border-base-300 bg-base-100"
      >
        <CaseNoteItem v-for="note in timeline" :key="note.id" :note="note" />
      </ul>
    </TallySection>
  </div>
</template>
