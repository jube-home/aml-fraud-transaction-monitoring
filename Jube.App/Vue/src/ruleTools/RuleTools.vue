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
import BacktestPanel from './BacktestPanel.vue'
import RuleDependencies from './RuleDependencies.vue'
import RuleIntegrity from '../integrity/RuleIntegrity.vue'
import { useCollapsedCards } from '../preferences/useCollapsedCards'

const cards = useCollapsedCards()

const props = withDefaults(
  defineProps<{
    modelId: number
    ruleId: number | null
    ruleText: string
    ruleType?: string
    canBacktest?: boolean
    canCheckIntegrity?: boolean
    canDependencies?: boolean
  }>(),
  {
    ruleType: 'ActivationRule',
    canBacktest: false,
    canCheckIntegrity: false,
    canDependencies: true,
  },
)

const { t } = useI18n()

const opened = ref<string[]>([])

const anything = computed(
  () => props.canBacktest || props.canCheckIntegrity || props.canDependencies,
)

const shown = (name: string): boolean =>
  cards.isOpen(`ruleTools:${name}`) || opened.value.includes(name)

function toggled(name: string, event: Event): void {
  cards.toggled(`ruleTools:${name}`, event)

  if ((event.target as HTMLDetailsElement).open && !opened.value.includes(name)) {
    opened.value = [...opened.value, name]
  }
}
</script>

<template>
  <section
    class="flex min-w-0 flex-col gap-2"
    :aria-label="t('ruleTools.title')"
    data-testid="rule-tools"
  >
    <p v-if="!anything" key="denied" class="text-sm" role="status" data-testid="rule-tools-denied">
      {{ t('ruleTools.denied') }}
    </p>

    <details
      v-if="canBacktest"
      key="backtest"
      class="collapse collapse-arrow border border-base-300 bg-base-100"
      data-testid="rule-tools-backtest"
      :open="cards.isOpen('ruleTools:backtest')"
      @toggle="toggled('backtest', $event)"
    >
      <summary class="collapse-title heading-title text-sm">{{ t('ruleTools.backtest') }}</summary>
      <div class="collapse-content">
        <BacktestPanel
          v-if="shown('backtest')"
          :model-id="modelId"
          :rule-type="ruleType"
          :rule-id="ruleId"
          :rule-text="ruleText"
        />
      </div>
    </details>

    <details
      v-if="canDependencies"
      key="dependencies"
      class="collapse collapse-arrow border border-base-300 bg-base-100"
      data-testid="rule-tools-dependencies"
      :open="cards.isOpen('ruleTools:dependencies')"
      @toggle="toggled('dependencies', $event)"
    >
      <summary class="collapse-title heading-title text-sm">
        {{ t('ruleTools.dependencies') }}
      </summary>
      <div class="collapse-content">
        <RuleDependencies
          v-if="shown('dependencies')"
          :model-id="modelId"
          :rule-type="ruleType"
          :rule-id="ruleId"
        />
      </div>
    </details>

    <details
      v-if="canCheckIntegrity"
      key="integrity"
      class="collapse collapse-arrow border border-base-300 bg-base-100"
      data-testid="rule-tools-integrity"
      :open="cards.isOpen('ruleTools:integrity')"
      @toggle="toggled('integrity', $event)"
    >
      <summary class="collapse-title heading-title text-sm">
        {{ t('ruleTools.integrityTitle') }}
      </summary>
      <div class="collapse-content">
        <RuleIntegrity
          v-if="shown('integrity')"
          :model-id="modelId"
          :rule-type="ruleType"
          :rule-id="ruleId"
        />
      </div>
    </details>
  </section>
</template>
