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
import { BadgeCheck, CircleDashed, Lock, LockOpen } from 'lucide-vue-next'
import { useFormat } from '../../composables/useFormat'
import { isFixed } from './noteGroups'
import type { CaseNoteEntry } from './types'
import { useNarrativeActions } from './useNarrativeActions'

const props = defineProps<{ note: CaseNoteEntry; earlier?: boolean }>()

const { t } = useI18n()
const { dateTime } = useFormat()
const { mayAct, fix } = useNarrativeActions(() => props.note.caseId)

const fixed = computed(() => isFixed(props.note))
const pending = computed(() => fix.isPending.value)
const unfixing = computed(() => fixed.value && props.earlier !== true)

const label = computed(() => {
  if (props.earlier === true) return t('caseDetail.notes.narrative.fixThis')

  return fixed.value ? t('caseDetail.notes.narrative.unfix') : t('caseDetail.notes.narrative.fix')
})

const testid = computed(() => {
  if (props.earlier === true) return 'case-narrative-fix-earlier'

  return fixed.value ? 'case-narrative-unfix' : 'case-narrative-fix'
})
</script>

<template>
  <span class="flex flex-wrap items-center gap-2" data-testid="case-narrative-fix-control">
    <template v-if="earlier !== true">
      <span
        v-if="fixed"
        key="fixed"
        class="badge badge-success badge-soft badge-sm"
        data-testid="case-narrative-fixed"
      >
        <BadgeCheck class="size-3" aria-hidden="true" />
        {{
          t('caseDetail.notes.narrative.fixedBy', {
            user: note.fixedUser ?? '',
            date: dateTime(note.fixedDate ?? ''),
          })
        }}
      </span>
      <span
        v-else
        key="unapproved"
        class="badge badge-warning badge-sm"
        data-testid="case-narrative-unapproved"
      >
        <CircleDashed class="size-3" aria-hidden="true" />
        {{ t('caseDetail.notes.narrative.notApproved') }}
      </span>
    </template>
    <button
      v-if="mayAct"
      type="button"
      class="btn btn-xs"
      :class="earlier === true || fixed ? 'btn-ghost' : 'btn-primary'"
      :disabled="pending"
      :aria-busy="pending"
      :data-testid="testid"
      @click="fix.mutate({ id: note.id, fixed: !unfixing })"
    >
      <span
        v-if="pending"
        key="busy"
        class="loading loading-spinner loading-xs"
        aria-hidden="true"
      ></span>
      <LockOpen v-else-if="unfixing" key="unfix" class="size-3" aria-hidden="true" />
      <Lock v-else key="fix" class="size-3" aria-hidden="true" />
      {{ label }}
    </button>
  </span>
</template>
