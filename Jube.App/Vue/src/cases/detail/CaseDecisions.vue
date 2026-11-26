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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { Scale } from 'lucide-vue-next'
import { formatWhen } from '../../process/instanceApi'
import BpmnPreview from '../../process/BpmnPreview.vue'
import {
  decisionAllKey,
  decisionApi,
  decisionDetailKey,
  pendingState,
  progressMarkers,
} from './decisionApi'

const props = defineProps<{ caseId: number }>()

const { t, locale } = useI18n()
const opened = ref<number | null>(null)

const requests = useQuery({
  queryKey: computed(() => decisionAllKey(props.caseId)),
  queryFn: () => decisionApi.all(props.caseId),
  staleTime: 10_000,
  retry: false,
})

const rows = computed(() => (Array.isArray(requests.data.value) ? requests.data.value : []))

const detail = useQuery({
  queryKey: computed(() => decisionDetailKey(opened.value ?? 0)),
  queryFn: () => decisionApi.detail(opened.value ?? 0),
  enabled: computed(() => opened.value !== null),
  refetchInterval: 10_000,
  retry: false,
})

const markers = computed(() =>
  detail.data.value
    ? progressMarkers(detail.data.value.activities)
    : { completed: [], active: [], incident: [] },
)

function toggle(id: number): void {
  opened.value = opened.value === id ? null : id
}
</script>

<template>
  <section
    v-if="rows.length > 0"
    class="mt-3 flex min-w-0 flex-col gap-2"
    data-testid="case-decisions"
  >
    <h3 class="flex items-center gap-2 text-sm font-semibold">
      <Scale class="size-4" aria-hidden="true" />
      {{ t('caseDetail.decision.historyTitle') }}
    </h3>

    <ul class="flex flex-col gap-2 text-sm">
      <li
        v-for="row in rows"
        :key="row.id"
        class="flex min-w-0 flex-col gap-1"
        :data-testid="`decision-row-${row.id}`"
      >
        <div class="flex flex-wrap items-center gap-2">
          <span class="font-medium">{{ t(`caseDetail.decision.kinds.${row.kind}`) }}</span>
          <span
            class="badge badge-sm"
            :class="row.state === pendingState ? 'badge-info' : 'badge-ghost'"
          >
            {{ t(`caseDetail.decision.states.${row.state}`) }}
          </span>
          <span class="text-base-content/70 text-xs">
            {{
              t('caseDetail.decision.askedBy', {
                user: row.requester,
                when: formatWhen(row.createdDate, locale),
              })
            }}
          </span>
          <button
            type="button"
            class="btn btn-xs ms-auto"
            :data-testid="`decision-toggle-${row.id}`"
            @click="toggle(row.id)"
          >
            {{
              opened === row.id
                ? t('caseDetail.decision.hideProcess')
                : t('caseDetail.decision.showProcess')
            }}
          </button>
        </div>

        <p v-if="row.decisionReason" class="text-xs">
          {{ t('caseDetail.decision.reason', { reason: row.decisionReason }) }}
        </p>

        <div
          v-if="opened === row.id && detail.data.value"
          class="flex min-w-0 flex-col gap-1"
          :data-testid="`decision-detail-${row.id}`"
        >
          <p v-if="detail.data.value.request.decidedUser" class="text-xs">
            {{
              t('caseDetail.decision.decidedBy', {
                user: detail.data.value.request.decidedUser ?? '',
                when: formatWhen(detail.data.value.request.decidedDate, locale),
              })
            }}
          </p>
          <p class="text-xs" data-testid="decision-reviewers">
            {{
              detail.data.value.reviewers.length > 0
                ? t('caseDetail.decision.reviewers', {
                    users: detail.data.value.reviewers.map((r) => r.user).join(', '),
                  })
                : t('caseDetail.decision.noReviewers')
            }}
          </p>
          <p
            v-if="detail.data.value.diagramXml === null"
            class="text-xs"
            data-testid="decision-no-process"
          >
            {{ t('caseDetail.decision.noProcess') }}
          </p>
          <template v-else>
            <p
              v-if="!detail.data.value.engineReachable"
              role="status"
              class="text-xs"
              data-testid="decision-engine-down"
            >
              {{ t('caseDetail.decision.engineDown') }}
            </p>
            <p class="text-base-content/70 flex gap-3 text-xs">
              <span class="inline-flex items-center gap-1"
                ><span class="bg-success inline-block size-2 rounded-full" aria-hidden="true"></span
                >{{ t('processInstances.legendCompleted') }}</span
              >
              <span class="inline-flex items-center gap-1"
                ><span class="bg-info inline-block size-2 rounded-full" aria-hidden="true"></span
                >{{ t('processInstances.legendActive') }}</span
              >
            </p>
            <BpmnPreview :xml="detail.data.value.diagramXml" :markers="markers" />
          </template>
        </div>
      </li>
    </ul>
  </section>
</template>
