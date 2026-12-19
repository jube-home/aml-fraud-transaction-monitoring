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
import { computed, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { Ellipsis } from 'lucide-vue-next'
import { joobyApi } from './api'

const props = defineProps<{ conversationId: number | null; landlord: boolean; visible: boolean }>()

const { t } = useI18n()
const popId = `conversation-menu-${useId()}`
const anchor = computed(() => `anchor-name: --${popId}`)
const position = computed(() => `position-anchor: --${popId}`)
const id = computed(() => (props.visible ? props.conversationId : null))
</script>

<template>
  <div v-if="id !== null">
    <button
      type="button"
      class="btn btn-ghost btn-sm btn-square"
      :popovertarget="popId"
      :style="anchor"
      :aria-label="t('askJooby.more')"
      data-testid="conversation-menu"
    >
      <Ellipsis aria-hidden="true" class="size-4" />
    </button>
    <ul
      :id="popId"
      popover
      class="dropdown dropdown-end menu z-50 w-64 rounded-box border border-base-300 bg-base-100 p-2 shadow-md"
      :style="position"
    >
      <li>
        <a :href="joobyApi.transcriptUrl(id)">{{ t('askJooby.downloadTranscript') }}</a>
      </li>
      <li v-if="props.landlord">
        <a :href="joobyApi.auditUrl(id)">{{ t('askJooby.downloadAudit') }}</a>
      </li>
    </ul>
  </div>
</template>
