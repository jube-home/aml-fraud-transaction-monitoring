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
import { Gauge, TriangleAlert } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import { caseRiskApi, caseRiskSummaryKey, learningGapKey } from './caseRiskApi'

const props = defineProps<{ workflow: string; warningOnly?: boolean }>()

const { t } = useI18n()

const summary = useQuery({
  queryKey: computed(() => caseRiskSummaryKey(props.workflow)),
  queryFn: () => caseRiskApi.summary(props.workflow),
  enabled: computed(() => props.workflow !== ''),
  staleTime: 0,
  retry: false,
})

const gap = computed(() => learningGapKey(summary.data.value?.learningGapId))
const settings = computed(() => summary.data.value?.settings ?? [])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3">
    <div v-if="gap" key="gap" role="alert" class="alert alert-warning" data-testid="case-risk-gap">
      <TriangleAlert class="size-4" aria-hidden="true" />
      <span>{{ t(gap) }}</span>
    </div>

    <PanelCard
      v-if="!warningOnly && settings.length > 0"
      key="settings"
      :title="t('caseRisk.title')"
      data-testid="case-risk-settings"
    >
      <template #icon>
        <Gauge class="size-4" />
      </template>
      <dl class="grid grid-cols-1 gap-x-6 gap-y-2 sm:grid-cols-2">
        <div
          v-for="setting in settings"
          :key="setting.settingId"
          class="flex min-w-0 flex-col"
          :data-testid="`case-risk-setting-${setting.settingId}`"
        >
          <dt class="text-xs text-secondary">
            {{ t(`caseRisk.setting.${setting.settingId}`) }}
          </dt>
          <dd class="flex flex-wrap items-center gap-2 text-sm">
            <span class="break-all">{{ setting.value }}</span>
            <span class="badge badge-sm" :class="setting.environmentDefault ? 'badge-ghost' : ''">
              {{
                setting.environmentDefault
                  ? t('caseRisk.environmentDefault')
                  : t('caseRisk.workflowValue')
              }}
            </span>
          </dd>
        </div>
      </dl>
    </PanelCard>
  </div>
</template>
