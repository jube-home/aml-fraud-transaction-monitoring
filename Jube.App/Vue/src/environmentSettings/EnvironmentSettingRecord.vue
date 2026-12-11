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
import ApiAlert from '../components/ApiAlert.vue'
import EnvironmentSettingEditor from './EnvironmentSettingEditor.vue'
import {
  environmentSettingApi,
  environmentSettingsKey,
  settingsRefreshInterval,
} from './environmentSettingsApi'

const props = defineProps<{ instance: string; settingKey: string }>()

const emit = defineEmits<{ dirty: [value: boolean]; done: []; close: [] }>()

const { t } = useI18n()

const settings = useQuery({
  queryKey: computed(() => environmentSettingsKey(props.instance)),
  queryFn: () => environmentSettingApi.list(props.instance),
  refetchInterval: settingsRefreshInterval,
  retry: false,
})

const setting = computed(() => settings.data.value?.find((row) => row.key === props.settingKey))
const conflicted = ref(false)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="environment-setting-record">
    <EnvironmentSettingEditor
      v-if="setting"
      :key="`${setting.instance}-${setting.key}-${setting.version}`"
      :setting="setting"
      :conflicted="conflicted"
      @conflict="(value) => (conflicted = value)"
      @dirty="(value) => emit('dirty', value)"
      @done="emit('done')"
      @close="emit('close')"
    />
    <ApiAlert
      v-else-if="settings.isError.value"
      key="failed"
      data-testid="environment-setting-failed"
    >
      {{ t('environmentSettings.failed') }}
    </ApiAlert>
    <div
      v-else-if="settings.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
    >
      <span class="sr-only">{{ t('environmentSettings.loading') }}</span>
      <div class="skeleton h-48 w-full"></div>
    </div>
    <ApiAlert v-else key="missing" kind="warning" data-testid="environment-setting-missing">
      {{ t('environmentSettings.record.missing') }}
    </ApiAlert>
  </div>
</template>
