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
import {computed} from 'vue'
import ProcessBindingPanel from './ProcessBindingPanel.vue'
import ProcessOfferPanel from './ProcessOfferPanel.vue'
import {decisionsOf, kindStatus, kindWorkflow} from './bindingApi'

const props = defineProps<{ kind: number; guid: string }>()

const decisions = computed(() => decisionsOf[props.kind] ?? [])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-6" data-testid="binding-panels">
    <ProcessBindingPanel
      v-for="decision in decisions"
      :key="`${kind}-${decision}`"
      :kind="kind"
      :guid="guid"
      :decision="decision"
    />
    <ProcessOfferPanel v-if="kind === kindStatus || kind === kindWorkflow" :kind="kind" :guid="guid"/>
  </div>
</template>
