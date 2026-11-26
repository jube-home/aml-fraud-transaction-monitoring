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
import { useQuery } from '@tanstack/vue-query'
import { Workflow } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import HubTile from '../components/HubTile.vue'
import { bindingPermission } from './bindingApi'
import type { RecordProcessHost } from './recordProcessHost'

const props = defineProps<{
  host: RecordProcessHost
  guid: string
  open: boolean
}>()

const emit = defineEmits<{ toggle: [] }>()

const { t } = useI18n()
const me = useQuery(meQueryOptions)

const mayOffer = computed(() => hasPermission(me.data.value, bindingPermission))
const present = computed(() => props.guid !== '')
</script>

<template>
  <div class="contents">
    <HubTile
      v-if="mayOffer && present"
      id="recordProcessOffers"
      key="offers"
      :label="host.combined ? t('processHub.tile') : t('processOffer.tile')"
      :icon="Workflow"
      :meta="host.combined ? t('processHub.tileMeta') : t('processOffer.hint')"
      tone="warning"
      :order="950"
      @open="emit('toggle')"
    />
  </div>
</template>
