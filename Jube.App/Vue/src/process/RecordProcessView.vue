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
import { useI18n } from 'vue-i18n'
import { X } from 'lucide-vue-next'
import ProcessEngineOff from './ProcessEngineOff.vue'
import ProcessOfferPanel from './ProcessOfferPanel.vue'
import WorkflowProcesses from './WorkflowProcesses.vue'
import { useProcessEngine } from './useProcessEngine'
import type { RecordProcessHost } from './recordProcessHost'

defineProps<{ host: RecordProcessHost; guid: string; recordId?: number }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const engine = useProcessEngine()
</script>

<template>
  <section
    class="flex min-w-0 flex-col gap-3 rounded-box border border-base-300 bg-base-200/40 p-3"
    :aria-label="host.combined ? t('processHub.tile') : t('processOffer.tile')"
    data-testid="record-process-view"
  >
    <div class="flex items-center gap-2">
      <h3 class="text-sm font-semibold text-primary">
        {{ host.combined ? t('processHub.tile') : t('processOffer.tile') }}
      </h3>
      <button
        type="button"
        class="btn btn-ghost btn-sm ms-auto"
        data-testid="record-process-close"
        @click="emit('close')"
      >
        <X class="size-4" aria-hidden="true" />
        {{ t('crud.close') }}
      </button>
    </div>

    <ProcessEngineOff v-if="engine.off.value" />
    <WorkflowProcesses
      v-else-if="host.combined && recordId !== undefined"
      :workflow-id="recordId"
      :guid="guid"
    />
    <ProcessOfferPanel v-else :kind="host.kind" :guid="guid" />
  </section>
</template>
