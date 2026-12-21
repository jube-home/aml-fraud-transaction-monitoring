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

import type { MessageStyles } from 'deep-chat/dist/types/messages'
import type { CustomStyle } from 'deep-chat/dist/types/styles'

const surface = 'var(--color-base-100)'
const text = 'var(--color-base-content)'
const line = 'var(--color-base-300)'
const muted = 'var(--color-base-200)'

const bubble = (style: CustomStyle): { bubble: CustomStyle } => ({
  bubble: {
    borderRadius: 'var(--radius-box)',
    fontFamily: 'inherit',
    fontSize: '0.75rem',
    maxWidth: '85%',
    ...style,
  },
})

const flat = (style: CustomStyle): { outerContainer: CustomStyle; bubble: CustomStyle } => ({
  outerContainer: { marginInlineStart: '2.25rem' },
  bubble: {
    backgroundColor: 'transparent',
    border: 'none',
    boxShadow: 'none',
    padding: '0',
    maxWidth: '100%',
    fontFamily: 'inherit',
    fontSize: '0.75rem',
    color: text,
    ...style,
  },
})

const roles = {
  activity: flat({}),
  banner: flat({ width: '100%' }),
  guard: flat({ width: '100%' }),
  plan: flat({ width: '100%' }),
  failure: flat({}),
  meta: flat({ fontSize: '0.75rem' }),
  files: flat({ width: '100%' }),
  note: flat({ width: '100%' }),
  who: flat({ fontSize: '0.75rem' }),
  marker: flat({ width: '100%', fontSize: '0.75rem' }),
  thinking: bubble({
    backgroundColor: muted,
    color: text,
    fontStyle: 'italic',
    border: `1px dashed ${line}`,
  }),
  thought: bubble({ backgroundColor: muted, color: text, border: `1px dashed ${line}` }),
}

export const messageStyles: MessageStyles = {
  default: {
    shared: bubble({}),
    user: bubble({
      backgroundColor: 'var(--color-primary)',
      color: 'var(--color-primary-content)',
    }),
    ai: bubble({ backgroundColor: surface, color: text, border: `1px solid ${line}` }),
    ...roles,
  },
  html: {
    shared: flat({}),
    ...roles,
  },
  loading: undefined,
}

const narrowed = <T extends { outerContainer?: CustomStyle; bubble?: CustomStyle }>(
  style: T,
): T => ({
  ...style,
  ...(style.outerContainer
    ? { outerContainer: { ...style.outerContainer, marginInlineStart: '0.25rem' } }
    : {}),
  bubble:
    style.bubble?.maxWidth === '85%'
      ? { ...style.bubble, maxWidth: 'calc(100% - 2.5rem)' }
      : style.bubble,
})

const narrowedRoles = <T extends object>(styles: T): T =>
  Object.fromEntries(Object.entries(styles).map(([role, style]) => [role, narrowed(style)])) as T

export const compactMessageStyles: MessageStyles = {
  default: narrowedRoles(messageStyles.default!),
  html: narrowedRoles(messageStyles.html!),
  loading: undefined,
}

export const chatStyle: CustomStyle = {
  width: '100%',
  height: '100%',
  border: `1px solid ${line}`,
  borderRadius: 'var(--radius-box)',
  backgroundColor: 'var(--color-base-200)',
  fontFamily: 'inherit',
  color: text,
}

export const inputAreaStyle: CustomStyle = { display: 'none' }

export const auxiliaryStyle = `
  .message-bubble { unicode-bidi: plaintext; text-align: start; }
  .message-bubble code, .message-bubble pre { direction: ltr; unicode-bidi: isolate; text-align: left; }
  .jooby-pill, .jooby-stamp, .jooby-detail { direction: ltr; unicode-bidi: isolate; }
  .jooby-activity-text { unicode-bidi: plaintext; }
  #messages::-webkit-scrollbar-track { margin-block: var(--radius-box); background: transparent; }
  #messages::-webkit-scrollbar { width: 14px; }
  #messages::-webkit-scrollbar-thumb { background-color: color-mix(in oklab, var(--color-base-content) 30%, transparent); background-clip: content-box; border: 4px solid transparent; border-radius: 999px; }
  @supports not selector(::-webkit-scrollbar) { #messages { scrollbar-width: thin; scrollbar-color: color-mix(in oklab, var(--color-base-content) 30%, transparent) transparent; scrollbar-gutter: stable; } }
  .message-bubble:has(> blockquote > h4:only-child), .message-bubble:has(> blockquote > h5:only-child), .message-bubble:has(> blockquote > h6:only-child) { --jooby-draft: var(--color-warning); border: 1px dashed color-mix(in oklab, var(--jooby-draft) 75%, transparent) !important; background-color: color-mix(in oklab, var(--jooby-draft) 7%, var(--color-base-100)) !important; }
  .message-bubble:has(> blockquote > h5:only-child) { --jooby-draft: var(--color-error); }
  .message-bubble blockquote:has(> h4:only-child), .message-bubble blockquote:has(> h5:only-child), .message-bubble blockquote:has(> h6:only-child) { margin: 0; padding: 0; border: 0; }
  .message-bubble blockquote > h4:only-child, .message-bubble blockquote > h5:only-child, .message-bubble blockquote > h6:only-child { display: inline-flex; align-items: center; gap: 0.5rem; margin: 0; padding: 0.1875rem 0.625rem; border-radius: 999px; background: color-mix(in oklab, var(--jooby-draft) 22%, transparent); color: var(--color-base-content); font-size: 0.75rem; font-weight: 600; line-height: 1.25rem; }
  .message-bubble blockquote > h4:only-child::before, .message-bubble blockquote > h5:only-child::before, .message-bubble blockquote > h6:only-child::before { content: ''; flex: none; width: 0.5rem; height: 0.5rem; border-radius: 50%; background: var(--jooby-draft); }
  .message-bubble blockquote > h6:only-child::before { animation: jooby-draft-pulse 1.4s ease-in-out infinite; }
  @keyframes jooby-draft-pulse { 50% { opacity: 0.35; transform: scale(0.75); } }
  @media (prefers-reduced-motion: reduce) { .message-bubble blockquote > h6:only-child::before { animation: none; } }
  .jooby-scroll-arrow { font-size: 1.2rem; user-select: none; }
  .jooby-detail { text-align: left; overflow-x: auto; }
  .jooby-align-left { text-align: left; }
  .jooby-align-center { text-align: center; }
  .jooby-align-right { text-align: right; }
  .jooby-activity { display: flex; align-items: center; gap: 0.5rem; color: var(--color-base-content); }
  details.jooby-activity { display: block; }
  details.jooby-activity > summary { display: flex; align-items: center; gap: 0.5rem; cursor: pointer; list-style: none; }
  details.jooby-activity > summary::-webkit-details-marker { display: none; }
  details.jooby-activity > summary::after { content: '\\203A'; margin-inline-start: 0.25rem; }
  details.jooby-activity[open] > summary::after { content: '\\2304'; }
  .jooby-detail { margin: 0.25rem 0 0; padding: 0.5rem; white-space: pre-wrap; word-break: break-word; font-family: inherit; font-size: 0.75rem; color: var(--color-base-content); background: var(--color-base-100); border: 1px solid var(--color-base-300); border-radius: var(--radius-field); }
  .jooby-detail-data { font-family: var(--font-mono, monospace); }
  div.jooby-activity-step, details.jooby-activity-step > summary { box-sizing: border-box; display: inline-flex; max-width: 100%; align-items: center; gap: 0.5rem; padding: 0.25rem 0.75rem; border: 1px solid var(--color-base-300); border-radius: var(--radius-selector); background: var(--color-base-100); color: var(--color-base-content); }
  details.jooby-activity-step { display: block; }
  details.jooby-activity-step[open] > summary { border-end-start-radius: var(--radius-field); border-end-end-radius: var(--radius-field); }
  .jooby-tool-icon { width: 1rem; height: 1rem; flex: none; }
  .jooby-pill { display: inline-flex; align-items: center; padding: 0.0625rem 0.5rem; border: 1px solid var(--color-base-300); border-radius: var(--radius-selector); background: var(--color-base-100); color: var(--color-base-content); font-family: inherit; font-size: 0.75rem; font-variant-numeric: tabular-nums; white-space: nowrap; }
  .jooby-stamp { margin-inline-start: auto; }
  .jooby-activity-failure, .jooby-activity-error { color: var(--color-error); font-weight: 600; }
  div.jooby-activity-delegation, details.jooby-activity-delegation > summary, div.jooby-activity-handoff, details.jooby-activity-handoff > summary, div.jooby-activity-validation, details.jooby-activity-validation > summary, div.jooby-activity-revision, details.jooby-activity-revision > summary, div.jooby-activity-guard, details.jooby-activity-guard > summary { display: flex; align-items: center; gap: 0.5rem; box-sizing: border-box; width: 100%; height: 1.5rem; padding: 0 0.75rem; border-radius: 2rem; color: #fff; font-size: 0.75rem; font-weight: 600; }
  details.jooby-activity-delegation, details.jooby-activity-handoff, details.jooby-activity-validation, details.jooby-activity-revision, details.jooby-activity-guard { display: block; }
  div.jooby-activity-delegation, details.jooby-activity-delegation > summary { background: linear-gradient(90deg, #5b3fa0, #7a52c4); box-shadow: 0 2px 6px rgb(91 63 160 / 0.25); }
  div.jooby-activity-handoff, details.jooby-activity-handoff > summary { background: linear-gradient(90deg, #11555f, #177a7e); box-shadow: 0 2px 6px rgb(17 85 95 / 0.25); }
  div.jooby-activity-validation, details.jooby-activity-validation > summary, div.jooby-activity-revision, details.jooby-activity-revision > summary { background: linear-gradient(90deg, #c9a000, #e0bb00); box-shadow: 0 2px 6px rgb(169 134 0 / 0.3); color: #241c00; }
  div.jooby-activity-guard, details.jooby-activity-guard > summary { background: linear-gradient(90deg, #7a1212, #b73333); box-shadow: 0 2px 6px rgb(122 18 18 / 0.3); }
  .jooby-activity-delegation .jooby-pill, .jooby-activity-handoff .jooby-pill, .jooby-activity-validation .jooby-pill, .jooby-activity-revision .jooby-pill, .jooby-activity-guard .jooby-pill { background: transparent; border-color: currentColor; color: inherit; }
  .jooby-banner-glyph { width: 1rem; height: 1rem; flex: none; }
  .jooby-banner-avatar { border-radius: 50%; object-fit: cover; }
  .jooby-activity-text { min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  .jooby-plan { box-sizing: border-box; width: 100%; padding: 0.5rem 0.75rem; border: 1px solid var(--color-base-300); border-inline-start: 0.25rem solid var(--color-primary); border-radius: var(--radius-field); background: var(--color-base-100); color: var(--color-base-content); }
  .jooby-plan-head { display: flex; flex-wrap: wrap; align-items: center; gap: 0.5rem; margin-bottom: 0.375rem; }
  .jooby-plan-title { font-weight: 600; }
  .jooby-plan-steps { margin: 0; padding: 0; list-style: none; display: flex; flex-direction: column; gap: 0.25rem; }
  .jooby-plan-step { display: flex; align-items: baseline; gap: 0.5rem; }
  .jooby-plan-mark { flex: none; width: 1rem; text-align: center; color: var(--color-secondary); }
  .jooby-plan-text { min-width: 0; overflow-wrap: anywhere; unicode-bidi: plaintext; }
  .jooby-plan-step-in_progress { font-weight: 600; }
  .jooby-plan-step-in_progress .jooby-plan-mark { color: var(--color-primary); }
  .jooby-plan-step-done .jooby-plan-mark { color: var(--color-success); }
  .jooby-plan-step-done .jooby-plan-text, .jooby-plan-step-skipped .jooby-plan-text { color: var(--color-secondary); }
  .jooby-plan-step-skipped .jooby-plan-text { text-decoration: line-through; }
  .jooby-plan-step-blocked .jooby-plan-mark { color: var(--color-error); }
  .jooby-plan-step-returned .jooby-plan-mark { color: var(--color-warning); }
  .jooby-plan-reason { margin: 0.375rem 0 0; font-size: 0.75rem; color: var(--color-secondary); unicode-bidi: plaintext; }
  .jooby-plan-settled > summary { cursor: pointer; list-style: none; margin-bottom: 0; }
  .jooby-plan-settled > summary::-webkit-details-marker { display: none; }
  .jooby-plan-settled > summary::after { content: '\\203A'; }
  .jooby-plan-settled[open] > summary { margin-bottom: 0.375rem; }
  .jooby-plan-settled[open] > summary::after { content: '\\2304'; }
  .jooby-step-marker { display: flex; align-items: center; gap: 0.5rem; color: var(--color-secondary); font-weight: 600; }
  .jooby-meta { display: flex; flex-wrap: wrap; align-items: center; gap: 0.375rem; }
  .jooby-feedback { display: inline-flex; padding: 0.25rem; border-radius: var(--radius-field); border: 1px solid transparent; background: transparent; color: inherit; cursor: pointer; }
  .jooby-feedback:hover:not([disabled]) { border-color: var(--color-base-300); background: var(--color-base-100); }
  .jooby-feedback-chosen { background: var(--color-base-100); border-color: var(--color-base-content); }
  .jooby-flag { display: inline-flex; padding: 0.125rem 0.5rem; border-radius: var(--radius-field); border: 1px solid var(--color-base-300); background: transparent; color: inherit; font-size: 0.75rem; cursor: pointer; }
  .jooby-flag:hover:not([disabled]) { background: var(--color-base-100); border-color: var(--color-base-content); }
  .jooby-flag[disabled] { cursor: default; opacity: 0.7; }
  .jooby-chip { display: inline-flex; align-items: center; gap: 0.25rem; margin-inline-end: 0.5rem; padding: 0.125rem 0.5rem; border: 1px solid var(--color-base-300); border-radius: 2rem; background: var(--color-base-100); color: var(--color-base-content); font-size: 0.75rem; text-decoration: none; }
  .jooby-attachment { display: inline-block; margin-inline-end: 0.5rem; }
  .jooby-attachment-image { display: block; max-width: min(16rem, 100%); max-height: 12rem; border: 1px solid var(--color-base-300); border-radius: var(--radius-field); }
  .jooby-note { box-sizing: border-box; width: 100%; padding: 0.5rem 0.75rem; border: 1px solid var(--color-base-300); border-inline-start: 0.25rem solid var(--color-warning); border-radius: var(--radius-field); background: var(--color-base-100); color: var(--color-base-content); unicode-bidi: plaintext; }
  .jooby-note-head { display: flex; align-items: center; gap: 0.5rem; font-weight: 600; }
  .jooby-note-body p, .jooby-note-body ul { margin: 0.375rem 0 0; }
  .jooby-note-body ul { padding-inline-start: 1.25rem; }
  .jooby-note-body code { font-family: var(--font-mono, monospace); }
  .jooby-diagram { display: block; box-sizing: border-box; width: 100%; max-width: 47.5rem; height: auto; background: white; border: 1px solid var(--color-base-300); border-radius: var(--radius-field); }
  li.jooby-task { list-style: none; }
  li.jooby-task > input[type="checkbox"] { margin-inline-end: 0.5rem; accent-color: var(--color-primary); vertical-align: middle; }
  li.jooby-task-done { color: var(--color-secondary); text-decoration: line-through; }
  .message-bubble table { display: block; max-width: 100%; overflow-x: auto; border-collapse: collapse; margin: 0.5rem 0; }
  .message-bubble th, .message-bubble td { padding: 0.25rem 0.625rem; border: 1px solid var(--color-base-300); }
  .message-bubble th { background: var(--color-base-200); font-weight: 600; }
  .message-bubble blockquote { margin: 0.5rem 0; padding-inline-start: 0.75rem; border-inline-start: 0.25rem solid var(--color-base-300); }
  .message-bubble :not(pre) > code { padding: 0.0625rem 0.25rem; border-radius: var(--radius-field); background: var(--color-base-200); font-family: var(--font-mono, monospace); }
  .message-bubble pre, .message-bubble pre code { background: var(--color-base-200); color: var(--color-base-content); }
  .message-bubble pre { padding: 0.5rem 0.75rem; border: 1px solid var(--color-base-300); border-radius: var(--radius-field); overflow-x: auto; }
  .message-bubble pre code { padding: 0; }
  pre code { font-family: var(--font-mono, monospace); }
  .tok-keyword, .tok-operatorKeyword, .tok-tagName, .tok-angleBracket { color: var(--color-primary); font-weight: 600; }
  .tok-string, .tok-string2, .tok-attributeValue { color: var(--color-info); }
  .tok-comment, .tok-lineComment, .tok-blockComment { color: var(--color-secondary); font-style: italic; }
  .tok-number, .tok-bool, .tok-atom { color: var(--color-accent); }
  .tok-attributeName, .tok-propertyName, .tok-typeName { font-weight: 600; }
`

const avatar = {
  src: '/images/askjooby-avatar.png',
  styles: {
    avatar: { width: '28px', height: '28px', borderRadius: '50%', objectFit: 'cover' },
    container: { marginInlineEnd: '0.5rem' },
  },
}

const noAvatar = { styles: { container: { display: 'none' }, avatar: { display: 'none' } } }

export const avatars = {
  ai: avatar,
  thinking: avatar,
  thought: avatar,
  user: noAvatar,
  activity: noAvatar,
  banner: noAvatar,
  guard: noAvatar,
  plan: noAvatar,
  failure: noAvatar,
  meta: noAvatar,
  files: noAvatar,
  note: noAvatar,
  who: noAvatar,
  marker: noAvatar,
}
