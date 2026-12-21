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

export const tokenGrammar =
  '[\\p{L}_](?:[\\p{L}\\p{Nd}_]|(?<=[\\p{L}\\p{Mn}\\p{Mc}])[\\p{Mn}\\p{Mc}])*'

const escaped = '_'
const letter = /^\p{L}$/u
const digit = /^\p{Nd}$/u
const mark = /^[\p{Mn}\p{Mc}]$/u
const edgeSpace =
  /^[\t\n\v\f\r \u0085\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]+|[\t\n\v\f\r \u0085\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]+$/g

function isTokenCharacter(character: string, afterLetter: boolean): boolean {
  return (
    character.length === 1 &&
    (character === escaped ||
      letter.test(character) ||
      digit.test(character) ||
      (afterLetter && mark.test(character)))
  )
}

export function escapeToken(text: string | null | undefined): string {
  let token = ''
  let afterLetter = false

  for (const character of (text ?? '').replaceAll(edgeSpace, '')) {
    const kept = isTokenCharacter(character, afterLetter)

    token += kept ? character : escaped
    afterLetter = kept && (letter.test(character) || mark.test(character))
  }

  return token !== '' && digit.test(token[0]!) ? escaped + token : token
}

export function isToken(text: string | null | undefined): boolean {
  return !!text && escapeToken(text) === text
}

export function savedAs(text: string | null | undefined): string | undefined {
  const token = escapeToken(text)

  return token !== '' && token !== text ? token : undefined
}
