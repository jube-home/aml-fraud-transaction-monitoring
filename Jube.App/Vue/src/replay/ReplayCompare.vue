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
import { useQuery } from '@tanstack/vue-query'
import { GitCompareArrows, Info, ListChecks, TriangleAlert } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { outcomeKey, percent, replayApi, replayCompareKey, type Replay } from './replayApi'

const props = defineProps<{ first: string; second: string }>()

const emit = defineEmits<{ open: [guid: string, id: number] }>()

const { t } = useI18n()
const format = useFormat()

const loaded = useQuery({
  queryKey: computed(() => replayCompareKey(props.first, props.second)),
  queryFn: () => replayApi.compare(props.first, props.second),
  retry: false,
})

const comparison = computed(() => loaded.data.value ?? null)

const sides = computed(() => {
  const now = comparison.value

  return now
    ? [
        { name: t('replay.first'), replay: now.first, agreed: now.firstAgreed },
        { name: t('replay.second'), replay: now.second, agreed: now.secondAgreed },
      ]
    : []
})

const verdict = computed(() => {
  const now = comparison.value

  if (!now || now.commonCases === 0) return 'none'
  if (now.firstAgreed === now.secondAgreed) return 'same'

  return now.firstAgreed > now.secondAgreed ? 'first' : 'second'
})

function prompt(replay: Replay | null): string {
  return replay ? (replay.builtInPrompt ? t('replay.builtIn') : t('replay.custom')) : '–'
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="replay-compare-view">
    <p
      v-if="loaded.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="replay-compare-failed"
    >
      <TriangleAlert class="size-5" aria-hidden="true" />
      <span>{{ t('replay.compareFailed') }}</span>
    </p>

    <div
      v-else-if="loaded.isPending.value"
      key="loading"
      class="skeleton h-48 w-full"
      role="status"
      :aria-label="t('crud.loading')"
    ></div>

    <template v-else-if="comparison">
      <PanelCard
        key="summary"
        :title="t('replay.comparing')"
        :level="2"
        :hint="t('replay.compareHint')"
      >
        <template #icon>
          <GitCompareArrows class="size-4" />
        </template>

        <div
          role="note"
          class="alert alert-soft alert-info text-sm"
          data-testid="replay-comparison"
        >
          <Info class="size-5" aria-hidden="true" />
          <div class="flex flex-col gap-1">
            <span>{{
              t('replay.comparison', {
                common: comparison.commonCases,
                same: comparison.sameRecommendation,
                first: comparison.firstAgreed,
                second: comparison.secondAgreed,
              })
            }}</span>
            <span class="font-semibold" data-testid="replay-comparison-verdict">{{
              t(`replay.better.${verdict}`)
            }}</span>
          </div>
        </div>

        <div class="min-w-0 overflow-auto">
          <table class="table table-sm" data-testid="replay-compare-sides">
            <thead class="text-base-content">
              <tr>
                <th></th>
                <th>{{ t('replay.requested') }}</th>
                <th>{{ t('replay.prompt') }}</th>
                <th>{{ t('replay.model') }}</th>
                <th>{{ t('replay.scored') }}</th>
                <th>{{ t('replay.missed') }}</th>
                <th>{{ t('replay.over') }}</th>
                <th>{{ t('replay.rate') }}</th>
                <th>{{ t('replay.agreedCommon') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="side in sides" :key="side.name">
                <th class="font-semibold">{{ side.name }}</th>
                <td class="whitespace-nowrap">
                  {{ side.replay ? format.dateTime(side.replay.createdDate) : '–' }}
                </td>
                <td>
                  {{ prompt(side.replay) }}
                  <span class="font-mono text-xs text-base-content/70">{{
                    side.replay?.agentDefinitionHash.slice(0, 10)
                  }}</span>
                </td>
                <td class="text-xs">{{ side.replay?.modelName ?? '–' }}</td>
                <td class="font-mono tabular-nums">{{ side.replay?.scored ?? 0 }}</td>
                <td class="font-mono tabular-nums">{{ side.replay?.missedRisk ?? 0 }}</td>
                <td class="font-mono tabular-nums">{{ side.replay?.overEscalation ?? 0 }}</td>
                <td class="font-mono tabular-nums">
                  {{ percent(side.replay?.agreementRate ?? null) }}
                </td>
                <td class="font-mono tabular-nums">{{ side.agreed }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <PanelCard
        key="differences"
        :title="t('replay.differences')"
        :level="2"
        :hint="t('replay.differencesHint')"
        :flush="comparison.differences.length > 0"
      >
        <template #icon>
          <ListChecks class="size-4" />
        </template>
        <template #actions>
          <span class="badge badge-sm font-mono tabular-nums">{{
            comparison.differences.length
          }}</span>
        </template>

        <p
          v-if="comparison.differences.length === 0"
          key="none"
          class="text-sm text-base-content/70"
          data-testid="replay-differences-empty"
        >
          {{ t('replay.differencesNone') }}
        </p>
        <div v-else key="table" class="min-w-0 overflow-auto">
          <table class="table table-sm table-zebra" data-testid="replay-differences">
            <thead class="text-base-content">
              <tr>
                <th>{{ t('replay.result.case') }}</th>
                <th>{{ t('replay.result.human') }}</th>
                <th>{{ t('replay.first') }}</th>
                <th>{{ t('replay.second') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in comparison.differences" :key="row.caseId">
                <td dir="auto">{{ row.caseKeyValue ?? row.caseId }}</td>
                <td>{{ t(`replay.outcomes.${outcomeKey(row.humanOutcomeId)}`) }}</td>
                <td>
                  <button
                    type="button"
                    class="link"
                    :data-testid="`replay-difference-first-${row.caseId}`"
                    @click="emit('open', first, row.firstResultId)"
                  >
                    {{ t(`replay.outcomes.${outcomeKey(row.firstOutcomeId)}`) }}
                  </button>
                </td>
                <td>
                  <button
                    type="button"
                    class="link"
                    :data-testid="`replay-difference-second-${row.caseId}`"
                    @click="emit('open', second, row.secondResultId)"
                  >
                    {{ t(`replay.outcomes.${outcomeKey(row.secondOutcomeId)}`) }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>
    </template>
  </div>
</template>
