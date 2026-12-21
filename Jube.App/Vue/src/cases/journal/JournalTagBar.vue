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
import { Undo2 } from 'lucide-vue-next'
import FieldHelp from '../../components/FieldHelp.vue'
import CaseActionLauncher from '../detail/CaseActionLauncher.vue'

defineProps<{
  count: number
  total: number
  busy: boolean
  undoText: string | null
}>()

const emit = defineEmits<{
  selectAll: []
  clear: []
  undo: []
  dismiss: []
}>()

const { t } = useI18n()
</script>

<template>
  <div class="contents" data-testid="journal-tag-bar">
    <span v-if="count > 0" key="selected" class="text-sm" data-testid="journal-selected">
      {{ t('journal.tags.selected', { n: count }) }}
    </span>
    <CaseActionLauncher
      v-if="count > 0"
      key="tag"
      action="journalTags"
      density="button"
      place="journal"
    />
    <button
      v-if="count > 0"
      key="clear"
      type="button"
      class="btn btn-ghost btn-sm"
      data-testid="journal-select-clear"
      @click="emit('clear')"
    >
      {{ t('journal.tags.clear') }}
    </button>
    <button
      v-if="count < total"
      key="all"
      type="button"
      class="btn btn-ghost btn-sm"
      data-testid="journal-select-all"
      @click="emit('selectAll')"
    >
      {{ t('journal.tags.selectAll', { n: total }) }}
    </button>
    <CaseActionLauncher action="journalTagAll" density="button" place="journal" />
    <FieldHelp :label="t('journal.tags.tag')" :text="t('journal.help.tags')" />

    <div
      v-if="undoText !== null"
      key="undo"
      role="status"
      class="alert alert-soft alert-vertical sm:alert-horizontal basis-full"
      data-testid="journal-tag-undo"
    >
      <span>{{ undoText }}</span>
      <div class="flex gap-2">
        <button
          type="button"
          class="btn btn-sm"
          data-testid="journal-tag-undo-run"
          :disabled="busy"
          @click="emit('undo')"
        >
          <Undo2 class="size-4" aria-hidden="true" />
          {{ t('journal.tags.undo') }}
        </button>
        <button type="button" class="btn btn-sm btn-ghost" @click="emit('dismiss')">
          {{ t('journal.tags.dismiss') }}
        </button>
      </div>
    </div>
  </div>
</template>
