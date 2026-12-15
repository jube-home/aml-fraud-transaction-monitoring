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
import ApiAlert from '../components/ApiAlert.vue'
import FirstResponderThresholdEditor from './FirstResponderThresholdEditor.vue'
import { firstResponderThresholdsApi, thresholdsKey } from './firstResponderThresholdsApi'

const props = defineProps<{ thresholdKey: string }>()

const emit = defineEmits<{ dirty: [value: boolean]; done: []; close: [] }>()

const { t } = useI18n()

const loaded = useQuery({
  queryKey: thresholdsKey(),
  queryFn: () => firstResponderThresholdsApi.list(),
  retry: false,
})

const threshold = computed(() =>
  loaded.data.value?.thresholds.find((candidate) => candidate.key === props.thresholdKey),
)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="threshold-record">
    <FirstResponderThresholdEditor
      v-if="threshold"
      :key="`${threshold.key}-${threshold.version}`"
      :threshold="threshold"
      @dirty="(value) => emit('dirty', value)"
      @done="emit('done')"
      @close="emit('close')"
    />
    <ApiAlert v-else-if="loaded.isError.value" key="failed" data-testid="threshold-failed">
      {{ t('firstResponder.thresholds.failed') }}
    </ApiAlert>
    <div v-else-if="loaded.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-48 w-full"></div>
    </div>
    <ApiAlert v-else key="missing" kind="warning" data-testid="threshold-missing">
      {{ t('firstResponder.thresholds.noMatch') }}
    </ApiAlert>
  </div>
</template>
