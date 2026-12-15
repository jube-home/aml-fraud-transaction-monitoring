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
import PanelCard from './PanelCard.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'

export type DecisionCardAction = 'approve' | 'reject' | 'values'

const props = defineProps<{
  prefix: string
  suffix: string
  busy?: boolean
  noNote?: boolean
  values?: boolean
  approveDisabledReason?: string
}>()

const emit = defineEmits<{ decide: [action: DecisionCardAction, note: string] }>()

const { t } = useI18n()
const note = ref('')

useDirtyGuard(
  computed(() => !props.noNote && note.value.trim() !== ''),
  () => t('crud.leave'),
)
</script>

<template>
  <PanelCard compact :title="t('models.waiting.decide')">
    <div class="flex min-w-0 flex-col gap-2">
      <input
        v-if="!noNote"
        key="note"
        v-model="note"
        type="text"
        class="input input-sm w-full"
        :placeholder="t('approval.notePlaceholder')"
        :aria-label="t('approval.col.checkerNote')"
        :data-testid="`${prefix}-note-${suffix}`"
      />
      <p
        v-if="!noNote && approveDisabledReason"
        key="blocked"
        role="alert"
        class="text-sm text-warning"
        :data-testid="`${prefix}-approve-blocked-${suffix}`"
      >
        {{ approveDisabledReason }}
      </p>
      <div class="flex flex-wrap items-center gap-2">
        <button
          v-if="values"
          key="values"
          type="button"
          class="btn btn-sm"
          :disabled="busy"
          :data-testid="`${prefix}-values-${suffix}`"
          @click="emit('decide', 'values', note)"
        >
          {{ t('integrity.pending.approveValues') }}
        </button>
        <template v-if="!noNote">
          <button
            type="button"
            class="btn btn-sm btn-error ms-auto"
            :disabled="busy"
            :data-testid="`${prefix}-reject-${suffix}`"
            @click="emit('decide', 'reject', note)"
          >
            {{ t('integrity.pending.reject') }}
          </button>
          <button
            type="button"
            class="btn btn-sm btn-primary"
            :disabled="busy || approveDisabledReason !== undefined"
            :title="approveDisabledReason || undefined"
            :data-testid="`${prefix}-approve-${suffix}`"
            @click="emit('decide', 'approve', note)"
          >
            {{ t('integrity.pending.approve') }}
          </button>
        </template>
      </div>
    </div>
  </PanelCard>
</template>
