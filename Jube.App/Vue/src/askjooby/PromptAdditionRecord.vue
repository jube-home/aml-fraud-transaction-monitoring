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
import PromptAdditionEditor from './PromptAdditionEditor.vue'
import { promptAdditionsApi, promptAdditionsKey } from './promptAdditionsApi'

const props = defineProps<{ guid?: string }>()

const emit = defineEmits<{ dirty: [value: boolean]; done: []; close: [] }>()

const { t } = useI18n()

const loaded = useQuery({
  queryKey: promptAdditionsKey(),
  queryFn: () => promptAdditionsApi.list(),
  retry: false,
})

const addition = computed(() =>
  props.guid === undefined
    ? undefined
    : loaded.data.value?.additions.find((candidate) => candidate.guid === props.guid),
)

const found = computed(() => props.guid === undefined || addition.value !== undefined)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="prompt-addition-record">
    <PromptAdditionEditor
      v-if="loaded.data.value && found"
      :key="`${guid ?? 'new'}-${addition?.version ?? 0}`"
      :addition="addition"
      :list="loaded.data.value"
      @dirty="(value) => emit('dirty', value)"
      @done="emit('done')"
      @close="emit('close')"
    />
    <ApiAlert v-else-if="loaded.isError.value" key="failed" data-testid="prompt-addition-failed">
      {{ t('promptAdditions.failed') }}
    </ApiAlert>
    <div v-else-if="loaded.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-48 w-full"></div>
    </div>
    <ApiAlert v-else key="missing" kind="warning" data-testid="prompt-addition-missing">
      {{ t('promptAdditions.empty') }}
    </ApiAlert>
  </div>
</template>
