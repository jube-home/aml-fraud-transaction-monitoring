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
import AskJoobySettingEditor from './AskJoobySettingEditor.vue'
import { askJoobySettingsApi, settingsKey } from './askJoobySettingsApi'

const props = defineProps<{ settingKey: string }>()

const emit = defineEmits<{ dirty: [value: boolean]; done: []; close: [] }>()

const { t } = useI18n()

const loaded = useQuery({
  queryKey: settingsKey(),
  queryFn: () => askJoobySettingsApi.list(),
  retry: false,
})

const setting = computed(() =>
  loaded.data.value?.settings.find((candidate) => candidate.key === props.settingKey),
)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="setting-record">
    <AskJoobySettingEditor
      v-if="loaded.data.value && setting"
      :key="`${setting.key}-${setting.latestVersion}`"
      :setting="setting"
      :can-write="loaded.data.value.canWrite"
      :cache-seconds="loaded.data.value.cacheSeconds"
      @dirty="(value) => emit('dirty', value)"
      @done="emit('done')"
      @close="emit('close')"
    />
    <ApiAlert v-else-if="loaded.isError.value" key="failed" data-testid="setting-failed">
      {{ t('askJoobySettings.failed') }}
    </ApiAlert>
    <div v-else-if="loaded.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-48 w-full"></div>
    </div>
    <ApiAlert v-else key="missing" kind="warning" data-testid="setting-missing">
      {{ t('askJoobySettings.noMatch') }}
    </ApiAlert>
  </div>
</template>
