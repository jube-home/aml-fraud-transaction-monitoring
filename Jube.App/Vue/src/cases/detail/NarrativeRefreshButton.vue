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
import { RefreshCw } from 'lucide-vue-next'
import { useNarrativeActions } from './useNarrativeActions'

const props = defineProps<{ caseId: number; closed?: boolean }>()

const { t } = useI18n()
const { canRefresh, refreshing, refresh } = useNarrativeActions(() => props.caseId)
</script>

<template>
  <button
    v-if="canRefresh && closed !== true"
    type="button"
    class="btn btn-ghost btn-xs"
    :disabled="refreshing || refresh.isPending.value"
    data-testid="case-narrative-refresh"
    @click="refresh.mutate()"
  >
    <RefreshCw class="size-3" :class="{ 'animate-spin': refreshing }" aria-hidden="true" />
    {{
      refreshing
        ? t('caseDetail.notes.narrative.refreshing')
        : t('caseDetail.notes.narrative.refresh')
    }}
  </button>
</template>
