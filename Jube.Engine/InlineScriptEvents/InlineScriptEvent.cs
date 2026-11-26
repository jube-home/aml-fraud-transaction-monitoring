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

namespace Jube.Engine.InlineScriptEvents
{
    using System;
    using Attributes.Events;
    using Data.Repository.Models;

    public class InlineScriptEvent
    {
        private bool savedCancel;
        public InlineScriptEventKind Kind { get; init; }
        public EventPhase Phase { get; init; }
        public InvokeStage? Stage { get; init; }
        public int? Id { get; init; }
        public Guid? Guid { get; init; }
        public string Name { get; init; }
        public bool Reprocessing { get; init; }
        public bool Cancel { get; set; }

        internal virtual void Save()
        {
            savedCancel = Cancel;
        }

        internal virtual void Restore()
        {
            Cancel = savedCancel;
        }
    }
}
