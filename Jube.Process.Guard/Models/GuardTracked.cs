/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Globalization;
using System.Security.Cryptography;
using System.Xml;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Process.Guard.Models
{
    internal sealed class GuardTracked(string kind, string id, string? name, string? sourceRef, int line, int column)
    {
        public string Kind { get; } = kind;
        public string Id { get; } = id;
        public string? Name { get; } = name;
        public string? SourceRef { get; } = sourceRef;
        public int Line { get; } = line;
        public int Column { get; } = column;
        public bool Documented { get; set; }
        public bool IsTimer { get; set; }
        public GuardToolStepState? Tool { get; set; }
    }
}
