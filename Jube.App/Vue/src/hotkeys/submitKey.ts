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

export function isSubmitKey(event: KeyboardEvent): boolean {
  return (
    event.key === 'Enter' &&
    (event.ctrlKey || event.metaKey) &&
    !event.altKey &&
    !event.shiftKey &&
    !event.isComposing
  )
}

export function submitButton(root: ParentNode | null | undefined): HTMLButtonElement | null {
  if (!root) return null

  for (const selector of [
    'button[data-submit-key]',
    'button[type="submit"]',
    'button.btn-primary',
  ]) {
    const found = [...root.querySelectorAll<HTMLButtonElement>(selector)].filter(
      (button) => button.checkVisibility?.({ visibilityProperty: true }) ?? true,
    )

    if (found.length === 1) return found[0]!
    if (found.length > 1) return null
  }

  return null
}

export function submitTarget(root: ParentNode | null | undefined): HTMLButtonElement | null {
  const button = submitButton(root)

  return button === null || button.disabled ? null : button
}
