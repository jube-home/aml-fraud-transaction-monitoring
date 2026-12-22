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
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { Bookmark } from 'lucide-vue-next'
import DecideDialog from '../cases/detail/DecideDialog.vue'

const props = withDefaults(
  defineProps<{
    open: boolean
    seed: string
    busy?: boolean
    problem?: string
    returnTo?: string
  }>(),
  { busy: false, problem: '', returnTo: undefined },
)

const emit = defineEmits<{ save: [name: string]; close: [] }>()

const { t } = useI18n()
const name = ref('')

watch(
  () => props.open,
  (open) => {
    if (open) name.value = ''
  },
)

function save(): void {
  const trimmed = name.value.trim()

  if (trimmed !== '' && !props.busy) emit('save', trimmed)
}
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('graph.decide.save.title')"
    :subtitle="seed"
    :icon="Bookmark"
    testid="graph-exploration-save-dialog"
    :dirty="name.trim() !== ''"
    :problem="problem"
    :return-to="returnTo"
    @close="emit('close')"
  >
    <p class="text-sm">{{ t('graph.decide.save.body') }}</p>
    <form class="flex flex-col gap-3" @submit.prevent="save">
      <label class="flex flex-col gap-1 text-xs">
        <span class="text-base-content/70">{{ t('graph.decide.save.name') }}</span>
        <input
          v-model="name"
          type="text"
          maxlength="80"
          class="input input-sm w-full"
          data-testid="graph-exploration-name"
        />
      </label>
    </form>

    <template #footer="{ dismiss }">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="graph-exploration-save-cancel"
        @click="dismiss()"
      >
        {{ t('graph.decide.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="name.trim() === '' || busy"
        data-testid="graph-exploration-save-confirm"
        @click="save"
      >
        <span v-if="busy" key="busy" class="loading loading-spinner loading-xs"></span>
        {{ t('graph.decide.save.confirm') }}
      </button>
    </template>
  </DecideDialog>
</template>
