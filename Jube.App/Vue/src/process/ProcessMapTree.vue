<!--
  Copyright (C) 2022-present Jube Holdings Limited.

  This file is part of Jube™ software.

  Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
  as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
  Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
  of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

  You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
  see <https://www.gnu.org/licenses/>.
-->
<script setup vapor lang="ts">
import {computed, ref} from 'vue'
import {useI18n} from 'vue-i18n'
import {treeOf, type ProcessMap} from './mapApi'

const props = defineProps<{ map: ProcessMap }>()

const {t} = useI18n()
const attachedOnly = ref(false)
const models = computed(() => treeOf(props.map, attachedOnly.value))
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="process-map-tree">
    <div class="filter" role="group" :aria-label="t('processMap.show')">
      <label class="sr-only" for="process-map-show-all">{{ t('processMap.showAll') }}</label>
      <input id="process-map-show-all" class="btn btn-sm filter-reset" type="radio" name="process-map-show"
             :aria-label="t('processMap.showAll')" data-testid="process-map-show-all" @change="attachedOnly = false"/>
      <label class="sr-only" for="process-map-show-attached">{{ t('processMap.showAttached') }}</label>
      <input id="process-map-show-attached" class="btn btn-sm" type="radio" name="process-map-show"
             :aria-label="t('processMap.showAttached')" data-testid="process-map-show-attached"
             @change="attachedOnly = true"/>
    </div>

    <section v-for="model in models" :key="model.id" class="flex min-w-0 flex-col gap-2"
             :data-testid="`tree-model-${model.id}`">
      <h3 class="text-sm font-semibold">{{ t('processMap.kinds.model') }}: {{ model.name }}</h3>

      <details v-for="workflow in model.workflows" :key="workflow.id" open
               class="collapse collapse-arrow rounded-box border border-base-300 bg-base-100"
               :data-testid="`tree-workflow-${workflow.id}`">
        <summary class="collapse-title font-semibold">
          {{ workflow.name }}
          <span class="badge badge-soft badge-sm ms-2">{{ t('processMap.attachedCount', {count: workflow.attached}) }}</span>
        </summary>
        <div class="collapse-content min-w-0">
          <div v-for="group in workflow.groups" :key="group.kind" class="mb-3 min-w-0">
            <h4 class="mb-1 text-xs font-semibold text-base-content/70">{{ t(`processMap.groups.${group.kind}`) }}</h4>
            <div class="max-w-full overflow-x-auto">
              <table class="table table-sm">
                <tbody>
                <tr v-for="item in group.items" :key="item.id" :class="item.links.length === 0 ? 'text-base-content/60' : ''"
                    :data-testid="`tree-item-${item.id}`">
                  <td class="w-1/3 min-w-40">{{ item.name }}</td>
                  <td>
                    <span v-if="item.links.length === 0" class="text-xs">{{ t('processMap.nothingAttached') }}</span>
                    <span v-for="link in item.links" :key="link.label + link.process"
                          class="me-2 inline-flex flex-wrap items-center gap-1">
                      <span class="text-xs">{{ link.label }}</span>
                      <span class="badge badge-sm" :class="link.enabled ? 'badge-primary' : 'badge-ghost'">
                        {{ link.process }}
                      </span>
                      <span class="badge badge-soft badge-xs">{{ link.enabled ? t('processMap.on') : t('processMap.off') }}</span>
                    </span>
                  </td>
                </tr>
                </tbody>
              </table>
            </div>
          </div>
          <p v-if="workflow.groups.length === 0" class="text-sm text-base-content/70">{{ t('processMap.emptyWorkflow') }}</p>
        </div>
      </details>

      <div v-if="model.links.length > 0" class="flex flex-wrap items-center gap-2 text-sm">
        <span v-for="link in model.links" :key="link.process" class="inline-flex flex-wrap items-center gap-1">
          <span>{{ link.label }}</span>
          <span class="badge badge-sm" :class="link.enabled ? 'badge-primary' : 'badge-ghost'">{{ link.process }}</span>
          <span class="badge badge-soft badge-xs">{{ link.enabled ? t('processMap.on') : t('processMap.off') }}</span>
        </span>
      </div>
    </section>
  </div>
</template>
