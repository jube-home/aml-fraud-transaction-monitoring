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

namespace Jube.Service.Process.Library.Models
{
    public sealed record LibraryInput(string Name, string? Literal, string? Variable)
    {
        public static implicit operator LibraryInput((string Name, string Value) literal)
        {
            return new LibraryInput(literal.Name, literal.Value, null);
        }

        public static LibraryInput Bound(string variable, string? name = null)
        {
            return new LibraryInput(name ?? variable, null, variable);
        }

        public string ToXml()
        {
            var open = $"<camunda:inputParameter name=\"{System.Security.SecurityElement.Escape(Name)}\"";

            return Variable is null
                ? $"{open}>{System.Security.SecurityElement.Escape(Literal)}</camunda:inputParameter>"
                : $"{open} jube:variable=\"{System.Security.SecurityElement.Escape(Variable)}\"/>";
        }
    }
}
