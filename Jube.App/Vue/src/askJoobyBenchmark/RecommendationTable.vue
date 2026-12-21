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
import {
  recommendationCell,
  recommendationTiers,
  roleLabelKey,
  roles,
  tierLabelKey,
  type Comparison,
} from './modelBenchmarkApi'

defineProps<{ comparison: Comparison }>()

const { t } = useI18n()

const tiers = computed(() => recommendationTiers)
</script>

<template>
  <div class="overflow-x-auto" data-testid="benchmark-recommendation">
    <p class="pb-2 text-sm text-secondary">
      {{ t('askJoobyBenchmark.recommendation.hint') }}
    </p>
    <table class="table table-sm table-zebra jube-table">
      <thead>
        <tr>
          <th scope="col">{{ t('askJoobyBenchmark.recommendation.role') }}</th>
          <th v-for="tier in tiers" :key="tier" scope="col">{{ t(tierLabelKey(tier)) }}</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="role in roles" :key="role">
          <th scope="row" class="text-start">{{ t(roleLabelKey(role)) }}</th>
          <td v-for="tier in tiers" :key="tier" :data-testid="`recommendation-${role}-${tier}`">
            <span v-if="recommendationCell(comparison, role, tier)?.profileName" dir="auto">{{
              recommendationCell(comparison, role, tier)?.profileName
            }}</span>
            <span v-else class="text-secondary">{{
              t(
                `askJoobyBenchmark.recommendation.notes.${recommendationCell(comparison, role, tier)?.noteId ?? 2}`,
              )
            }}</span>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>
