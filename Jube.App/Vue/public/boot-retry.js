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

addEventListener('error', function (e) {
    if (!e.target || e.target.tagName !== 'SCRIPT') return;
    var key = 'jube.boot-retry', now = Date.now(), last = 0;
    try { last = Number(sessionStorage.getItem(key)) || 0; } catch (x) {}
    if (now - last > 60000) {
        try { sessionStorage.setItem(key, String(now)); } catch (x) {}
        location.reload();
        return;
    }
    var s = document.querySelector('#boot-status span');
    if (s) s.textContent = 'The client application failed to load. Check your connection and reload.';
}, true);
