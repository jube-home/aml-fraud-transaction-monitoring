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

export interface Step {
  key: string
  mod: boolean
  ctrl: boolean
  alt: boolean
  shift: boolean
}

const named: Record<string, string> = {
  esc: 'escape',
  return: 'enter',
  up: 'arrowup',
  down: 'arrowdown',
  left: 'arrowleft',
  right: 'arrowright',
  space: ' ',
}

export function parseStep(text: string): Step {
  const parts = text.split('+').map((part) => part.trim().toLowerCase())
  const last = parts.pop() ?? ''
  const key = named[last] ?? last

  return {
    key,
    mod: parts.includes('mod'),
    ctrl: parts.includes('ctrl'),
    alt: parts.includes('alt'),
    shift: parts.includes('shift'),
  }
}

export function parseSpec(spec: string): Step[] {
  return spec
    .trim()
    .split(/\s+/)
    .filter((part) => part !== '')
    .map(parseStep)
}

export function isMac(): boolean {
  return typeof navigator !== 'undefined' && /Mac|iPhone|iPad/i.test(navigator.platform)
}

function codeOf(key: string): string | null {
  if (/^[a-z]$/.test(key)) return `Key${key.toUpperCase()}`
  if (/^[0-9]$/.test(key)) return `Digit${key}`

  return null
}

export function matches(step: Step, event: KeyboardEvent, mac = isMac()): boolean {
  const wantCtrl = step.ctrl || (step.mod && !mac)
  const wantMeta = step.mod && mac

  if (event.ctrlKey !== wantCtrl || event.metaKey !== wantMeta || event.altKey !== step.alt)
    return false

  const modified = wantCtrl || wantMeta || step.alt

  if (modified && event.shiftKey !== step.shift) return false
  if (!modified && step.shift && !event.shiftKey) return false

  const code = modified ? codeOf(step.key) : null

  return code === null || event.code === ''
    ? event.key.toLowerCase() === step.key
    : event.code === code
}

export function isTyping(target: EventTarget | null): boolean {
  return (
    target instanceof HTMLElement &&
    (['INPUT', 'SELECT', 'TEXTAREA'].includes(target.tagName) || target.isContentEditable === true)
  )
}

const shown: Record<string, string> = {
  escape: 'Esc',
  enter: 'Enter',
  arrowup: '↑',
  arrowdown: '↓',
  arrowleft: '←',
  arrowright: '→',
  ' ': 'Space',
}

export function display(spec: string, mac = isMac()): string[][] {
  return parseSpec(spec).map((step) => {
    const tokens: string[] = []

    if (step.mod) tokens.push(mac ? '⌘' : 'Ctrl')
    if (step.ctrl) tokens.push('Ctrl')
    if (step.alt) tokens.push(mac ? '⌥' : 'Alt')
    if (step.shift) tokens.push(mac ? '⇧' : 'Shift')

    tokens.push(shown[step.key] ?? (step.key.length === 1 ? step.key.toUpperCase() : step.key))

    return tokens
  })
}

export function describe(spec: string, thenWord: string, mac = isMac()): string {
  return display(spec, mac)
    .map((tokens) => tokens.join(mac ? '' : '+'))
    .join(` ${thenWord} `)
}
