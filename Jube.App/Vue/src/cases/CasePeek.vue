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
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ExternalLink, X } from 'lucide-vue-next'
import CaseDiaryPanel from './CaseDiaryPanel.vue'
import CaseSummaryBody from './CaseSummaryBody.vue'
import GridRowSummary from '../components/GridRowSummary.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { casesApi } from './api'
import { isolate, joinIsolated } from './isolate'
import { caseLabel } from './labels'
import { plainText } from './detail/text'
import { useViewRefresh } from './detail/useViewRefresh'

const props = defineProps<{ caseId: number; closable?: boolean; readOnly?: boolean }>()

const emit = defineEmits<{ close: []; open: [caseId: number] }>()

const { t } = useI18n()
const { number, dateTime } = useFormat()

const view = useViewRefresh()

const summary = useQuery({
  queryKey: computed(() => ['service', 'Case', 'summary', props.caseId] as const),
  queryFn: () => view(props.caseId, (refresh) => casesApi.summary(props.caseId, refresh)),
  staleTime: 15_000,
})

const data = computed(() => summary.data.value)

const childDirty = useDirtyScope()
const discard = useDiscardAsk()

async function close(): Promise<void> {
  if (childDirty.value && !(await discard())) return

  emit('close')
}

const hasTrail = computed(
  () => !!data.value && (data.value.stays.length > 0 || data.value.riskHistory.length > 1),
)
</script>

<template>
  <GridRowSummary testid="cases-peek" role="region" :aria-label="t('cases.peek.label')">
    <PanelCard :title="caseLabel(caseId)" compact>
      <template #actions>
        <div class="ms-auto flex flex-wrap items-center gap-2">
          <button
            v-if="closable"
            key="close"
            type="button"
            class="btn btn-ghost btn-sm btn-square"
            :aria-label="t('cases.peek.close')"
            data-testid="cases-peek-close"
            @click="close"
          >
            <X class="size-4" aria-hidden="true" />
          </button>
          <button
            type="button"
            class="btn btn-primary btn-sm"
            data-testid="cases-peek-open"
            @click="emit('open', caseId)"
          >
            <ExternalLink class="size-4" aria-hidden="true" />
            {{ t('cases.action.open') }}
          </button>
        </div>
      </template>

      <div
        v-if="summary.isPending.value"
        key="loading"
        class="flex flex-col gap-2"
        role="status"
        data-testid="cases-peek-loading"
      >
        <span class="sr-only">{{ t('cases.peek.loading') }}</span>
        <div class="skeleton h-6 w-40"></div>
        <div class="skeleton h-24 w-full"></div>
      </div>

      <div v-else-if="summary.isError.value" key="error" role="alert" class="alert alert-error">
        <span>{{ t('cases.peek.failed') }}</span>
      </div>

      <CaseSummaryBody v-else-if="data" key="lane" :case-id="caseId" :data="data" part="lane" />
    </PanelCard>

    <PanelCard v-if="data" key="evidence" :title="t('cases.peek.card.evidence')" compact>
      <CaseSummaryBody :case-id="caseId" :data="data" part="story" />
    </PanelCard>

    <div v-if="data" key="cards" class="grid min-w-0 items-start gap-3 lg:grid-cols-2 *:min-w-0">
      <PanelCard
        v-if="data.narrative?.text"
        key="narrative"
        :title="t('cases.peek.narrative')"
        compact
      >
        <template v-if="data.narrative.fixed" #actions>
          <span
            class="badge badge-success badge-soft badge-sm"
            data-testid="cases-peek-narrative-fixed"
            >{{ t('caseDetail.narrativeBand.fixed') }}</span
          >
        </template>
        <p
          class="line-clamp-4 text-sm break-words whitespace-pre-line"
          data-testid="cases-peek-narrative"
        >
          {{ plainText(data.narrative.text) }}
        </p>
      </PanelCard>

      <PanelCard v-if="hasTrail" key="trail" :title="t('cases.peek.card.trail')" compact>
        <CaseSummaryBody :case-id="caseId" :data="data" part="record" />
      </PanelCard>

      <PanelCard v-if="!readOnly" key="followUp" :title="t('cases.peek.card.followUp')" compact>
        <CaseDiaryPanel :row="data.case" />
      </PanelCard>

      <PanelCard :title="t('cases.peek.card.record')" compact>
        <section class="flex flex-col gap-1" data-testid="cases-peek-key">
          <h4 class="text-sm heading-title">{{ t('cases.peek.keyHistory') }}</h4>
          <p class="font-mono text-xs">
            {{
              t('cases.peek.keySummary', {
                closed: number(data.keyHistory.closed),
                confirmed: number(data.keyHistory.confirmed),
                open: number(data.keyHistory.otherOpenCases),
              })
            }}
          </p>
        </section>

        <section v-if="data.notes.length > 0" key="notes" class="flex flex-col gap-1">
          <h4 class="text-sm heading-title">{{ t('cases.peek.notes') }}</h4>
          <ul class="list">
            <li v-for="(note, index) in data.notes" :key="index" class="list-row px-0 py-1">
              <div class="list-col-grow">
                <div class="text-sm break-words whitespace-pre-wrap">{{ isolate(note.note) }}</div>
                <div class="font-mono text-xs text-base-content/70">
                  {{ joinIsolated([note.user, note.date ? dateTime(note.date) : '']) }}
                </div>
              </div>
            </li>
          </ul>
        </section>
      </PanelCard>
    </div>
  </GridRowSummary>
</template>
