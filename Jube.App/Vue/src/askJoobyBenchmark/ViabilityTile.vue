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
import { useFormat } from '../composables/useFormat'
import { formatViability, viabilityComponentKey, type Viability } from './modelBenchmarkApi'

defineProps<{ viability: Viability }>()

const { t } = useI18n()
const format = useFormat()
</script>

<template>
  <div class="flex flex-col gap-2" data-testid="benchmark-viability">
    <p
      v-if="viability.noBaseline"
      class="text-sm text-secondary"
      data-testid="benchmark-viability-no-baseline"
    >
      {{ t('askJoobyBenchmark.viability.noBaseline') }}
    </p>
    <template v-else>
      <p class="font-mono text-2xl tabular-nums" data-testid="benchmark-viability-score">
        {{ formatViability(viability, (value) => format.number(value)) }}
      </p>
      <p
        v-if="viability.gateFailures.length > 0"
        class="text-sm text-error"
        data-testid="benchmark-viability-gate"
      >
        {{ t('askJoobyBenchmark.viability.gate') }}
        <span dir="auto">{{ viability.gateFailures.join(', ') }}</span>
      </p>
      <p
        v-if="viability.tooFewAsks"
        class="text-sm text-warning"
        data-testid="benchmark-viability-too-few"
      >
        {{ t('askJoobyBenchmark.viability.tooFewAsks') }}
      </p>
      <p
        v-if="viability.baselineWeak"
        class="text-sm text-warning"
        data-testid="benchmark-viability-baseline-weak"
      >
        {{ t('askJoobyBenchmark.viability.baselineWeak') }}
      </p>
      <p
        v-if="viability.partial"
        class="text-sm text-warning"
        data-testid="benchmark-viability-partial"
      >
        {{ t('askJoobyBenchmark.viability.partial') }}
      </p>
      <dl
        v-if="viability.components.length > 0"
        class="grid grid-cols-[max-content_max-content_1fr] gap-x-6 gap-y-1 text-sm"
        data-testid="benchmark-viability-components"
      >
        <template v-for="component in viability.components" :key="component.name">
          <dt>{{ t(viabilityComponentKey(component.name)) }}</dt>
          <dd class="text-end font-mono tabular-nums">{{ format.number(component.value) }}</dd>
          <dd class="text-secondary">
            {{ t('askJoobyBenchmark.viability.weight', { weight: component.weight }) }}
          </dd>
        </template>
      </dl>
    </template>
  </div>
</template>
