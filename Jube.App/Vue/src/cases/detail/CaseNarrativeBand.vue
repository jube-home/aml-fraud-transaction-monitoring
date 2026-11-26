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
import { FileText } from 'lucide-vue-next'
import CaseNarrativeCard from './CaseNarrativeCard.vue'
import NarrativeRefreshButton from './NarrativeRefreshButton.vue'
import { narrativeChains } from './noteGroups'
import type { CaseNoteEntry } from './types'

const props = defineProps<{
  caseId: number
  notes: CaseNoteEntry[]
  closed?: boolean
  narrativeEnabled?: boolean
}>()

const { t } = useI18n()

const chain = computed(
  () => narrativeChains(props.notes).find((entry) => entry.caseId === props.caseId) ?? null,
)
const waiting = computed(
  () => chain.value === null && props.narrativeEnabled === true && props.closed !== true,
)
</script>

<template>
  <section
    v-if="chain"
    class="min-w-0"
    :aria-label="t('caseDetail.narrativeBand.label')"
    data-testid="case-narrative-band"
  >
    <CaseNarrativeCard :chain="chain" :closed="closed" />
  </section>
  <section
    v-else-if="waiting"
    class="flex min-w-0 flex-wrap items-center gap-2 rounded-box border border-base-300 bg-base-100 px-4 py-2 text-sm"
    :aria-label="t('caseDetail.narrativeBand.label')"
    data-testid="case-narrative-band-waiting"
  >
    <FileText class="size-4 text-base-content/70" aria-hidden="true" />
    <span class="text-base-content/70">{{ t('caseDetail.notes.narrative.status.waiting') }}</span>
    <span class="ms-auto"><NarrativeRefreshButton :case-id="caseId" :closed="closed" /></span>
  </section>
</template>
