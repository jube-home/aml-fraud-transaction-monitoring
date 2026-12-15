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
import ModelFacts from './ModelFacts.vue'
import type { Adaptation } from './types'
import { useCollapsedCards } from '../../preferences/useCollapsedCards'

const props = defineProps<{ workflow: string; id: number; models: Adaptation[] }>()

const cards = useCollapsedCards()

const { t } = useI18n()

const now = new Date()

function anchor(index: number): string {
  return `journal-facts-${props.id}-model-${index}`
}

function jump(index: number): void {
  const model = props.models[index]

  if (model) void cards.remember(`journalFacts:${model.name}`, true)

  document.getElementById(anchor(index))?.scrollIntoView?.({ block: 'nearest' })
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="journal-facts-drawer">
    <p v-if="models.length === 0" key="none" class="text-sm text-base-content/70" role="status">
      {{ t('journal.facts.none') }}
    </p>

    <template v-else>
      <nav
        v-if="models.length > 1"
        key="jump"
        class="flex flex-wrap gap-1"
        :aria-label="t('journal.facts.jump')"
        data-testid="journal-facts-jump"
      >
        <button
          v-for="(model, index) in models"
          :key="`${model.sourceId}-${model.name}`"
          type="button"
          class="btn btn-sm btn-ghost"
          :data-testid="`journal-facts-jump-${model.name}`"
          @click="jump(index)"
        >
          {{ model.name }}
        </button>
      </nav>

      <details
        v-for="(model, index) in models"
        :id="anchor(index)"
        :key="`${model.sourceId}-${model.name}`"
        class="collapse collapse-arrow border border-base-300 bg-base-100"
        :data-testid="`journal-facts-model-${model.name}`"
        :open="cards.isOpen(`journalFacts:${model.name}`)"
        @toggle="cards.toggled(`journalFacts:${model.name}`, $event)"
      >
        <summary class="collapse-title text-sm font-semibold">{{ model.name }}</summary>
        <div class="collapse-content">
          <ModelFacts :adaptation="model" :workflow="workflow" :id="id" :now="now" />
        </div>
      </details>
    </template>
  </div>
</template>
