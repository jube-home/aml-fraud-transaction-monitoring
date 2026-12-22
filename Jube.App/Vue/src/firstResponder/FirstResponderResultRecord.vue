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
import {
  ArrowLeft,
  Gauge,
  GitCompareArrows,
  Info,
  List,
  SlidersHorizontal,
  Sigma,
} from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { toneClass } from '../replay/replayApi'
import { useBeatBack } from '../story/beatBack'
import {
  change,
  comparisonLabelKey,
  departure,
  departureLabelKey,
  departureMeaningKey,
  departureTone,
  familyLabelKey,
  firstResponderApi,
  firstResponderResultsKey,
  severityLabelKey,
  severityTone,
  signed,
  thresholdSourceLabelKey,
  unitText,
  verdictKey,
} from './firstResponderApi'

const props = defineProps<{ guid: string; resultId: number }>()

const emit = defineEmits<{ back: []; threshold: [key: string] }>()

const { t } = useI18n()
const format = useFormat()
const hosted = useBeatBack(() => ({
  label: t('firstResponder.one'),
  testid: 'first-responder-result-back',
  run: () => emit('back'),
}))

const loaded = useQuery({
  queryKey: computed(() => firstResponderResultsKey(props.guid)),
  queryFn: () => firstResponderApi.results(props.guid),
  retry: false,
})

const result = computed(
  () => loaded.data.value?.find((candidate) => candidate.id === props.resultId) ?? null,
)

const verdict = computed(() =>
  result.value
    ? t(verdictKey(result.value.comparisonId), {
        value: format.evidenceNumber(result.value.value),
        threshold: format.evidenceNumber(result.value.threshold),
      })
    : '',
)

const kind = computed(() => (result.value ? departure(result.value) : 'new'))

const contrast = computed(() => {
  const now = result.value

  if (!now) return []

  const difference = change(now)

  return [
    { label: t('firstResponder.record.value'), value: format.evidenceNumber(now.value) },
    {
      label: t('firstResponder.record.before'),
      value:
        difference === null
          ? t('firstResponder.result.noBefore')
          : format.evidenceNumber(now.value - difference),
    },
    {
      label: t('firstResponder.record.change'),
      value:
        difference === null ? '–' : signed(difference, (value) => format.evidenceNumber(value)),
    },
  ]
})

const facts = computed(() => {
  const now = result.value

  if (!now) return []

  return [
    { label: t('firstResponder.record.family'), value: t(familyLabelKey(now.familyId)) },
    {
      label: t('firstResponder.record.subject'),
      value: now.subject ? now.subject : t('firstResponder.result.platform'),
    },
    { label: t('firstResponder.record.value'), value: format.evidenceNumber(now.value) },
    {
      label: t('firstResponder.record.comparison'),
      value: t(comparisonLabelKey(now.comparisonId)),
    },
    { label: t('firstResponder.record.threshold'), value: format.evidenceNumber(now.threshold) },
    {
      label: t('firstResponder.result.source'),
      value: t(thresholdSourceLabelKey(now.thresholdSourceId)),
    },
    { label: t('firstResponder.record.unit'), value: unitText(now.unit, t) },
    { label: t('firstResponder.record.samples'), value: format.number(now.sampleCount) },
    { label: t('firstResponder.result.checkKey'), value: now.checkKey },
    { label: t('firstResponder.result.written'), value: format.dateTime(now.createdDate) },
  ]
})

const baseline = computed(() => {
  const now = result.value

  if (!now || (now.baselineMean === null && now.baselineStandardDeviation === null)) return []

  return [
    {
      label: t('firstResponder.result.baselineMean'),
      value: now.baselineMean === null ? '–' : format.evidenceNumber(now.baselineMean),
    },
    {
      label: t('firstResponder.result.baselineDeviation'),
      value:
        now.baselineStandardDeviation === null
          ? '–'
          : format.evidenceNumber(now.baselineStandardDeviation),
    },
  ]
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="first-responder-result">
    <div v-if="!hosted" key="back" class="flex">
      <button
        type="button"
        class="btn btn-sm btn-ghost"
        data-testid="first-responder-result-back"
        @click="emit('back')"
      >
        <ArrowLeft class="size-4 rtl:-scale-x-100" aria-hidden="true" />
        {{ t('firstResponder.result.back') }}
      </button>
    </div>

    <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="first-responder-result-failed">
      {{ t('firstResponder.recordFailed') }}
    </ApiAlert>

    <div v-else-if="loaded.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-48 w-full"></div>
    </div>

    <ApiAlert
      v-else-if="!result"
      key="missing"
      kind="warning"
      data-testid="first-responder-result-missing"
    >
      {{ t('firstResponder.result.missing') }}
    </ApiAlert>

    <template v-else>
      <PanelCard key="check" :title="result.title" :level="2">
        <template #icon>
          <Gauge class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm ms-auto"
            :class="toneClass('badge', severityTone(result.severityId))"
            data-testid="first-responder-result-severity"
            >{{ t(severityLabelKey(result.severityId)) }}</span
          >
          <button
            type="button"
            class="btn btn-sm btn-ghost"
            data-testid="first-responder-result-threshold"
            @click="emit('threshold', result.checkKey)"
          >
            <SlidersHorizontal class="size-4" aria-hidden="true" />
            {{ t('firstResponder.thresholds.editShortcut') }}
          </button>
        </template>

        <div>
          <div class="text-xs text-secondary">{{ t('firstResponder.result.measured') }}</div>
          <div
            class="text-lg font-semibold"
            dir="auto"
            data-testid="first-responder-result-verdict"
          >
            {{ verdict }}
            <span v-if="result.unit" class="text-sm font-normal text-base-content/70">{{
              unitText(result.unit, t)
            }}</span>
          </div>
        </div>
      </PanelCard>

      <PanelCard key="contrast" :title="t('firstResponder.result.contrast')" :level="2">
        <template #icon>
          <GitCompareArrows class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm ms-auto"
            :class="toneClass('badge', departureTone(kind))"
            data-testid="first-responder-result-departure"
            >{{ t(departureLabelKey(kind)) }}</span
          >
        </template>

        <div class="flex flex-col gap-2" data-testid="first-responder-result-contrast">
          <p class="text-sm" data-testid="first-responder-result-departure-meaning">
            {{ t(departureMeaningKey(kind)) }}
          </p>
          <dl class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm">
            <template v-for="fact in contrast" :key="fact.label">
              <dt class="text-secondary">{{ fact.label }}</dt>
              <dd class="font-mono tabular-nums">{{ fact.value }}</dd>
            </template>
          </dl>
        </div>
      </PanelCard>

      <PanelCard key="meaning" :title="t('firstResponder.result.meaning')" :level="2">
        <template #icon>
          <Info class="size-4" />
        </template>

        <p
          dir="auto"
          class="text-sm whitespace-pre-wrap"
          data-testid="first-responder-result-meaning"
        >
          {{ result.meaning }}
        </p>
      </PanelCard>

      <PanelCard key="facts" :title="t('crud.properties')" :level="2">
        <template #icon>
          <List class="size-4" />
        </template>

        <dl
          class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm"
          data-testid="first-responder-result-facts"
        >
          <template v-for="fact in facts" :key="fact.label">
            <dt class="text-secondary">{{ fact.label }}</dt>
            <dd dir="auto">{{ fact.value }}</dd>
          </template>
        </dl>
      </PanelCard>

      <PanelCard
        v-if="baseline.length > 0"
        key="baseline"
        :title="t('firstResponder.result.baseline')"
        :level="2"
        :hint="t('firstResponder.result.baselineHint')"
      >
        <template #icon>
          <Sigma class="size-4" />
        </template>

        <dl
          class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm"
          data-testid="first-responder-result-baseline"
        >
          <template v-for="fact in baseline" :key="fact.label">
            <dt class="text-secondary">{{ fact.label }}</dt>
            <dd class="font-mono tabular-nums">{{ fact.value }}</dd>
          </template>
        </dl>
      </PanelCard>
    </template>
  </div>
</template>
