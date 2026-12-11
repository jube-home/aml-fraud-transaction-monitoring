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

export function wrappedCell(text: string, note = '', className = ''): HTMLElement {
  const cell = document.createElement('span')

  cell.className = `block break-words whitespace-normal ${className}`.trim()
  cell.dir = 'auto'
  cell.textContent = text

  if (note !== '') {
    const line = document.createElement('span')

    line.className = 'text-base-content/80 block text-xs'
    line.textContent = note
    cell.append(line)
  }

  return cell
}

export function buttonCell(
  text: string,
  className: string,
  testId: string,
  press: () => void,
): HTMLButtonElement {
  const button = document.createElement('button')

  button.type = 'button'
  button.className = className
  button.textContent = text
  button.dataset.testid = testId
  button.addEventListener('click', press)

  return button
}
