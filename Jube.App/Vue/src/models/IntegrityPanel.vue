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
import { useQueryClient } from '@tanstack/vue-query'
import { GitFork, HeartPulse, Workflow } from 'lucide-vue-next'
import { useRoute, useRouter } from 'vue-router'
import { decodeExpanded, encodeExpanded } from '../integrity/expansion'
import PanelCard from '../components/PanelCard.vue'
import DependencyDiagram from '../integrity/DependencyDiagram.vue'
import DependencyEntities from '../integrity/DependencyEntities.vue'
import EngineState from '../integrity/EngineState.vue'
import IntegrityFindings from '../integrity/IntegrityFindings.vue'
import IntegrityStatus from '../integrity/IntegrityStatus.vue'
import ModelSynchronisation from '../integrity/ModelSynchronisation.vue'
import ModelProcessPanels from '../process/ModelProcessPanels.vue'
import { useJoobyPageContext } from '../composables/useJoobyPageContext'

const props = withDefaults(
  defineProps<{ modelId: number; modelGuid?: string; canSynchronise?: boolean }>(),
  {
    modelGuid: '',
    canSynchronise: false,
  },
)

const { t } = useI18n()
const queryClient = useQueryClient()

const selectedNode = ref<string | null>(null)
const route = useRoute()
const router = useRouter()

const expanded = computed(() =>
  decodeExpanded(typeof route.query.expanded === 'string' ? route.query.expanded : null),
)

function setExpanded(kinds: string[] | null): void {
  const query = { ...route.query }

  if (kinds === null) delete query.expanded
  else query.expanded = encodeExpanded(kinds)

  void router.replace({ query })
}

function check(): void {
  void queryClient.invalidateQueries({ queryKey: ['integrity'] })
}

useJoobyPageContext(() => ({
  pageName: 'Integrity',
  state: 'readonly',
  record: { id: props.modelId },
}))
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="integrity-panel">
    <PanelCard
      :level="2"
      class="min-w-0"
      :title="t('integrity.section.status')"
      data-testid="integrity-section-status"
    >
      <template #icon>
        <HeartPulse class="size-4" aria-hidden="true" />
      </template>
      <IntegrityStatus :model-id="modelId" @check="check" />
    </PanelCard>

    <IntegrityFindings :key="`f${modelId}`" :model-id="modelId" />

    <div class="flex min-w-0 flex-col gap-3" data-testid="integrity-section-engine">
      <ModelSynchronisation :key="`s${modelId}`" :model-id="modelId" :allowed="canSynchronise" />
      <EngineState :key="`e${modelId}`" :model-id="modelId" />
    </div>

    <div class="flex min-w-0 flex-col gap-3" data-testid="integrity-section-dependencies">
      <PanelCard :level="2" class="min-w-0" :title="t('integrity.section.dependencies')">
        <template #icon>
          <GitFork class="size-4" aria-hidden="true" />
        </template>
        <DependencyDiagram
          :key="`d${modelId}`"
          :model-id="modelId"
          :selected="selectedNode"
          :expanded="expanded"
          @select="selectedNode = $event"
          @update:expanded="setExpanded"
        />
        <p v-if="selectedNode" key="selected" class="text-sm" data-testid="dependency-selected">
          {{ t('integrity.deps.selected', { id: selectedNode }) }}
        </p>
      </PanelCard>
      <DependencyEntities
        :key="`n${modelId}`"
        :model-id="modelId"
        @select="selectedNode = $event"
      />
    </div>

    <PanelCard
      v-if="modelGuid !== ''"
      :level="2"
      class="min-w-0"
      :title="t('processMap.tile')"
      data-testid="integrity-section-usedBy"
    >
      <template #icon>
        <Workflow class="size-4" aria-hidden="true" />
      </template>
      <ModelProcessPanels :key="`u${modelGuid}`" :guid="modelGuid" />
    </PanelCard>
  </div>
</template>
