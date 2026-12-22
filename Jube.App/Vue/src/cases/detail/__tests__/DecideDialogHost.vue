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
import { NotebookPen } from 'lucide-vue-next'
import DecideDialog from '../DecideDialog.vue'

withDefaults(
  defineProps<{
    size?: 'sm' | 'md' | 'lg'
    wide?: boolean
    subtitle?: string
    problem?: string
    footed?: boolean
    disabled?: boolean
    dirty?: boolean
    loading?: boolean
    autofocus?: string
    returnTo?: string
    shown?: boolean
  }>(),
  {
    size: undefined,
    wide: false,
    subtitle: undefined,
    problem: undefined,
    footed: false,
    disabled: false,
    dirty: undefined,
    loading: false,
    autofocus: undefined,
    returnTo: undefined,
    shown: true,
  },
)

const emit = defineEmits<{ close: []; save: [] }>()

const title = 'Title'
const action = 'Save'
const launch = 'Launch'
const cancel = 'Cancel'
</script>

<template>
  <button type="button" data-testid="launcher">{{ launch }}</button>
  <DecideDialog
    v-if="footed"
    key="footed"
    :open="shown"
    :title="title"
    :icon="NotebookPen"
    testid="shell"
    :size="size"
    :dirty="dirty"
    :loading="loading"
    :autofocus="autofocus"
    :return-to="returnTo"
    @close="emit('close')"
  >
    <textarea data-testid="other"></textarea>
    <input data-testid="field" />
    <template #footer>
      <button type="button" class="btn btn-sm" data-testid="cancel" @click="emit('close')">
        {{ cancel }}
      </button>
      <button type="button" class="btn btn-primary" :disabled="disabled" @click="emit('save')">
        {{ action }}
      </button>
    </template>
  </DecideDialog>
  <DecideDialog
    v-else
    key="plain"
    :open="shown"
    :title="title"
    :icon="NotebookPen"
    testid="shell"
    :size="size"
    :wide="wide"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="dirty"
    :loading="loading"
    :autofocus="autofocus"
    :return-to="returnTo"
    @close="emit('close')"
  >
    <input data-testid="field" />
  </DecideDialog>
</template>
