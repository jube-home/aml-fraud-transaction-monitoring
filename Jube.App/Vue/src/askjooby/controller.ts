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

import { reactive } from 'vue'
import { ApiError } from '../api/useApi'
import { kindOf, refusalOf } from './attachmentRules'
import { pickOfflineWelcome, pickUnpermittedWelcome } from './offlineWelcome'
import { formatTimestamp, joinWithAnd } from './format'
import { activityHtml, metaHtml, parsePlan, thinkingLabel } from './render'
import { advanceTiming, emptyTiming, timingOf, type PlanTiming } from './planTracker'
import { createTranscriptWriter } from './transcriptWriter'
import type { JoobyApi } from './api'
import type { TurnHealth } from './turnHealth'
import type {
  ActivityKind,
  ConversationSummary,
  MessageStats,
  PendingApproval,
  PendingAttachment,
  PlanView,
  StreamItem,
  TranscriptEntry,
} from './types'

export interface SurfaceMessage {
  role: string
  text?: string
  html?: string
}

export interface ChatSurface {
  add: (message: SurfaceMessage) => number
  update: (index: number, message: { text?: string; html?: string }) => void
  clear: () => void
  scrollToBottom: (force?: boolean) => void
}

export interface JoobyOptions {
  api: JoobyApi
  offline: boolean
  unpermitted?: boolean
  greeting?: 'model' | 'static'
  isLandlord: boolean
  pageContext: () => string
  onConversationsChanged: () => void
  notify: (kind: 'error' | 'info', text: string) => void
  t?: (key: string, params?: Record<string, unknown>) => string
  now?: () => Date
}

export interface JoobyState {
  conversationId: number | null
  busy: boolean
  allowStop: boolean
  stopping: boolean
  thinking: boolean
  options: string[]
  optionsOptional: boolean
  exclusive: boolean
  hint: string
  selected: string[]
  pending: PendingAttachment[]
  approvals: PendingApproval[]
  resume: { runId: number } | null
  health: TurnHealth | null
  plan: PlanView | null
  planTiming: PlanTiming
  hasExchange: boolean
  empty: boolean
  startedAt: string | null
  updatedAt: string | null
}

interface StreamRun {
  abort: AbortController
  context: ReplyContext
}

interface ReplyContext {
  isGreeting: boolean
  assistantIndex: number | null
  assistantText: string
  assistantAt: Date | null
  metaIndex: number | null
  messageId: number | null
  stats: Partial<MessageStats> | undefined
  thinkingPasses: Map<string, { index: number; text: string }>
  rejoining: boolean
  rejoined: boolean
  segments: { index: number; text: string }[]
}

const elsewherePollMs = 4000

function restartReply(context: ReplyContext): void {
  context.assistantIndex = null
  context.assistantText = ''
  context.metaIndex = null
  context.messageId = null
  context.stats = undefined
  context.thinkingPasses.clear()
  context.rejoining = false
  context.rejoined = true
  context.segments = []
}

function refusalMessage(error: unknown): string | undefined {
  if (!(error instanceof ApiError)) return undefined

  const body = error.body as { errors?: { errorMessage?: string }[] } | undefined

  return body?.errors?.[0]?.errorMessage
}

function releasePreview(attachment: PendingAttachment): void {
  if (attachment.previewUrl) URL.revokeObjectURL(attachment.previewUrl)
}

function messageOf(error: unknown): string {
  if (error instanceof ApiError) {
    const errors = (error.body as { errors?: { errorMessage?: string }[] } | undefined)?.errors

    return errors?.[0]?.errorMessage ?? `The request failed with status ${error.status}.`
  }

  return error instanceof Error ? error.message : String(error)
}

export function createJoobyController(options: JoobyOptions) {
  const state = reactive<JoobyState>({
    conversationId: null,
    busy: false,
    allowStop: true,
    stopping: false,
    thinking: false,
    options: [],
    optionsOptional: false,
    exclusive: false,
    hint: '',
    selected: [],
    pending: [],
    approvals: [],
    resume: null,
    health: null,
    plan: null,
    planTiming: emptyTiming(),
    hasExchange: false,
    empty: false,
    startedAt: null,
    updatedAt: null,
  })

  const runs = new Map<number, StreamRun>()
  const busyConversations = new Set<number>()
  const elsewhere = new Set<number>()
  let surface: ChatSurface | undefined
  let creating: Promise<number> | undefined
  let pendingKey = 0

  const now = (): Date => options.now?.() ?? new Date()
  const say = (key: string, fallback: string, params?: Record<string, unknown>): string => {
    const translated = options.t?.(`askJooby.${key}`, params)

    return translated && translated !== `askJooby.${key}` ? translated : fallback
  }
  const current = (id: number): boolean => state.conversationId === id
  const writer = createTranscriptWriter({
    surface: () => surface,
    say,
    now,
    fileUrl: options.api.fileUrl,
    fileText: options.api.fileText,
    interactive: true,
    onShown: () => {
      state.updatedAt = now().toISOString()
    },
    onMessage: (role) => {
      state.empty = false

      if (role === 'User') state.hasExchange = true
    },
  })
  const {
    show,
    addActivity,
    showPlan,
    addMessage,
    addAttachments,
    showSvgBlocks,
    showValidationNotes,
    prose,
    feedbackLabels,
  } = writer

  function attach(next: ChatSurface | undefined): void {
    surface = next
  }

  function setBusy(id: number, busy: boolean, allowStop = true): void {
    if (busy) busyConversations.add(id)
    else busyConversations.delete(id)

    if (current(id)) {
      state.busy = busy
      state.allowStop = allowStop
    }
  }

  function renderTranscript(entries: TranscriptEntry[]): void {
    state.hasExchange = false
    state.options = []
    state.selected = []
    state.approvals = []
    state.resume = null
    state.health = null

    const last = entries
      .map((entry) => entry.kind === 'Message' && entry.role === 'User')
      .lastIndexOf(true)
    const plans = entries.slice(last + 1).flatMap((entry) => (entry.kind === 'Plan' ? [entry] : []))

    state.plan = parsePlan(plans.at(-1)?.detail) ?? null
    state.planTiming = timingOf(
      plans.map((entry) => ({
        current: parsePlan(entry.detail)?.current ?? null,
        at: Date.parse(entry.createdDate ?? ''),
      })),
    )

    const times = writer.renderTranscript(entries)

    state.startedAt = times.startedAt

    if (times.updatedAt === null) state.updatedAt = null
  }

  function followPlan(detail: string | null | undefined): void {
    const plan = parsePlan(detail)

    if (!plan) return

    state.plan = plan
    state.planTiming = advanceTiming(state.planTiming, plan.current, now().getTime())
  }

  function forgetPlan(): void {
    state.plan = null
    state.planTiming = emptyTiming()
  }

  function showSelection(
    choices: string[] | undefined,
    hint: string,
    optional = false,
    exclusive = false,
  ): void {
    state.options = choices ?? []
    state.selected = []
    state.hint = hint
    state.optionsOptional = optional
    state.exclusive = exclusive
  }

  function showMeta(context: ReplyContext): void {
    const html = metaHtml({
      labels: feedbackLabels(),
      timestamp: context.assistantAt,
      stats: context.stats,
      messageId: context.messageId,
    })

    if (context.metaIndex === null) context.metaIndex = show({ role: 'meta', html })
    else surface?.update(context.metaIndex, { html })
  }

  function interim(text: string, label: string, mark = '######'): string {
    const banner = `> ${mark} ${label}`
    const unfenced = (text.match(/^\s*```/gm)?.length ?? 0) % 2 === 0 ? text : `${text}\n\`\`\``

    return prose(`${banner}\n\n${unfenced}`)
  }

  function draftLabel(): string {
    return say('interimChecking', 'Being checked')
  }

  function streamReply(context: ReplyContext, chunk: string): void {
    context.assistantText += chunk

    if (context.assistantIndex === null && !/[\p{L}\p{N}]/u.test(context.assistantText)) return

    const text = context.isGreeting
      ? prose(context.assistantText)
      : interim(context.assistantText, draftLabel())

    if (context.assistantIndex === null) {
      context.assistantAt = now()
      context.assistantIndex = show({ role: 'ai', text })
      context.segments.push({ index: context.assistantIndex, text: context.assistantText })
    } else {
      surface?.update(context.assistantIndex, { text })
      context.segments.at(-1)!.text = context.assistantText
    }
  }

  function finishReply(context: ReplyContext, chunk: string, replace: boolean): void {
    const last = context.segments.at(-1)
    const text = replace && chunk ? chunk : (context.assistantText || (last?.text ?? '')) + chunk
    const inPlace = context.segments.length === 1 && context.assistantIndex === last?.index

    if (!inPlace) {
      const label = say('interimReplaced', 'Superseded')

      context.segments.forEach((segment) =>
        surface?.update(segment.index, { text: interim(segment.text, label, '####') }),
      )
      context.assistantIndex = null
    }

    context.assistantText = text
    context.segments = []

    if (context.assistantIndex !== null) {
      surface?.update(context.assistantIndex, { text: prose(text) })
    } else if (text) {
      context.assistantAt = now()
      context.assistantIndex = show({ role: 'ai', text: prose(text) })
    }
  }

  function handle(conversationId: number, item: StreamItem, context: ReplyContext): void {
    if (item.kind === 'Title') {
      options.onConversationsChanged()
      return
    }

    if (!current(conversationId) || context.rejoining) return

    const closePass = (label: string | undefined): void => {
      context.thinkingPasses.delete(thinkingLabel(label) ?? '')
    }
    const resetAssistant = (): void => {
      context.assistantIndex = null
      context.assistantText = ''
      context.metaIndex = null
      context.messageId = null
      context.stats = undefined
    }

    switch (item.kind) {
      case 'Text': {
        context.thinkingPasses.clear()
        state.thinking = false

        if (item.messageId) {
          finishReply(context, item.text ?? '', item.replace ?? false)
          context.messageId = context.isGreeting ? null : item.messageId
          showValidationNotes(context.assistantText)
          showMeta(context)

          showSvgBlocks(context.assistantText)

          if (item.attachments?.length) void addAttachments(item.attachments)
        } else if (item.text) {
          streamReply(context, item.text)
        }

        surface?.scrollToBottom()
        break
      }
      case 'Thinking': {
        resetAssistant()

        const key = thinkingLabel(item.agentLabel) ?? ''
        let pass = context.thinkingPasses.get(key)

        if (!item.text) break

        if (!pass) {
          state.thinking = false

          if (key) show({ role: 'who', html: activityHtml('Thinking', key, null, null, null) })

          pass = { index: show({ role: 'thinking', text: item.text }), text: item.text }
          context.thinkingPasses.set(key, pass)
        } else {
          pass.text += item.text
          surface?.update(pass.index, { text: pass.text })
        }

        surface?.scrollToBottom()
        break
      }
      case 'Step':
        resetAssistant()
        closePass(item.agentLabel)
        addActivity('Step', item.text, item.detail, item.iconId)
        state.thinking = true
        break
      case 'Thought':
        resetAssistant()
        closePass(item.agentLabel)
        addActivity('Thought', item.text)
        state.thinking = true
        break
      case 'Plan':
        resetAssistant()
        showPlan(item.text, item.detail)
        followPlan(item.detail)
        state.thinking = true
        break
      case 'Guard':
        resetAssistant()
        addActivity('Guard', item.text, item.detail)
        break
      case 'Delegation':
      case 'Handoff':
      case 'Validation':
      case 'Revision':
        resetAssistant()
        closePass(item.agentLabel)
        addActivity(item.kind, item.text, item.detail)
        state.thinking = true
        break
      case 'Stats':
        if (context.assistantIndex !== null) {
          context.stats = item
          showMeta(context)
        }

        break
      case 'Suggestions':
        showSelection(item.suggestions, '', true)
        break
      case 'Resume':
        state.resume = { runId: item.resumeFromRunId }
        break
      case 'Health':
        state.health = item.health
        break
      case 'Clarification':
        showSelection(
          item.options,
          item.exclusive
            ? item.allowFreeText
              ? say('hintPickOrType', 'Pick one, or just type your own answer below.')
              : say('hintPick', 'Pick one.')
            : item.allowFreeText
              ? say('hintTickOrType', 'Tick one or more, or just type your own answer below.')
              : say('hintTick', 'Tick one or more.'),
          false,
          item.exclusive === true,
        )
        break
      case 'Approval':
        if (!state.approvals.some((approval) => approval.id === item.approvalId)) {
          state.approvals.push({
            id: item.approvalId,
            tool: item.agentLabel ?? '',
            summary: item.text,
            detail: item.detail ?? '',
          })
        }

        break
      case 'Error':
        resetAssistant()
        context.thinkingPasses.clear()
        addActivity('Error', item.text)
        break
    }
  }

  async function run(
    conversationId: number,
    path: 'Start' | 'SendMessage',
    body: unknown,
    isGreeting: boolean,
    allowStop: boolean,
  ): Promise<void> {
    const abort = new AbortController()

    writer.resetPlan()

    if (current(conversationId)) {
      state.health = null
      forgetPlan()
    }

    const context: ReplyContext = {
      isGreeting,
      assistantIndex: null,
      assistantText: '',
      assistantAt: null,
      metaIndex: null,
      messageId: null,
      stats: undefined,
      thinkingPasses: new Map(),
      rejoining: false,
      rejoined: false,
      segments: [],
    }

    runs.set(conversationId, { abort, context })
    state.thinking = current(conversationId)
    setBusy(conversationId, true, allowStop)

    try {
      const items = await options.api.stream(path, conversationId, body, abort.signal)

      let received = 0

      for await (const item of items) {
        received += 1
        handle(conversationId, item, context)
      }

      if (received === 0 && !isGreeting && current(conversationId)) {
        const sent = 'Passed to the run that is still going. If it has stalled, press Stop.'

        addActivity('Step', say('guidanceSent', sent))
      }
    } catch (error) {
      if (
        !(error instanceof DOMException && error.name === 'AbortError') &&
        current(conversationId)
      ) {
        state.thinking = false
        addActivity(
          'Error',
          say('errorWentWrong', `Something went wrong: ${messageOf(error)}`, {
            message: messageOf(error),
          }),
        )
      }
    } finally {
      const unfinished = context.segments.at(-1)

      if (unfinished && !context.isGreeting && current(conversationId) && !context.rejoining) {
        const label = say('interimUnfinished', 'Not completed')

        surface?.update(unfinished.index, { text: interim(unfinished.text, label, '#####') })
      }

      runs.delete(conversationId)
      setBusy(conversationId, false)
      options.onConversationsChanged()

      if (current(conversationId)) {
        state.thinking = false
        state.stopping = false

        if (context.rejoined) void openConversation(conversationId, false)
      }
    }
  }

  async function liveElsewhere(id: number): Promise<boolean> {
    try {
      const row = await options.api.summary?.(id)

      return (row?.liveTurns ?? 0) > 0
    } catch {
      return false
    }
  }

  function showStillRunning(): void {
    const note =
      'This run is still going. A new message is passed to it as guidance. Press Stop to end it.'

    addActivity('Step', say('stillRunning', note))
  }

  async function watchElsewhere(id: number): Promise<void> {
    while (elsewhere.has(id)) {
      await new Promise((resolve) => setTimeout(resolve, elsewherePollMs))

      if (!elsewhere.has(id)) return

      if (await liveElsewhere(id)) continue

      elsewhere.delete(id)
      setBusy(id, false)

      if (current(id)) {
        state.stopping = false
        void openConversation(id, false)
      }
    }
  }

  async function startConversation(conversationId: number): Promise<void> {
    if (options.offline) {
      const stats = await options.api.startupStats().catch(() => null)

      addMessage('Assistant', pickOfflineWelcome(stats), { timestamp: now(), greeting: true })

      return
    }

    await run(conversationId, 'Start', { pageContext: options.pageContext() }, true, false)
  }

  async function restoreApprovals(id: number): Promise<void> {
    try {
      const waiting = await options.api.approvals(id)

      if (!current(id)) return

      state.approvals = waiting.map((approval) => ({
        id: approval.id,
        tool: approval.toolName,
        summary: approval.summary,
        detail: approval.argumentsJson,
      }))
    } catch {
      if (current(id)) state.approvals = []
    }
  }

  function keepUploading(): void {
    state.pending.filter((attachment) => !attachment.uploading).forEach(releasePreview)
    state.pending = state.pending.filter((attachment) => attachment.uploading)
  }

  async function openConversation(id: number, allowGreeting = true): Promise<void> {
    state.conversationId = id
    keepUploading()
    state.busy = busyConversations.has(id)
    state.thinking = false

    const rerun = runs.get(id)

    if (rerun) rerun.context.rejoining = true

    const entries = await options.api.messages(id)

    if (!current(id)) return

    renderTranscript(entries)
    await restoreApprovals(id)

    if (!current(id)) return

    const running = !runs.has(id) && entries.length > 0 && (await liveElsewhere(id))

    if (!current(id)) return

    if (running) {
      const watching = elsewhere.has(id)

      elsewhere.add(id)
      setBusy(id, true)
      showStillRunning()

      if (!watching) void watchElsewhere(id)
    }

    if (rerun && runs.get(id) === rerun) restartReply(rerun.context)
    else if (rerun) void openConversation(id, false)

    state.empty = entries.length === 0 && !runs.has(id)

    if (allowGreeting && entries.length === 0 && options.greeting !== 'static') {
      state.empty = false
      void startConversation(id)
    } else if (runs.has(id)) {
      state.thinking = true
      surface?.scrollToBottom(true)
    }
  }

  async function newConversation(allowGreeting = true): Promise<number> {
    if (options.unpermitted) {
      state.conversationId = null
      addMessage('Assistant', pickUnpermittedWelcome(), { timestamp: now(), greeting: true })

      return -1
    }

    const conversation: ConversationSummary = await options.api.create()

    options.onConversationsChanged()
    await openConversation(conversation.id, allowGreeting)

    return conversation.id
  }

  async function createQuietly(): Promise<number> {
    const conversation: ConversationSummary = await options.api.create()

    state.conversationId = conversation.id
    options.onConversationsChanged()

    return conversation.id
  }

  async function ensureConversation(): Promise<number> {
    if (state.conversationId !== null) return state.conversationId

    creating ??= createQuietly().finally(() => {
      creating = undefined
    })

    return creating
  }

  async function removeConversation(id: number): Promise<void> {
    await options.api.remove(id)
    runs.get(id)?.abort.abort()
    runs.delete(id)
    busyConversations.delete(id)
    elsewhere.delete(id)
    options.onConversationsChanged()

    if (current(id)) {
      state.conversationId = null
      state.busy = false
      state.thinking = false
      state.hasExchange = false
      state.empty = false
      forgetPlan()
      writer.clear()
    }
  }

  function canSend(typed: string): boolean {
    return (
      !options.offline &&
      !options.unpermitted &&
      (typed.trim() !== '' ||
        state.pending.some((attachment) => !attachment.uploading) ||
        state.selected.length > 0)
    )
  }

  async function send(
    typed: string,
    displayed: boolean,
    approval?: { id: string; detail: string },
  ): Promise<void> {
    const trimmed = typed.trim()

    if (!canSend(trimmed)) return

    const selectedPart = joinWithAnd(state.selected)
    const text = selectedPart ? (trimmed ? `${selectedPart} -- ${trimmed}` : selectedPart) : trimmed
    const ready = state.pending.filter((attachment) => !attachment.uploading)
    const attachmentIds = ready.map((attachment) => attachment.id!)

    state.options = []
    state.selected = []
    state.hint = ''
    state.empty = false
    state.resume = null
    keepUploading()

    if (!displayed) {
      const shown = approval ? `${text}\n${approval.detail}` : text

      addMessage('User', shown, { timestamp: now() })
    } else state.hasExchange = true

    surface?.scrollToBottom(true)

    if (ready.length > 0) {
      await addAttachments(ready.map(({ id, name, kind }) => ({ id: id!, name, kind })))
    }

    let conversationId: number

    try {
      conversationId = await ensureConversation()
    } catch (error) {
      addActivity(
        'Error',
        say('errorStartConversation', `Could not start a conversation: ${messageOf(error)}`, {
          message: messageOf(error),
        }),
      )
      return
    }

    if (busyConversations.has(conversationId)) {
      try {
        await options.api.guidance(conversationId, text)
        const sent = 'Passed to the run that is still going. If it has stalled, press Stop.'

        addActivity('Step', say('guidanceSent', sent))
      } catch {
        addActivity(
          'Error',
          say('errorGuidance', "That didn't reach Jooby -- try sending it again in a moment."),
        )
      }

      return
    }

    void run(
      conversationId,
      'SendMessage',
      {
        text,
        pageContext: options.pageContext(),
        attachmentFileIds: attachmentIds,
        ...(approval ? { approvalId: approval.id } : {}),
      },
      false,
      true,
    )
  }

  async function continueTurn(): Promise<void> {
    const resume = state.resume
    const conversationId = state.conversationId

    if (resume === null || conversationId === null || options.offline || options.unpermitted) return

    if (busyConversations.has(conversationId)) return

    state.resume = null
    state.options = []
    state.selected = []
    state.hint = ''

    const text = say('continueMessage', 'Continue')

    addMessage('User', text, { timestamp: now() })

    void run(
      conversationId,
      'SendMessage',
      {
        text,
        pageContext: options.pageContext(),
        attachmentFileIds: [],
        resumeFromRunId: resume.runId,
      },
      false,
      true,
    )
  }

  async function flagAnswer(messageId: number): Promise<string | undefined> {
    const conversationId = state.conversationId

    if (conversationId === null) return undefined

    try {
      const confirmation = await options.api.flag(conversationId, messageId)

      addActivity('Step', confirmation)

      return confirmation
    } catch (error) {
      options.notify(
        'error',
        say('errorFlag', `Couldn't record that: ${messageOf(error)}`, {
          message: messageOf(error),
        }),
      )

      return undefined
    }
  }

  async function stop(): Promise<void> {
    const id = state.conversationId

    if (id === null) return

    const run = runs.get(id)

    const stopRequestedFallback =
      'Stopping: Jooby is wrapping up from what it has. Press Stop again to force it.'

    const abortLocally = (): void => {
      run?.abort.abort()
      state.thinking = false
      state.stopping = false
      setBusy(id, false)
      addActivity('Step', say('stopped', 'Stopped.'))
    }

    if (options.offline || (run === undefined && !elsewhere.has(id))) {
      abortLocally()

      return
    }

    try {
      const result = await options.api.stop(id)

      if (result.outcome === 'AlreadyFinished') {
        abortLocally()

        return
      }

      state.stopping = true

      addActivity(
        'Step',
        result.outcome === 'Forced'
          ? say('stopForced', 'Forcing the stop.')
          : say('stopRequested', stopRequestedFallback),
      )
    } catch {
      abortLocally()
    }
  }

  async function attachFile(file: File): Promise<void> {
    const refusal = refusalOf(file, state.pending.length)

    if (refusal) {
      addActivity(
        'Error',
        say(refusal.key.slice('askJooby.'.length), refusal.fallback, refusal.params),
      )
      return
    }

    const key = `pending-${(pendingKey += 1)}`
    const kind = kindOf(file)

    state.pending.push({
      key,
      name: file.name,
      uploading: true,
      kind,
      previewUrl: kind === 'Image' ? URL.createObjectURL?.(file) : undefined,
    })

    try {
      const conversationId = await ensureConversation()
      const uploaded = await options.api.upload(conversationId, file)
      const entry = state.pending.find((attachment) => attachment.key === key)

      if (entry) {
        entry.id = uploaded.id
        entry.name = uploaded.name ?? file.name
        entry.uploading = false
      }
    } catch (error) {
      state.pending.filter((attachment) => attachment.key === key).forEach(releasePreview)
      state.pending = state.pending.filter((attachment) => attachment.key !== key)
      addActivity(
        'Error',
        refusalMessage(error) ??
          say('errorAttach', `"${file.name}" could not be attached.`, { name: file.name }),
      )
    }
  }

  function removeAttachment(key: string): void {
    const entry = state.pending.find((attachment) => attachment.key === key)

    state.pending = state.pending.filter((attachment) => attachment.key !== key)

    if (entry) releasePreview(entry)

    if (entry?.id !== undefined) void options.api.removeFile(entry.id).catch(() => undefined)
  }

  async function submitFeedback(
    messageId: number,
    isPositive: boolean,
  ): Promise<string | undefined> {
    const conversationId = state.conversationId

    if (conversationId === null) return undefined

    try {
      const confirmation = await options.api.feedback(conversationId, messageId, isPositive)

      addActivity('Step', confirmation)

      return confirmation
    } catch (error) {
      options.notify(
        'error',
        say('errorFeedback', `Couldn't save feedback: ${messageOf(error)}`, {
          message: messageOf(error),
        }),
      )

      return undefined
    }
  }

  async function decideApproval(approvalId: string, approve: boolean): Promise<void> {
    const conversationId = state.conversationId
    const approval = state.approvals.find((candidate) => candidate.id === approvalId)

    if (conversationId === null || !approval) return

    try {
      await options.api.decideApproval(conversationId, approvalId, approve)
    } catch (error) {
      options.notify(
        'error',
        say('errorApproval', `Couldn't record your decision: ${messageOf(error)}`, {
          message: messageOf(error),
        }),
      )

      return
    }

    state.approvals = state.approvals.filter((candidate) => candidate.id !== approvalId)

    await send(
      approve
        ? say('approvedMessage', `I approve that change (${approval.tool}). Please go ahead.`, {
            tool: approval.tool,
          })
        : say('declinedMessage', `I decline that change (${approval.tool}). Do not make it.`, {
            tool: approval.tool,
          }),
      false,
      approve ? { id: approvalId, detail: approval.detail } : undefined,
    )
  }

  function dismissOptions(): void {
    state.options = []
    state.selected = []
    state.hint = ''
  }

  function toggleOption(option: string): void {
    state.selected = state.selected.includes(option)
      ? state.selected.filter((value) => value !== option)
      : state.exclusive
        ? [option]
        : [...state.selected, option]
  }

  function dispose(): void {
    elsewhere.clear()
  }

  return {
    state,
    attach,
    dispose,
    openConversation,
    newConversation,
    removeConversation,
    send,
    stop,
    canSend,
    attachFile,
    removeAttachment,
    submitFeedback,
    flagAnswer,
    continueTurn,
    decideApproval,
    toggleOption,
    dismissOptions,
    startedLabel: () => formatTimestamp(state.startedAt),
    updatedLabel: () => formatTimestamp(state.updatedAt),
  }
}

export type JoobyController = ReturnType<typeof createJoobyController>
