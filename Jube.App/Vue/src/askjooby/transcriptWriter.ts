/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

import {
  activityHtml,
  activityRoles,
  attachmentsHtml,
  defaultFeedbackLabels,
  defaultPlanLabels,
  extractSvgBlocks,
  extractValidationNotes,
  metaHtml,
  neutraliseMarkdownImages,
  parsePlan,
  planHtml,
  planStepHtml,
  svgDiagramHtml,
  unwrapMarkdownBlocks,
  validationNoteHtml,
  withoutSvgBlocks,
  withoutValidationNotes,
} from './render'
import { decisionDetail, decisionLabel, readDecision } from './decision'
import type { FeedbackLabels, PlanLabels } from './render'
import type { ChatSurface, SurfaceMessage } from './controller'
import type { ActivityKind, Attachment, TranscriptEntry } from './types'

export type Say = (key: string, fallback: string, params?: Record<string, unknown>) => string

export interface TranscriptWriterOptions {
  surface: () => ChatSurface | undefined
  say: Say
  now: () => Date
  fileUrl?: (id: number) => string
  fileText?: (id: number) => Promise<string>
  interactive: boolean
  onShown?: () => void
  onMessage?: (role: 'User' | 'Assistant') => void
}

export interface MessageExtras {
  id?: number | null
  timestamp?: string | Date | null
  stats?: Parameters<typeof metaHtml>[0]['stats']
  attachments?: Attachment[] | null
  greeting?: boolean
}

export interface TranscriptTimes {
  startedAt: string | null
  updatedAt: string | null
}

export function createTranscriptWriter(options: TranscriptWriterOptions) {
  let planIndex: number | null = null
  let planStep: number | null = null
  let epoch = 0

  const feedbackLabels = (): FeedbackLabels => ({
    good: options.say('feedbackGood', defaultFeedbackLabels.good),
    bad: options.say('feedbackBad', defaultFeedbackLabels.bad),
    flag: options.say('feedbackFlag', defaultFeedbackLabels.flag ?? ''),
  })

  function show(message: SurfaceMessage): number {
    const surface = options.surface()
    const index = surface?.add(message) ?? -1

    options.onShown?.()
    surface?.scrollToBottom()

    return index
  }

  function addActivity(
    kind: ActivityKind,
    text: string,
    detail?: string | null,
    iconId?: number | null,
    timestamp?: string | Date | null,
  ): void {
    if (kind === 'Thought' || kind === 'Thinking') {
      show({ role: activityRoles[kind], text })
      return
    }

    show({
      role: activityRoles[kind],
      html: activityHtml(kind, text, detail, iconId, timestamp ?? options.now()),
    })
  }

  function planLabels(): PlanLabels {
    const say = options.say

    return {
      title: say('planTitle', defaultPlanLabels.title),
      progress: (done, total) =>
        say('planProgress', defaultPlanLabels.progress(done, total), { done, total }),
      revision: (revision) =>
        say('planRevision', defaultPlanLabels.revision(revision), { revision }),
      reason: (reason) => say('planReason', defaultPlanLabels.reason(reason), { reason }),
      status: {
        pending: say('planPending', defaultPlanLabels.status.pending),
        in_progress: say('planInProgress', defaultPlanLabels.status.in_progress),
        done: say('planDone', defaultPlanLabels.status.done),
        blocked: say('planBlocked', defaultPlanLabels.status.blocked),
        skipped: say('planSkipped', defaultPlanLabels.status.skipped),
        returned: say('planReturned', defaultPlanLabels.status.returned),
      },
    }
  }

  function resetPlan(): void {
    planIndex = null
    planStep = null
  }

  function markStep(detail: string | null | undefined): void {
    const plan = parsePlan(detail)

    if (!plan || plan.current === planStep) return

    planStep = plan.current

    const step = plan.steps.find((candidate) => candidate.number === plan.current)

    if (!step) return

    const label = options.say('planStep', `Step ${step.number} of ${plan.steps.length}`, {
      current: step.number,
      total: plan.steps.length,
    })

    show({ role: 'marker', html: planStepHtml(label, step.step) })
  }

  function clear(): void {
    epoch++
    resetPlan()
    options.surface()?.clear()
  }

  function showPlan(text: string, detail: string | null | undefined): void {
    const html = planHtml(detail, planLabels())

    if (!html) {
      addActivity('Step', text)
      return
    }

    if (planIndex !== null) {
      options.surface()?.update(planIndex, { html })
      markStep(detail)
      options.surface()?.scrollToBottom()
      return
    }

    planIndex = show({ role: activityRoles.Plan, html })
    planStep = parsePlan(detail)?.current ?? null
  }

  function prose(text: string): string {
    return neutraliseMarkdownImages(
      unwrapMarkdownBlocks(withoutSvgBlocks(withoutValidationNotes(text))),
    )
  }

  function showValidationNotes(text: string): void {
    const title = options.say('validationNoteTitle', "Jadek's note")

    extractValidationNotes(text).forEach((note) => {
      show({ role: 'note', html: validationNoteHtml(note, title) })
    })
  }

  function showSvgBlocks(text: string): void {
    extractSvgBlocks(text).forEach((source, index) => {
      const html = svgDiagramHtml(`diagram-${index + 1}`, source)

      if (html) show({ role: 'files', html })
    })
  }

  async function addAttachments(attachments: Attachment[]): Promise<void> {
    const { fileUrl, fileText } = options
    const isImage = (attachment: Attachment): boolean =>
      fileText !== undefined && /\.svg$/i.test(attachment.name)
    const images = attachments.filter(isImage)
    const files = attachments.filter((attachment) => !isImage(attachment))

    if (files.length > 0) {
      show({ role: 'files', html: attachmentsHtml(files, fileUrl) })
    }

    const written = epoch
    const surface = options.surface()
    const slots = images.map((image) => ({
      image,
      index: show({ role: 'files', html: attachmentsHtml([image], fileUrl) }),
    }))

    for (const { image, index } of slots) {
      try {
        const html = svgDiagramHtml(image.name, await fileText!(image.id))

        if (!html || written !== epoch || surface !== options.surface()) continue

        surface?.update(index, { html })
        surface?.scrollToBottom()
      } catch {
        continue
      }
    }
  }

  function addMessage(
    role: 'User' | 'Assistant',
    text: string,
    extras: MessageExtras = {},
  ): number {
    options.onMessage?.(role)

    const decision = role === 'User' ? readDecision(options.say, text) : null

    if (decision) {
      const notice = show({
        role: activityRoles.Handoff,
        html: activityHtml(
          'Handoff',
          decisionLabel(options.say, decision),
          decisionDetail(options.say, decision),
          null,
          extras.timestamp ?? options.now(),
        ),
      })

      if (extras.attachments?.length) void addAttachments(extras.attachments)

      return notice
    }

    const index = show({
      role: role === 'User' ? 'user' : 'ai',
      text: role === 'User' ? text : prose(text),
    })

    if (role === 'Assistant') {
      showValidationNotes(text)
      showSvgBlocks(text)
    }

    if (extras.attachments?.length) {
      void addAttachments(extras.attachments)
    }

    if (role === 'Assistant') {
      show({
        role: 'meta',
        html: metaHtml({
          labels: feedbackLabels(),
          timestamp: extras.timestamp,
          stats: extras.stats,
          messageId: extras.greeting || !options.interactive ? null : (extras.id ?? null),
        }),
      })
    } else if (extras.timestamp) {
      show({ role: 'meta', html: metaHtml({ timestamp: extras.timestamp }) })
    }

    return index
  }

  function renderTranscript(entries: TranscriptEntry[]): TranscriptTimes {
    clear()

    let first = true

    for (const entry of entries) {
      if (entry.kind === 'Message') {
        if (entry.role === 'User') resetPlan()

        const greeting = first

        first = false
        addMessage(entry.role, entry.text, {
          id: entry.role === 'Assistant' ? entry.id : null,
          timestamp: entry.createdDate,
          stats: entry,
          attachments: entry.attachments,
          greeting,
        })
      } else if (entry.kind === 'Plan') {
        showPlan(entry.text, entry.detail)
      } else {
        addActivity(entry.kind, entry.text, entry.detail, entry.iconId, entry.createdDate)
      }
    }

    options.surface()?.scrollToBottom(true)

    return {
      startedAt: entries[0]?.createdDate ?? null,
      updatedAt: entries.at(-1)?.createdDate ?? null,
    }
  }

  return {
    show,
    addActivity,
    planLabels,
    showPlan,
    addMessage,
    addAttachments,
    showSvgBlocks,
    showValidationNotes,
    clear,
    prose,
    feedbackLabels,
    renderTranscript,
    resetPlan,
  }
}
