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


namespace Jube.Service.Query.AskJoobyBenchmark.Models
{
    public enum PresentationFinding
    {
        None = 0,
        WrappedInMarkdownFence = 1,
        SvgFenceMissing = 2,
        TableMalformed = 3,
        SvgUnparsable = 4,
        RawHtml = 5,
        RemoteImage = 6,
        ThinkTag = 7
    }
}
