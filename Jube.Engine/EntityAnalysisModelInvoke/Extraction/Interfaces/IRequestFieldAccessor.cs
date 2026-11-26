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

namespace Jube.Engine.EntityAnalysisModelInvoke.Extraction.Interfaces
{
    using System;
    using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;

    public interface IRequestFieldAccessor
    {
        RequestFieldExtraction.Selection Select(string path, string defaultValue);

        bool TryGetInt32(string path, out int value);

        bool TryGetDouble(string path, out double value);

        bool TryGetBoolean(string path, out bool value);

        bool TrySelectToString(string path, out string value);

        string SelectToString(string path);

        DateTime ReferenceDate(int referenceDatePayloadLocationTypeId, string referenceDatePath, bool assumeLocal,
            DateTime utcNow);

        void AttachDocument(EntityAnalysisModelInstanceEntryPayload payload);
    }
}
