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

const reason = defineModel<string>({ required: true })

defineProps<{
  title: string
  note: string
  hint: string
  confirmLabel: string
  danger: boolean
  busy: boolean
  testid: string
}>()

const emit = defineEmits<{ back: []; confirm: [] }>()

const { t } = useI18n()
</script>

<template>
  <fieldset class="fieldset">
    <legend class="fieldset-legend">{{ title }}</legend>
    <p class="text-xs text-base-content/70">{{ note }}</p>
    <label class="flex flex-col gap-1">
      <span class="label">{{ t('caseDetail.hold.reason') }}</span>
      <textarea
        v-model="reason"
        class="textarea textarea-sm h-24 w-full"
        maxlength="1000"
        :data-testid="`${testid}-reason`"
      ></textarea>
    </label>
    <p class="label">{{ hint }}</p>
    <div class="flex items-center justify-end gap-2">
      <button type="button" class="btn btn-sm" :disabled="busy" @click="emit('back')">
        {{ t('caseDetail.hold.back') }}
      </button>
      <button
        type="button"
        class="btn btn-sm"
        :class="danger ? 'btn-error' : 'btn-primary'"
        :disabled="busy || reason.trim() === ''"
        data-submit-key
        :data-testid="`${testid}-confirm`"
        @click="emit('confirm')"
      >
        {{ confirmLabel }}
      </button>
    </div>
  </fieldset>
</template>
