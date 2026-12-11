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
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { X } from 'lucide-vue-next'
import { useDirtyGuard } from '../../composables/useDirtyGuard'
import { useDiscardAsk } from '../../composables/useDiscardAsk'
import { useToasts } from '../../stores/toasts'
import { parsePermissionIds, processApi, processKey, type ProcessVersion } from '../processApi'

const props = defineProps<{ version: ProcessVersion }>()

const emit = defineEmits<{ done: []; cancel: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const runAs = ref('')
const permissionsText = ref('')

const discard = useDiscardAsk()
const dirty = computed(() => runAs.value !== '' || permissionsText.value !== '')

useDirtyGuard(dirty, () => t('crud.leave'))

async function cancel(): Promise<void> {
  if (dirty.value && !(await discard())) return

  emit('cancel')
}

const parsed = computed(() => parsePermissionIds(permissionsText.value))
const ready = computed(
  () => parsed.value.valid && (props.version.kind === 2 || runAs.value.trim().length > 0),
)

const submit = useMutation({
  mutationFn: () =>
    processApi.submit(props.version.id, {
      runAsUser: props.version.kind === 1 ? runAs.value.trim() : null,
      requiredPermissions: parsed.value.ids,
    }),
  onSuccess: () => {
    toasts.success(t('process.done.submit'))
    void client.invalidateQueries({ queryKey: processKey })
    runAs.value = ''
    permissionsText.value = ''
    emit('done')
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <fieldset
    class="fieldset rounded-box border border-base-300 bg-base-200 p-4"
    data-testid="process-submit-form"
  >
    <legend class="fieldset-legend">
      {{ t('process.submitTitle', { version: version.versionNumber }) }}
    </legend>
    <label v-if="version.kind === 1" class="flex flex-col gap-1">
      <span class="label text-xs">{{ t('process.runAs') }}</span>
      <input
        v-model="runAs"
        type="text"
        class="input input-sm w-full max-w-md"
        data-testid="process-runas"
      />
    </label>
    <label class="flex flex-col gap-1">
      <span class="label text-xs">{{ t('process.requiredPermissions') }}</span>
      <input
        v-model="permissionsText"
        type="text"
        class="input input-sm w-full max-w-md"
        :class="parsed.valid ? '' : 'input-error'"
        :aria-invalid="!parsed.valid"
        data-testid="process-permissions"
      />
    </label>
    <p class="label">{{ t('process.authorityNote') }}</p>
    <div class="flex flex-wrap justify-end gap-2">
      <button
        type="button"
        class="btn btn-sm btn-ghost"
        data-testid="process-submit-cancel"
        @click="cancel"
      >
        <X class="size-4" aria-hidden="true" />
        {{ t('process.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!ready || submit.isPending.value"
        data-testid="process-submit-confirm"
        @click="submit.mutate()"
      >
        {{ t('process.do.submit') }}
      </button>
    </div>
  </fieldset>
</template>
