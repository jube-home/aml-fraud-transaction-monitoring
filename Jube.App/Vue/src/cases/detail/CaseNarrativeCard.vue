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
import { useFormat } from '../../composables/useFormat'
import CaseNoteFiles from './CaseNoteFiles.vue'
import NoteAvatar from './NoteAvatar.vue'
import NarrativeFixControl from './NarrativeFixControl.vue'
import NarrativeRefreshButton from './NarrativeRefreshButton.vue'
import { noteSource, sourceOf, type NarrativeChain } from './noteGroups'
import { plainText } from './text'
import { useCollapsedCards } from '../../preferences/useCollapsedCards'

const props = defineProps<{ chain: NarrativeChain; closed?: boolean }>()
const cards = useCollapsedCards()

const { t } = useI18n()
const byAskJooby = computed(() => sourceOf(props.chain.shown) === noteSource.askJooby)
const { dateTime } = useFormat()
</script>

<template>
  <article
    class="flex min-w-0 flex-col gap-2 rounded-box border border-base-300 bg-base-100 p-3"
    data-testid="case-narrative"
  >
    <header class="flex flex-wrap items-center gap-2">
      <NoteAvatar :note="chain.shown" />
      <h3 class="text-sm heading-title">{{ t('caseDetail.notes.narrative.title') }}</h3>
      <span
        class="badge badge-sm"
        :class="byAskJooby ? 'badge-primary badge-soft' : 'badge-ghost'"
        data-testid="case-narrative-source"
        >{{
          byAskJooby
            ? t('caseDetail.notes.narrative.source.askJooby')
            : t('caseDetail.notes.narrative.source.demonstration')
        }}</span
      >
      <span class="badge badge-ghost badge-sm" data-testid="case-narrative-version">{{
        t('caseDetail.notes.narrative.version', { n: chain.shown.version ?? 1 })
      }}</span>
      <span class="font-mono text-xs text-base-content/70">{{
        t('caseDetail.notes.narrative.written', { date: dateTime(chain.shown.createdDate) })
      }}</span>
      <span
        v-if="chain.shown.askJoobyConversationId"
        class="font-mono text-xs text-base-content/70"
        data-testid="case-narrative-run"
        >{{ t('caseDetail.notes.narrative.run', { n: chain.shown.askJoobyConversationId }) }}</span
      >
      <span class="ms-auto flex flex-wrap items-center gap-1">
        <NarrativeRefreshButton :case-id="chain.caseId" :closed="closed" />
        <NarrativeFixControl :note="chain.shown" />
      </span>
    </header>
    <p class="whitespace-pre-line text-sm" data-testid="case-narrative-text">
      {{ plainText(chain.shown.note) }}
    </p>
    <CaseNoteFiles v-if="(chain.shown.files ?? []).length > 0" :files="chain.shown.files ?? []" />
    <p class="text-xs text-base-content/70" data-testid="case-narrative-readonly">
      {{
        byAskJooby
          ? t('caseDetail.notes.narrative.readOnly')
          : t('caseDetail.notes.narrative.readOnlyDemonstration')
      }}
    </p>
    <details
      v-if="chain.earlier.length > 0"
      class="collapse border border-base-300 bg-base-100"
      :open="cards.isOpen('caseNarrative:earlier')"
      @toggle="cards.toggled('caseNarrative:earlier', $event)"
    >
      <summary class="collapse-title min-h-0 py-2 text-sm font-medium">
        {{ t('caseDetail.notes.narrative.earlier', { n: chain.earlier.length }) }}
      </summary>
      <div class="collapse-content flex flex-col gap-3">
        <section
          v-for="note in chain.earlier"
          :key="note.id"
          class="flex flex-col gap-1 border-t border-base-300 pt-2"
          data-testid="case-narrative-earlier"
        >
          <span class="flex flex-wrap items-center gap-3 font-mono text-xs text-base-content/70">
            <span>{{ t('caseDetail.notes.narrative.version', { n: note.version ?? 1 }) }}</span>
            <span>{{ dateTime(note.createdDate) }}</span>
            <NarrativeFixControl :note="note" earlier />
          </span>
          <p class="whitespace-pre-line text-sm">{{ plainText(note.note) }}</p>
        </section>
      </div>
    </details>
  </article>
</template>
