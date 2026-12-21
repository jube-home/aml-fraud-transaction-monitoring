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
import type { SqlTestResult } from './api'

defineProps<{ result: SqlTestResult }>()

const { t } = useI18n()
</script>

<template>
  <div
    class="flex flex-col gap-1 rounded-box border border-base-300 p-3 text-sm"
    role="status"
    data-testid="case-test-result"
  >
    <p class="flex items-center gap-2 font-medium">
      <span
        :class="['badge badge-sm', result.passed ? 'badge-success' : 'badge-error']"
        data-testid="case-test-outcome"
      >
        {{ result.passed ? t('caseTest.passed') : t('caseTest.failed') }}
      </span>
      <span v-if="result.code" key="code" class="font-mono text-xs" data-testid="case-test-code">
        {{ result.code }}
      </span>
    </p>
    <p v-if="result.message" key="message" data-testid="case-test-message">{{ result.message }}</p>
    <p v-if="result.caseId !== undefined" key="case" data-testid="case-test-found">
      {{
        result.caseId > 0
          ? t('caseTest.caseFound', { id: result.caseId })
          : t('caseTest.caseNotFound')
      }}
    </p>
    <p class="text-xs text-base-content/70" data-testid="case-test-time">
      {{ t('caseTest.milliseconds', { count: result.milliseconds }) }}
    </p>
  </div>
</template>
